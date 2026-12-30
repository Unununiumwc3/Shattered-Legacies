"""Cross-class reference audit for the bot (Ai/) and the code that uses it (ShatteredLegacies/).
Catches the slip that `dotnet build` may pass but json-to-w3x rejects: `AiConfig.X` where X lives in AiGraph,
or a private member used from another class.
Usage: python3 tools/shattered-legacies/ai/check_refs.py [dir ...]   (default: the Ai and ShatteredLegacies folders)
0.39.10, layers: a file under a folder named "Ai" is bot code. LAYER = bot code uses a class from another folder
(the bot must never depend on fork code); API = other code uses a bot class other than AiApi (go through AiApi)."""
import sys, glob, os, re
import tree_sitter_c_sharp as tscs, tree_sitter as ts

parser = ts.Parser(ts.Language(tscs.language()))
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
dirs = sys.argv[1:] or [os.path.join(ROOT, "src", "WarcraftLegacies.Source", "Ai"),
                        os.path.join(ROOT, "src", "WarcraftLegacies.Source", "ShatteredLegacies")]
files = sorted({p for d in dirs for p in glob.glob(os.path.join(d, "**", "*.cs"), recursive=True)})
API_CLASS = "AiApi"

def is_bot(path):
    return "Ai" in os.path.normpath(os.path.abspath(path)).split(os.sep)

class_bot = {}  # class -> declared in bot code
members = {}   # class -> {name: is_public}
refs = []      # (file, line, from_class, cls, member)

def txt(n, src): return src[n.start_byte:n.end_byte].decode("utf-8")

def mods(n, src):
    return {txt(c, src) for c in n.children if c.type == "modifier"}

def collect(n, src, cls=None, bot=False):
    if n.type == "class_declaration":
        name = txt(n.child_by_field_name("name"), src)
        members.setdefault(name, {})
        class_bot[name] = bot
        if cls:
            members[cls][name] = bool(mods(n, src) & {"public", "internal"})
        for c in n.children: collect(c, src, name, bot)
        return
    # 0.36: nested enums / structs / interfaces are members of the enclosing class too (AiDebug.CommandAccess)
    if cls and n.type in ("enum_declaration", "struct_declaration", "interface_declaration"):
        members[cls][txt(n.child_by_field_name("name"), src)] = bool(mods(n, src) & {"public", "internal"})
        return
    if cls and n.type in ("field_declaration", "property_declaration", "method_declaration", "event_field_declaration"):
        pub = bool(mods(n, src) & {"public", "internal"})
        if n.type == "field_declaration" or n.type == "event_field_declaration":
            for d in n.children:
                if d.type == "variable_declaration":
                    for v in d.children:
                        if v.type == "variable_declarator":
                            members[cls][txt(v.child_by_field_name("name") or v.children[0], src)] = pub
        else:
            members[cls][txt(n.child_by_field_name("name"), src)] = pub
    for c in n.children: collect(c, src, cls, bot)

unqualified = []  # 0.39.2: (file, line, class, name) of unqualified calls name(...)

def local_function_in_scope(node, name, src):
    parent = node.parent
    while parent is not None and parent.type != "class_declaration":
        if parent.type == "block":
            for child in parent.named_children:
                if child.type == "local_function_statement":
                    declared = child.child_by_field_name("name")
                    if declared is not None and txt(declared, src) == name:
                        return True
        parent = parent.parent
    return False


def find_refs(n, src, f, cls=None):
    if n.type == "class_declaration":
        cls = txt(n.child_by_field_name("name"), src)
    if n.type == "invocation_expression":
        fn = n.child_by_field_name("function")
        if fn is not None and fn.type == "identifier":
            if not local_function_in_scope(n, txt(fn, src), src):
                unqualified.append((f, n.start_point[0] + 1, cls, txt(fn, src)))
    if n.type == "member_access_expression":
        e, nm = n.child_by_field_name("expression"), n.child_by_field_name("name")
        if e is not None and nm is not None and e.type == "identifier":
            refs.append((f, n.start_point[0] + 1, cls, txt(e, src), txt(nm, src)))
    for c in n.children: find_refs(c, src, f, cls)

trees = []
for f in files:
    src = open(f, "rb").read()
    t = parser.parse(src)
    trees.append((f, src, t))
    collect(t.root_node, src, None, is_bot(f))
file_bot = {}
for f, src, t in trees:
    file_bot[os.path.basename(f)] = is_bot(f)
    find_refs(t.root_node, src, os.path.basename(f))

# 0.34.3: CSharp.lua builds every static field that has a non-literal initializer ("= new()", a method call...)
# inside the class's static constructor, which may use only ~55 Lua upvalues. Fields past that limit are silently
# left nil at runtime (this broke portals and every bot attack in v34-v34.2). Count them per class.
CTOR_LIMIT = 45
LITERALS = {"integer_literal", "real_literal", "boolean_literal", "string_literal", "null_literal",
            "character_literal", "verbatim_string_literal"}
ctor_fields = {}

def count_ctor(n, src, cls=None):
    if n.type == "class_declaration":
        cls = txt(n.child_by_field_name("name"), src)
    if cls and n.type == "field_declaration":
        ms = mods(n, src)
        if "static" in ms and "const" not in ms:
            for d in n.children:
                if d.type != "variable_declaration":
                    continue
                for v in d.children:
                    if v.type != "variable_declarator":
                        continue
                    vals = [c for c in v.children if c.is_named and c.type not in ("identifier",)]
                    val = vals[-1] if vals else None
                    if val is not None and val.type == "equals_value_clause":
                        val = val.named_children[-1] if val.named_children else None
                    if val is not None and val.type not in LITERALS and not (
                            val.type == "prefix_unary_expression" and val.named_children
                            and val.named_children[0].type in LITERALS):
                        ctor_fields.setdefault(cls, []).append(txt(v.children[0], src))
    for c in n.children:
        count_ctor(c, src, cls)

for f, src, t in trees:
    count_ctor(t.root_node, src)

# 0.34.4: CSharp.lua turns a class's static members into locals of ONE Lua function (Lua limit: 200, incl. its
# parameter). It counts methods, non-auto property getters and private static fields up to ~195 (the rest go to a
# table called "const"), but every non-private static READONLY field is added on top of that, uncounted.
# 0.34.3 hit 201 -> the map would not load ("map corrupted"). Estimate the locals per class.
LOCALS_LIMIT = 196
locals_est = {}

def count_locals(n, src):
    if n.type == "class_declaration":
        name = txt(n.child_by_field_name("name"), src)
        counted = uncounted = 0
        body = n.child_by_field_name("body")
        for m in (body.children if body else []):
            ms = mods(m, src)
            private = not (ms & {"public", "internal", "protected"})
            if m.type == "field_declaration" and "const" not in ms and "static" in ms:
                k = sum(1 for d in m.children if d.type == "variable_declaration"
                        for v in d.children if v.type == "variable_declarator")
                if private:
                    counted += k
                elif "readonly" in ms:
                    uncounted += k
            elif m.type == "method_declaration":
                counted += 1
            elif m.type == "property_declaration":
                acc = txt(m, src)
                if "=>" in acc or "return" in acc:
                    counted += 1
            elif m.type == "class_declaration":
                count_locals(m, src)
        locals_est[name] = (min(counted, 190) + uncounted + 4, counted, uncounted)
        return
    for c in n.children:
        count_locals(c, src)

for f, src, t in trees:
    count_locals(t.root_node, src)

bad = 0
for cls, names in sorted(ctor_fields.items()):
    if len(names) > CTOR_LIMIT:
        print(f"TOO MANY INITIALIZED STATIC FIELDS  {cls}: {len(names)} (limit {CTOR_LIMIT}) -- "
              f"create the newest ones in an Init method instead; last: {', '.join(names[CTOR_LIMIT:])}")
        bad += 1
for cls, (est, counted, uncounted) in sorted(locals_est.items()):
    if est > LOCALS_LIMIT:
        print(f"TOO MANY LUA LOCALS  {cls}: ~{est} (limit {LOCALS_LIMIT}); {uncounted} non-private static readonly "
              f"field(s) are added on top of CSharp.lua's cap -- drop 'readonly' or move them to another class")
        bad += 1
    elif counted > 180:
        print(f"WARNING  {cls} has {counted} counted members (CSharp.lua cap ~195) -- split it into smaller classes")
print("initialized static fields per class: "
      + ", ".join(f"{c} {len(n)}" for c, n in sorted(ctor_fields.items(), key=lambda kv: -len(kv[1]))[:5]))
print("estimated Lua locals per class: "
      + ", ".join(f"{c} ~{v[0]}" for c, v in sorted(locals_est.items(), key=lambda kv: -kv[1][0])[:5]))

for f, line, frm, cls, m in refs:
    if cls not in members:
        continue  # not one of our classes (WC3 API, MacroTools, locals...)
    if m not in members[cls]:
        owners = [c for c, ms in members.items() if m in ms]
        print(f"MISSING  {f}:{line}  {cls}.{m}  (declared in: {owners or 'nowhere'})"); bad += 1
    elif frm != cls and not members[cls][m]:
        print(f"PRIVATE  {f}:{line}  {cls}.{m} used from {frm}"); bad += 1
# 0.39.10: layers. The bot must not use fork code; fork code uses the bot only through AiApi.
for f, line, frm, cls, m in refs:
    if cls not in members or cls == frm:
        continue
    if file_bot.get(f) and not class_bot.get(cls):
        print(f"LAYER  {f}:{line}  bot code uses {cls}.{m} (defined outside Ai/)"); bad += 1
    elif not file_bot.get(f) and class_bot.get(cls) and cls != API_CLASS:
        print(f"API  {f}:{line}  {cls}.{m} used outside Ai/ -- go through {API_CLASS}"); bad += 1
# 0.39.2: an unqualified call to a method that is NOT in the calling class but IS a member of another of our
# classes does not compile (CS0103, "name does not exist in the current context") -- the 0.39.2 build broke on
# IsActive(...) used inside QuestAutoComplete. WC3 natives are global and never treated as unqualified member calls.
natives = {"FourCC", "UnitAlive", "GetPlayerUnitTypeCount", "GetUnitGoldCost", "GetUnitWoodCost",
           "BlzGetAbilityId", "BlzGetUnitMovementType", "BlzGetUnitOrderCount",
           "BlzQueuePointOrderById", "BlzQueueTargetOrderById", "BlzGetItemEquipmentType",
           "BlzUnitEquipItem", "BlzUnitItemInEquipmentSlot", "BlzUnitUnequipItemFromSlot", "ConvertLoadoutSlot"}
for jf in ("common.j", "blizzard.j"):
    jp = os.path.join(ROOT, "build", jf)
    if os.path.isfile(jp):
        with open(jp, encoding="utf-8", errors="replace") as fh:
            natives |= set(re.findall(r"(?m)^\s*(?:constant\s+)?(?:native|function)\s+(\w+)", fh.read()))

for f, line, frm, name in unqualified:
    if name in natives:
        continue
    if frm in members and name not in members[frm]:
        owners = [c for c, ms in members.items() if name in ms and c != frm]
        if owners:
            print(f"UNQUALIFIED  {f}:{line}  {name}(...) in {frm} -- belongs to {owners} (write {owners[0]}.{name})"); bad += 1
# 0.46: CSharp.lua drops the parentheses when a compound assignment to an ARRAY/INDEXER element has an operator of
# lower precedence on its right side: "a[i] += c ? x : y" became "a:get(i) + (c) and x or y" -- arithmetic on a
# boolean, a TICK ERROR on every run (route creeps, 0.44.3-0.45.0). Plain variables were translated correctly.
INDEXER_COMPOUND = re.compile(r"\]\s*(?:\+|-|\*|/|%)=\s*[^;]*?(?:\?|&&|\|\||==|!=|<=|>=|<(?![A-Za-z_][\w.]*>)|>)")
for f, src, t in trees:
    for i, raw in enumerate(src.decode("utf-8").splitlines(), 1):
        code = raw.split("//", 1)[0]
        if INDEXER_COMPOUND.search(code):
            print(f"INDEXER COMPOUND  {f}:{i}  compound assignment to an array element with a ternary / comparison / "
                  f"logic on the right -- compute the value into a local first"); bad += 1
print(f"checked {sum(1 for r in refs if r[3] in members)} cross-class references in {len(files)} files: "
      + ("OK" if bad == 0 else f"{bad} problem(s)"))
sys.exit(1 if bad else 0)

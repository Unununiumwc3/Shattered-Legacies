"""Heuristic scan for synchronous event re-entry (freeze hunt, FREEZE_DIAGNOSTICS.md "Proton: is the game thread alive?").

For every event handler (TriggerAddAction / Condition / PlayerUnitEvents.Register) it follows calls to methods
defined in the scanned sources (by name, depth-limited) and records which "event-firing" natives are reachable.
A handler whose reachable natives fire the same event class it listens to is a self-loop candidate; the event-class
graph also shows cross-handler cycles. Over-approximates on purpose (name-based call resolution, no types), and it
cannot see chains through WCSharp / CSharp.lua internals or the engine -- a lead list, not proof. The runtime
answer is src/Warcraft.Cartographer/Lua/ReentryGuard.lua (WLAI_reentry.txt).

usage (repository root): python tools/shattered-legacies/ai/reentry_scan.py [<src-root> ...]
  default roots: src/WarcraftLegacies.Source src/MacroTools
  EDGES=1 also prints one line per handler -> fired event class (diff two versions' outputs to see what is new)
"""
import os
import re
import sys
from collections import defaultdict, deque

SKIP_DIRS = ("/Testing/", "/Cheats/", "/bin/", "/obj/")

# natives / API calls -> event classes they fire synchronously (ORDER natives may also cast instant spells)
FIRES = [
    (re.compile(r"\bIssue\w*Order\w*\s*\(|\bBlzQueue\w*Order\w*\s*\(|\.IssueOrder\s*\(|\.IssueTargetOrder\s*\(|\.IssuePointOrder\s*\("), ("ORDER", "SPELL")),
    (re.compile(r"\bKillUnit\s*\(|\.Kill\s*\(|\bSetWidgetLife\s*\(|\bSetUnitState\s*\([^;]*UNIT_STATE_LIFE|\.Life\s*=[^=]"), ("DEATH",)),
    (re.compile(r"\bUnitDamageTarget\s*\(|\bUnitDamagePoint\s*\(|\.DealDamage\s*\(|\.Damage\s*\(|\.TakeDamage\s*\("), ("DAMAGE", "DEATH")),
    (re.compile(r"\bSetUnitOwner\s*\(|\.SetOwner\s*\(|\.Owner\s*=[^=]"), ("OWNER",)),
    (re.compile(r"\bSetUnitPosition\w*\s*\(|\bSetUnitX\s*\(|\bSetUnitY\s*\(|\.SetPosition\s*\(|\bShowUnit\s*\(|\.IsVisible\s*=[^=]|\.Show\s*\(|\bCreateUnit\w*\s*\(|\bBlzCreateUnitWithSkin\s*\(|\bunit\.Create\s*\(|\.Rescue\s*\("), ("REGION", "CREATED")),
    (re.compile(r"\bRemoveUnit\s*\(|\.SafelyRemove\s*\(|(?<!Trigger)(?<!Timer)(?<!Group)\.Remove\s*\(\s*\)"), ("REMOVE",)),
    (re.compile(r"\bUnitAddItem\w*\s*\(|\bUnitRemoveItem\w*\s*\(|\bUnitDropItem\w*\s*\(|\.AddItem\w*\s*\(|\.DropItem\w*\s*\("), ("ITEM",)),
    (re.compile(r"\bSetHeroLevel\s*\(|\bAddHeroXP\s*\(|\bSetHeroXP\s*\(|\.SetHeroLevel\s*\(|\.AddExperience\s*\(|\.Experience\s*=[^=]|\.HeroLevel\s*=[^=]"), ("HEROLEVEL",)),
    (re.compile(r"\bReviveHero\w*\s*\(|\.Revive\s*\("), ("REVIVE",)),
    (re.compile(r"\bSelectHeroSkill\s*\("), ("HEROSKILL",)),
    (re.compile(r"\bTriggerExecute\s*\(|\bTriggerEvaluate\s*\(|\bExecuteFunc\s*\("), ("EXEC",)),
]

LISTEN = [
    (re.compile(r"EVENT_(PLAYER_)?UNIT_DEATH\b|UnitT?y?p?e?Event\.Dies\b"), "DEATH"),
    (re.compile(r"EVENT_(PLAYER_)?UNIT_DAMAG\w+|UnitT?y?p?e?Event\.(IsDamaged|Damaging)\b"), "DAMAGE"),
    (re.compile(r"EVENT_(PLAYER_)?UNIT_ISSUED_\w+|UnitT?y?p?e?Event\.Receives\w*Order\b"), "ORDER"),
    (re.compile(r"EVENT_(PLAYER_)?UNIT_CHANGE_OWNER\b|UnitT?y?p?e?Event\.ChangesOwner\b"), "OWNER"),
    (re.compile(r"TriggerRegister(Enter|Leave)Region|EVENT_GAME_(ENTER|LEAVE)_REGION"), "REGION"),
    (re.compile(r"UnitTypeEvent\.IsCreated\b"), "CREATED"),
    (re.compile(r"UnitTypeEvent\.IsRemoved\b"), "REMOVE"),
    (re.compile(r"EVENT_(PLAYER_)?UNIT_(PICKUP|DROP|USE|SELL|PAWN)_ITEM\b|UnitT?y?p?e?Event\.\w*Item\w*\b"), "ITEM"),
    (re.compile(r"EVENT_(PLAYER_)?HERO_LEVEL\b|UnitT?y?p?e?Event\.(GainsLevel|Levels)\b"), "HEROLEVEL"),
    (re.compile(r"EVENT_(PLAYER_)?HERO_REVIVE\w*|UnitT?y?p?e?Event\.\w*Revive\w*\b"), "REVIVE"),
    (re.compile(r"EVENT_(PLAYER_)?HERO_SKILL\b|UnitT?y?p?e?Event\.LearnsSkill\b"), "HEROSKILL"),
    (re.compile(r"EVENT_(PLAYER_)?UNIT_SPELL_\w+|UnitT?y?p?e?Event\.Spell\w+\b"), "SPELL"),
]

COMMON = set("""Add Remove Contains ContainsKey TryGetValue Get Set Run Dispose Create ToString Equals Invoke Clear Count
Insert IndexOf RemoveAt Max Min Abs Floor Ceil Sqrt Format Substring Replace Split Join Start Stop Update Init Setup
OnAdd OnRemove Apply Register Unregister Execute Evaluate Show Hide Enable Disable Destroy Kill Damage DealDamage
GetValue SetValue Log LogPin LogError Safe Every Write Line Lines First Last Any All Where Select OrderBy ToList""".split())

METHOD_RE = re.compile(
    r"(?:(?:public|private|internal|protected|static|override|virtual|sealed|async|new|unsafe|extern|partial|readonly)\s+)+"
    r"[\w<>\[\],.?() ]*?\s(\w+)\s*(?:<[^>]*>)?\s*\(([^()]*(?:\([^()]*\)[^()]*)*)\)\s*(?:where\s[^{=]*)?(\{|=>)")
CALL_RE = re.compile(r"\b([A-Z]\w*)\s*\(")


def strip(code):
    out, i, n = [], 0, len(code)
    while i < n:
        c = code[i]
        if code.startswith("//", i):
            j = code.find("\n", i)
            i = n if j < 0 else j
        elif code.startswith("/*", i):
            j = code.find("*/", i + 2)
            i = n if j < 0 else j + 2
        elif c == '"' or (c == '@' and i + 1 < n and code[i + 1] == '"') or (c == '$' and i + 1 < n and code[i + 1] == '"'):
            verbatim = c == '@'
            j = i + (2 if c in "@$" else 1)
            while j < n:
                if not verbatim and code[j] == "\\":
                    j += 2
                    continue
                if code[j] == '"':
                    if verbatim and j + 1 < n and code[j + 1] == '"':
                        j += 2
                        continue
                    break
                j += 1
            out.append('""')
            i = j + 1
        elif c == "'":
            j = i + 1
            while j < n and code[j] != "'":
                j += 2 if code[j] == "\\" else 1
            out.append("' '")
            i = j + 1
        else:
            out.append(c)
            i += 1
    return "".join(out)


def match_brace(s, i):
    """s[i] == '{' -> index after the matching '}'"""
    depth = 0
    for j in range(i, len(s)):
        if s[j] == "{":
            depth += 1
        elif s[j] == "}":
            depth -= 1
            if depth == 0:
                return j + 1
    return len(s)


def match_paren(s, i):
    depth = 0
    for j in range(i, len(s)):
        if s[j] == "(":
            depth += 1
        elif s[j] == ")":
            depth -= 1
            if depth == 0:
                return j + 1
    return len(s)


def expr_end(s, i):
    """end of an expression-bodied member starting at i (stops at ';' at depth 0)"""
    depth = 0
    for j in range(i, len(s)):
        ch = s[j]
        if ch in "({[":
            depth += 1
        elif ch in ")}]":
            depth -= 1
            if depth < 0:
                return j
        elif ch == ";" and depth == 0:
            return j
    return len(s)


def split_args(argtext):
    args, depth, cur = [], 0, []
    for ch in argtext:
        if ch in "({[<":
            depth += 1
        elif ch in ")}]>":
            depth -= 1
        if ch == "," and depth == 0:
            args.append("".join(cur).strip())
            cur = []
        else:
            cur.append(ch)
    if cur:
        args.append("".join(cur).strip())
    return args


def main(roots):
    files = {}
    for root in roots:
        for dp, _, fns in os.walk(root):
            for fn in fns:
                p = os.path.join(dp, fn)
                if not fn.endswith(".cs") or fn.endswith(".g.cs") or any(s in p.replace("\\", "/") for s in SKIP_DIRS):
                    continue
                with open(p, encoding="utf-8-sig", errors="replace") as f:
                    files[p] = strip(f.read())

    methods = defaultdict(list)   # name -> [(file, body)]
    for p, s in files.items():
        for m in METHOD_RE.finditer(s):
            name = m.group(1)
            if name in ("if", "for", "foreach", "while", "switch", "catch", "using", "lock", "return", "new"):
                continue
            start = m.end() - len(m.group(3))
            if m.group(3) == "{":
                body = s[start:match_brace(s, start)]
            else:
                body = s[start:expr_end(s, start + 2)]
            methods[name].append((p, body))

    def fired(body):
        out = set()
        for rx, evs in FIRES:
            if rx.search(body):
                out.update(evs)
        return out

    def reach(body, file, maxdepth=4):
        """BFS over called method names; returns {event: path}"""
        found = {}
        seen = set()
        q = deque([(body, file, [], 0)])
        budget = 400
        while q and budget > 0:
            b, f, path, d = q.popleft()
            budget -= 1
            for ev in fired(b):
                found.setdefault(ev, path)
            if d >= maxdepth:
                continue
            for cm in CALL_RE.finditer(b):
                name = cm.group(1)
                if name in COMMON or name not in methods or name in seen:
                    continue
                seen.add(name)
                defs = methods[name]
                if len(defs) > 3:   # ambiguous name: skip
                    continue
                for (pf, pb) in defs:
                    q.append((pb, pf, path + [name + "@" + os.path.basename(pf)], d + 1))
        return found

    handlers = []   # (file, line, listened set, handler text, body, label)
    for p, s in files.items():
        # trigger variable -> events registered on it in this file
        trig_events = defaultdict(set)
        for m in re.finditer(r"\b(TriggerRegister\w+)\s*\(", s):
            end = match_paren(s, m.end() - 1)
            args = split_args(s[m.end():end - 1])
            if not args:
                continue
            ev_text = m.group(1) + " " + " ".join(args[1:])
            for rx, ev in LISTEN:
                if rx.search(ev_text):
                    trig_events[args[0]].add(ev)

        def handler_body(h):
            h = h.strip()
            if "=>" in h:
                i = h.index("=>") + 2
                return h[i:]
            name = re.sub(r"^.*\.", "", h).strip()
            return " ".join(b for (pf, b) in methods.get(name, []) if pf == p) or " ".join(b for (_, b) in methods.get(name, [])[:2])

        for m in re.finditer(r"\b(TriggerAddAction|TriggerAddCondition)\s*\(", s):
            end = match_paren(s, m.end() - 1)
            args = split_args(s[m.end():end - 1])
            if len(args) < 2:
                continue
            evs = trig_events.get(args[0], set())
            h = args[1]
            hm = re.match(r"^(?:Condition|Filter)\s*\((.*)\)$", h, re.S)
            if hm:
                h = hm.group(1)
            line = s.count("\n", 0, m.start()) + 1
            handlers.append((p, line, evs, h, handler_body(h), m.group(1)))
        for m in re.finditer(r"PlayerUnitEvents\.Register\s*\(", s):
            end = match_paren(s, m.end() - 1)
            args = split_args(s[m.end():end - 1])
            if len(args) < 2:
                continue
            evs = {ev for rx, ev in LISTEN if rx.search(args[0])}
            line = s.count("\n", 0, m.start()) + 1
            dispatch = re.match(r"^\w+\.(On\w+)$", args[1].strip())
            if dispatch and len(methods.get(dispatch.group(1), [])) > 3:
                # interface dispatch (trait registries): every implementation is a handler of its own
                for (pf, body) in methods[dispatch.group(1)]:
                    handlers.append((pf, 0, evs, dispatch.group(1) + " (via " + os.path.basename(p) + ":" + str(line) + ")",
                                     body, "trait"))
                continue
            handlers.append((p, line, evs, args[1], handler_body(args[1]), "PlayerUnitEvents"))

    graph = defaultdict(lambda: defaultdict(list))
    flagged = []
    for (p, line, evs, h, body, how) in handlers:
        f = reach(body, p)
        rel = p.replace("\\", "/").split("/src/")[-1]
        for ev_in in evs:
            for ev_out, path in f.items():
                graph[ev_in][ev_out].append(f"{rel}:{line}")
        loop = evs & set(f)
        if loop:
            flagged.append((rel, line, sorted(evs), {e: f[e] for e in loop}, h[:70].replace("\n", " ")))

    print(f"{len(files)} files, {sum(len(v) for v in methods.values())} methods, {len(handlers)} handlers\n")
    print("== handlers that can fire the event class they listen to (self-loop candidates)")
    for rel, line, evs, loops, h in sorted(flagged):
        print(f"{rel}:{line}  listens {','.join(evs)}  handler {h}")
        for e, path in loops.items():
            print(f"    -> {e} via {' > '.join(path) if path else '(directly)'}")
    if os.environ.get("EDGES"):
        print("\n== edges")
        for (p2, line, evs, h, body, how) in handlers:
            f = reach(body, p2)
            rel = p2.replace("\\", "/").split("/src/")[-1]
            for ev_in in sorted(evs):
                for ev_out in sorted(f):
                    print(f"EDGE {ev_in}->{ev_out} {rel} :: {h[:60].strip()} :: via {' > '.join(f[ev_out]) or '(directly)'}")
    print("\n== event-class graph (listened -> fired: number of handlers)")
    for a in sorted(graph):
        print("  " + a + " -> " + ", ".join(f"{b}:{len(v)}" for b, v in sorted(graph[a].items())))


if __name__ == "__main__":
    roots = sys.argv[1:]
    if not roots:
        repo = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
        roots = [os.path.join(repo, "src", "WarcraftLegacies.Source"), os.path.join(repo, "src", "MacroTools")]
    main(roots)

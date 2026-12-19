"""Verify that every DummyCasterManager cast's order matches its ability's base order.

0.85.6 (Stage 0b): catches bugs like NafienSpells.cs:203 casting AZu6 (base ACtb, order "creepthunderbolt") with
ORDER_FIREBOLT instead of ORDER_CREEP_THUNDERBOLT.

Expected order for an ability id:
- If custom ability has OldId == "ANcl" (Channel): level-1 Ncl6 from mapdata/WarcraftLegacies/AbilityData/<id>.json.
- Otherwise: stock order from War3Api AbilityLoader.cs (TextOrderStringUseTurnOnRaw) for OldId (or the id itself).

Usage (repo root):
  python3 tools/shattered-legacies/content/check_dummy_orders.py
"""
import glob
import json
import os
import re
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(ROOT, "src")
MAPD = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
LOADER = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "AbilityLoader.cs")
ENUM = os.path.join(SRC, "War3Api.Object", "Generated", "1.36.0.20257", "Enums", "AbilityType.cs")
ORDER_IDS_FILE = os.path.join(SRC, "MacroTools.Shared", "OrderIds.cs")

ORDER_ALIAS = {
    "ORDER_WAR_STOMP": "stomp",
    "ORDER_ABOLISH_MAGIC": "autodispel",
    "ORDER_FROST_BOLT": "creepthunderbolt",
    "ORDER_BESERK": "berserk",
    "ORDER_FORKED_LIGHTING": "forkedlightning",
    "ORDER_TRANSFUSE": "transmute",
    "ORDER_FERAL_SPIRIT": "spiritwolf",
    "ORDER_SHADOW_MELD": "ambush",
    "ORDER_DREADLORD_INFERNO": "inferno",
    "ORDER_SHADOW_HUNTER_HEX": "hex",
    "ORDER_BIG_BAD_VOODOO": "voodoo",
    "ORDER_SUMMON_PHOENIX": "phoenixfire",
    "ORDER_HORSE": "mount",
    "ORDER_AURA_UNHOLY": "unholyaura",
    "ORDER_THUNDER_BOLT": "thunderbolt",
    "ORDER_THUNDER_CLAP": "thunderclap",
    "ORDER_CREEP_THUNDERBOLT": "creepthunderbolt",
    "ORDER_CREEP_THUNDERCLAP": "creepthunderclap",
}

EQUIVALENT_ORDERS = {
    "stomp": {"stomp", "warstomp"},
    "warstomp": {"stomp", "warstomp"},
    "autodispel": {"autodispel", "abolishmagic"},
    "abolishmagic": {"autodispel", "abolishmagic"},
    "creepthunderbolt": {"creepthunderbolt", "frostbolt"},
    "frostbolt": {"creepthunderbolt", "frostbolt"},
}


def load_stock_orders():
    names = {name: code for code, name in re.findall(
        r"\('(\w{4})'\)\.</summary>\s*(\w+) =", open(ENUM, encoding="utf-8-sig").read())}
    out = {}
    text = open(LOADER, encoding="utf-8-sig").read()
    for m in re.finditer(r"protected virtual \w+ Load(\w+)\(ObjectDatabaseBase db\)\s*\{(.*?)\n        \}", text, re.S):
        code = names.get(m.group(1))
        o = re.search(r'TextOrderStringUseTurnOnRaw = "([^"]*)"', m.group(2))
        if code and o and o.group(1):
            out[code] = o.group(1).lower()
    return out


def load_ability_orders(stock):
    out = dict(stock)
    for jf in glob.glob(os.path.join(MAPD, "AbilityData", "*.json")):
        oid = os.path.basename(jf)[:-5]
        d = json.load(open(jf, encoding="utf-8-sig"))
        old = d.get("OldId", "")
        if old == "ANcl":
            ncl6 = None
            for m in d.get("Modifications", []):
                if m.get("Id") == "Ncl6" and isinstance(m.get("Value"), str):
                    if m.get("Level") in (None, 1) or ncl6 is None:
                        ncl6 = m["Value"]
            out[oid] = (ncl6 or "channel").lower()
        elif old in stock:
            out[oid] = stock[old]
    return out


def fourcc_from_int(n):
    try:
        s = struct.pack(">I", n).decode("ascii")
        return s if s.isalnum() else None
    except Exception:
        return None


def load_symbol_tables():
    abil_syms = {}
    for cs in glob.glob(os.path.join(SRC, "**", "*.cs"), recursive=True):
        if "/bin/" in cs or "/obj/" in cs or "War3Api.Object" in cs:
            continue
        text = open(cs, encoding="utf-8-sig", errors="replace").read()
        for m in re.finditer(r"(?m)^[^\n]*\b(\w+)\s*=\s*FourCC\(\"(\w{4})\"\)", text):
            if "private " not in m.group(0):
                abil_syms[m.group(1)] = m.group(2)
        for m in re.finditer(r"(?m)^[^\n]*const\s+int\s+(\w+)\s*=\s*(\d{9,10})\s*;", text):
            if "private " not in m.group(0):
                c = fourcc_from_int(int(m.group(2)))
                if c:
                    abil_syms[m.group(1)] = c
    order_syms = {}
    if os.path.exists(ORDER_IDS_FILE):
        text = open(ORDER_IDS_FILE, encoding="utf-8-sig", errors="replace").read()
        for m in re.finditer(r"const\s+int\s+(ORDER_\w+)\s*=\s*(\d+)\s*;", text):
            name = m.group(1)
            order_syms[name] = ORDER_ALIAS.get(name, name[len("ORDER_"):].replace("_", "").lower())
    return abil_syms, order_syms


def resolve_abil(expr, local_syms, global_syms):
    expr = expr.strip()
    m = re.match(r'FourCC\("(\w{4})"\)', expr)
    if m:
        return m.group(1)
    short = expr.split(".")[-1]
    if short in local_syms:
        return local_syms[short]
    if short in global_syms:
        return global_syms[short]
    m = re.match(r"ABILITY_(\w{4})_", short)
    if m:
        return m.group(1)
    return None


def resolve_order(expr, order_syms):
    expr = expr.strip()
    m = re.match(r'OrderId\("([^"]+)"\)', expr)
    if m:
        return m.group(1).lower()
    short = expr.split(".")[-1]
    if short in order_syms:
        return order_syms[short]
    if short in ORDER_ALIAS:
        return ORDER_ALIAS[short]
    if short.startswith("ORDER_"):
        return short[len("ORDER_"):].replace("_", "").lower()
    return None


def orders_match(actual, expected):
    actual, expected = actual.lower(), expected.lower()
    if actual == expected:
        return True
    eq = EQUIVALENT_ORDERS.get(expected)
    return bool(eq and actual in eq)


def enclosing_brace_block(text, pos):
    """Return (start, end) of the innermost {...} enclosing pos."""
    depth = 0
    start = -1
    for i in range(pos, -1, -1):
        ch = text[i]
        if ch == "}":
            depth += 1
        elif ch == "{":
            if depth == 0:
                start = i
                break
            depth -= 1
    if start < 0:
        return None
    depth = 0
    for j in range(start, len(text)):
        ch = text[j]
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return (start, j + 1)
    return None


def main():
    if not os.path.exists(LOADER):
        print("check_dummy_orders: War3Api AbilityLoader not found -- skipped")
        return 0

    stock = load_stock_orders()
    abil_orders = load_ability_orders(stock)
    global_syms, order_syms = load_symbol_tables()

    checked = 0
    errors = []

    call_re = re.compile(
        r"\.(CastUnit|CastPoint|CastNoTarget|ChannelOnPoint|ChannelAtCaster)\s*\(\s*"
        r"[^,]+,\s*([^,]+),\s*([^,\)]+)",
        re.S,
    )
    pair_patterns = [
        (re.compile(r"\bDummyAbilityId\s*=\s*([^,\r\n}]+)"), re.compile(r"\bDummyAbilityOrderId\s*=\s*([^,\r\n}]+)")),
        (re.compile(r"\bStunId\s*=\s*([^,\r\n}]+)"), re.compile(r"\bStunOrder\s*=\s*([^,\r\n}]+)")),
    ]

    for cs in sorted(glob.glob(os.path.join(SRC, "WarcraftLegacies.Source", "**", "*.cs"), recursive=True)):
        text = open(cs, encoding="utf-8-sig", errors="replace").read()
        if "DummyCaster" not in text and "DummyAbilityOrderId" not in text and "StunOrder" not in text:
            continue
        rel = os.path.relpath(cs, ROOT)

        local_syms = {}
        for m in re.finditer(r"\b(\w+)\s*=\s*FourCC\(\"(\w{4})\"\)", text):
            local_syms[m.group(1)] = m.group(2)
        for m in re.finditer(r"\b(\w+)\s*=\s*(ABILITY_\w{4}_\w+)", text):
            if m.group(2) in global_syms:
                local_syms[m.group(1)] = global_syms[m.group(2)]
            else:
                am = re.match(r"ABILITY_(\w{4})_", m.group(2))
                if am:
                    local_syms[m.group(1)] = am.group(1)

        for m in call_re.finditer(text):
            aid = resolve_abil(m.group(2), local_syms, global_syms)
            act = resolve_order(m.group(3), order_syms)
            if not aid or not act:
                continue
            exp = abil_orders.get(aid)
            if not exp:
                continue
            checked += 1
            if not orders_match(act, exp):
                line = text.count("\n", 0, m.start()) + 1
                errors.append(f"{rel}:{line}: {aid} cast with {m.group(3).strip()} ({act!r}), expected {exp!r}")

        for id_re, ord_re in pair_patterns:
            for om in ord_re.finditer(text):
                blk = enclosing_brace_block(text, om.start())
                if not blk:
                    continue
                window = text[blk[0]:blk[1]]
                im = id_re.search(window)
                if not im:
                    continue
                aid = resolve_abil(im.group(1), local_syms, global_syms)
                act = resolve_order(om.group(1), order_syms)
                if not aid or not act:
                    continue
                exp = abil_orders.get(aid)
                if not exp:
                    continue
                checked += 1
                if not orders_match(act, exp):
                    line = text.count("\n", 0, om.start()) + 1
                    errors.append(f"{rel}:{line}: {aid} paired with {om.group(1).strip()} ({act!r}), expected {exp!r}")

    for e in errors:
        print(f"  [ERROR] {e}")
    print(f"check_dummy_orders: checked {checked} casts, {len(errors)} error(s)")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())

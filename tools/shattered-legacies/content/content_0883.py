"""0.88.3 (N93): the Demon Gates of Outland grow by quest (Events/DemonGates.cs), so their upgrade buttons go.

  python3 tools/shattered-legacies/content/content_0883.py          write (idempotent)

  * n081, n000, n05F: "uupt" (Upgrades To) empty -- no upgrade by hand or by a bot;
  * n081: a tooltip that says what wakes and upgrades it (English and zhCN).
Run gen_build_data.py afterwards (the bots' list of building upgrades).
"""
import json
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
MAP = os.path.join(ROOT, "mapdata", "WarcraftLegacies")
TEXT = ("A gate of the Burning Crusade. It wakes when the Dark Portal opens and summons demons from then on. It is upgraded "
        "for free: one gate each for holding Nethergarde Keep, holding Deadwind Pass and destroying Stormwind Keep. The "
        "demon of an upgraded gate can be changed at the Hourglass of Fate.")
TEXT_ZH = "燃烧远征的传送门。黑暗之门开启后苏醒并开始召唤恶魔。可免费升级：控制守望堡、控制逆风小径、摧毁暴风城要塞各升级一座。升级后的恶魔种类可在命运沙漏处更换。"


def edit(folder, code, values):
    path = os.path.join(MAP, folder, code + ".json")
    raw = open(path, encoding="utf-8", newline="").read()
    bom = raw.startswith("\ufeff")
    data = json.loads(raw.lstrip("\ufeff"))
    for field, value in values.items():
        entry = next(m for m in data["Modifications"] if m["Id"] == field)
        entry["Value"] = value
    text = json.dumps(data, indent=2, ensure_ascii=False)
    if raw.endswith("\n"):
        text += "\n"
    if "\r\n" in raw:
        text = text.replace("\n", "\r\n")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(("\ufeff" if bom else "") + text)


def main():
    edit("UnitData", "n081", {"uupt": "", "utub": TEXT})
    edit("UnitData", "n000", {"uupt": ""})
    edit("UnitData", "n05F", {"uupt": ""})
    edit("UnitData.zhCN", "n081", {"utub": TEXT_ZH})
    print("content_0883: 3 Demon Gates without upgrade buttons, 2 tooltips")


if __name__ == "__main__":
    main()

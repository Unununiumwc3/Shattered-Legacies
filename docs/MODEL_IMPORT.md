# Importing a model (Reforged or classic) for the classic look

For AI agents and the maintainer. No Warcraft installation is needed. Run the scripts, do not rewrite them; if one has
a bug, fix it in its own commit and say so. `S=tools/shattered-legacies/models`

Needs `pip install numpy pillow scipy`. Keep downloads and converter output outside the repo (`/tmp/model`).

## 1. Which kind of model is it?

- **Classic** (MDX version 800, `.blp` textures): nothing to convert. Copy it into the layout of step 4 and go on there.
- **Reforged** (version 900 or 1000, HD shader, `.dds` textures): steps 2 and 3.
- **Version above 1000**: the converter skips it with a message. Report that; never patch the version number.

## 2. Convert

`python3 $S/wc3_hd2sd.py MODEL.zip_OR_FOLDER -o /tmp/model/out`

- Textures shipped with the pack are baked. Textures that belong to Reforged itself are painted from the mesh.
- `painted from the mesh: NAME=palette` shows the guesses. Correct them with `--paint NAME=PALETTE` (repeatable), with
  a colour if needed: `--paint NAME=cloth:120,30,30`. The palettes are listed in `-h`; `glow` is for eyes and flames.
- PopcornFX effects are removed, classic models cannot hold them.

## 3. Look at it -- this part cannot be scripted

`python3 $S/wc3_preview.py /tmp/model/out/NAME.mdx -o /tmp/model/NAME.png`, also for `NAME_Portrait.mdx`.
Open the picture and compare it with the pack's icon or screenshots:

- right material on every part, no part grey or in a wrong palette
- team colour (shown red) in sensible places
- no holes, no parts that should only appear on death

Adjust `--paint`, `--max-tris` or `--brightness` and repeat, at most three rounds. Then show the maintainer the
preview and WAIT for his answer. In the sandbox: copy the pictures to `/home/agent/outbox/`, he opens them from there.

## 4. Install

Layout: `NAME.mdx`, `NAME_Portrait.mdx`, `war3mapImported/*.blp`, `ReplaceableTextures/CommandButtons/BTN*.blp`.
Extensions in lower case, no spaces, only one dot. If the pack has no `DISBTN` icon, make a darkened grey one in
`CommandButtonsDisabled/`.

- New look for an existing unit: `python3 $S/wl_install_model.py /tmp/model/out --map WarcraftLegacies --unit ID --dry-run`
- New unit: add `--copy-from EXISTING_ID --set unam="Name"` and an unused `--unit` id (rule 4 in `AGENTS.md`).
- Size: `--scale`. Read the output of `--dry-run`, then run it without.

It copies the imports, edits only the needed JSON values and stages everything.
- `NOTE: ... seems unused now`: the old model has no user left. Ask before deleting it.
- `exists with other content`: ask before using `--force`.
- Only the look changes: leave name, stats and tooltips alone unless asked. `UnitData.zhCN` holds translations.
- A new unit must be reachable in the game (trained, placed or created by script).
- Compare the animation names with the abilities and scripts that play animations on this unit.

## 5. Credits

Name, author, link and conditions go into the table in `docs/ASSETS.md` (create it if it is missing), the author into
`Thanks` in `src/WarcraftLegacies.Source/GameLogic/InfoQuests.cs` unless he is already there. For converted models:
"based on work by AUTHOR".

## 6. Check and commit

`check_json.py`, `check_model_paths.py`, `check_case_collisions.py` (all in `tools/shattered-legacies/content/`), then commit.

Git LFS: the maintainer's computer stores `.mdx` and `.blp` in LFS. In agy's sandbox git keeps them as normal files on
purpose; they become LFS files when he imports the work. Do not run `git lfs install` there. Everywhere else
`wl_install_model.py --verify-lfs` proves that the committed assets are LFS pointers.

Always say what was not checked: size, click box, sounds and effects can only be judged in the game.

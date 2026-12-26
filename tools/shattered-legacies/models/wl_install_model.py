#!/usr/bin/env python3
"""wl_install_model - put a converted model into a WarcraftLegacies checkout (imports, unit JSON, Git LFS).

  reuse a unit : python wl_install_model.py OUT --repo . --map WarcraftLegacies --unit ID
  new unit     : python wl_install_model.py OUT --repo . --map WarcraftLegacies --unit NEW_ID --copy-from ID --set unam="Bone Lord"
  check only   : add --dry-run          verify a commit : --verify-lfs

Stages the files with git add; never commits or pushes.
"""
import argparse, hashlib, json, re, shutil, subprocess, sys
from pathlib import Path

POINTER = b'version https://git-lfs.github.com/spec/v1'
TYPES = {'usca': 1, 'ussc': 1}                      # 1 = real, 3 = string; int fields carry no Type


def die(msg): sys.exit('ERROR: ' + msg)


def git(repo, *a, ok=False, text=True):
    r = subprocess.run(['git', '-C', str(repo), *a], capture_output=True, text=text)
    if r.returncode and not ok: die(f"git {' '.join(a)}: {r.stderr if text else r.stderr.decode()}")
    return r.stdout


def oid(data):
    if data.startswith(POINTER): return re.search(rb'sha256:([0-9a-f]{64})', data)[1].decode()
    return hashlib.sha256(data).hexdigest()


def plain_git(repo):
    """agy's sandbox: git keeps models as normal files there (filter.lfs.clean = cat, set by sl-tools/0-setup.sh).
    They travel inside the maintainer's patch and become LFS files when he stages them on his computer."""
    return git(repo, 'config', 'filter.lfs.clean', ok=True).strip() == 'cat'


def check_lfs(repo, paths):
    """every path must be routed through LFS by .gitattributes (patterns are case sensitive on Linux)"""
    if subprocess.run(['git', 'lfs', 'version'], capture_output=True).returncode: die('git-lfs is not installed (apt-get install git-lfs)')
    if not git(repo, 'config', 'filter.lfs.clean', ok=True).strip(): git(repo, 'lfs', 'install', '--local')
    out = git(repo, 'check-attr', 'filter', '--', *paths)
    bad = [l for l in out.splitlines() if not l.endswith(': lfs')]
    if bad: die('not covered by LFS in .gitattributes:\n  ' + '\n  '.join(bad))


def staged_are_pointers(repo, paths):
    for p in paths:
        blob = git(repo, 'show', ':' + p, text=False)
        if not blob.startswith(POINTER): die(f'{p} was staged as a normal file, not as an LFS pointer')
        f = Path(git(repo, 'rev-parse', '--git-path', 'lfs/objects').strip()); f = f if f.is_absolute() else Path(repo) / f
        h = oid(blob)
        if not (f / h[:2] / h[2:4] / h).is_file(): die(f'LFS object for {p} is missing locally')


def read_unit(path):
    text = path.read_bytes().decode('utf-8'); return text, json.loads(text)


def set_field(text, fid, value):
    """change one modification in place, leaving every other byte of the file alone"""
    v = json.dumps(value, ensure_ascii=False)
    hit = re.search(r'("Id":\s*"%s"[^{}]*?"Value":\s*)("(?:[^"\\]|\\.)*"|[-+0-9.eE]+)' % re.escape(fid), text)
    if hit: return text[:hit.start(2)] + v + text[hit.end(2):]
    typ = 3 if isinstance(value, str) else TYPES.get(fid)
    entry = f'    {{\n      "Id": "{fid}",\n' + (f'      "Type": {typ},\n' if typ is not None else '') + f'      "Value": {v}\n    }}'
    end = text.rindex(']'); body = text[:end].rstrip()
    return body + ('' if body.endswith('[') else ',') + '\n' + entry + '\n  ' + text[end:]


def find_unit(folder, uid):
    """ids are case sensitive (U000 and u000 differ), and so is this lookup"""
    f = folder / f'{uid}.json'
    if f.is_file() and f.name in {x.name for x in folder.glob('*.json')}: return f


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('converted', nargs='?', help='output folder of wc3_hd2sd.py'); ap.add_argument('--repo', default='.')
    ap.add_argument('--map', action='append', default=[], help='folder below mapdata/, repeatable'); ap.add_argument('--unit', help='4 character unit id')
    ap.add_argument('--copy-from', help='create --unit as a copy of this unit'); ap.add_argument('--model', help='file name, if there are several models')
    ap.add_argument('--icon', help='BTN*.blp, or "keep"'); ap.add_argument('--scale', type=float); ap.add_argument('--set', action='append', default=[], metavar='FIELD=VALUE')
    ap.add_argument('--force', action='store_true', help='overwrite imports that differ'); ap.add_argument('--dry-run', action='store_true')
    ap.add_argument('--verify-lfs', action='store_true', help='only check that all staged/committed changes against HEAD~ use LFS')
    o = ap.parse_args(); repo = Path(git(o.repo, 'rev-parse', '--show-toplevel').strip())
    if o.verify_lfs:
        if plain_git(repo): die('this clone keeps models as normal files (sandbox); LFS is checked on the maintainer\'s computer')
        ps = {p for a in (['diff', '--cached', '--name-only', '--diff-filter=AM'], ['diff', '--name-only', '--diff-filter=AM', 'HEAD~1', 'HEAD']) for p in git(repo, '-c', 'core.quotepath=off', *a, ok=True).splitlines()}
        ps = [p for p in ps if p.lower().endswith(('.mdx', '.blp'))]; staged_are_pointers(repo, ps); print(f'{len(ps)} asset(s) are proper LFS pointers with local objects'); return
    if not (o.converted and o.map and o.unit): ap.error('converted folder, --map and --unit are required')
    if len(o.unit) != 4: die('a unit id has 4 characters')
    src = Path(o.converted); files = sorted(p for p in src.rglob('*') if p.suffix in ('.mdx', '.blp'))
    odd = [p.name for p in src.rglob('*') if p.is_file() and p.suffix.lower() in ('.mdx', '.blp', '.dds') and p not in files]
    if odd: die('rename to lower case .mdx/.blp (LFS and .gitignore rules are case sensitive): ' + ', '.join(odd))
    models = [p for p in files if p.suffix == '.mdx' and not p.stem.lower().endswith('_portrait')]
    if o.model: models = [p for p in models if p.name == o.model]
    if len(models) != 1: die('choose one with --model: ' + ', '.join(p.name for p in models))
    model = models[0]; used = {model, model.with_name(model.stem + '_Portrait.mdx')}
    files = [p for p in files if p.suffix != '.mdx' or p in used]
    icons = [p for p in files if p.parent.name == 'CommandButtons']
    icon = None if o.icon == 'keep' else o.icon or (icons[0].name if len(icons) == 1 else None)
    todo, edits = [], []
    for m in o.map:
        base = repo / 'mapdata' / m
        if not (base / 'UnitData').is_dir(): die(f'{base}/UnitData not found')
        have = {str(p.relative_to(base / 'Imports')).lower(): p for p in (base / 'Imports').rglob('*') if p.is_file()}
        for f in files:
            rel = f.relative_to(src) if f.suffix == '.blp' else Path('war3mapImported') / f.name
            old = have.get(str(rel).lower())
            if old:
                if oid(old.read_bytes()) == oid(f.read_bytes()): print('same, kept :', old.relative_to(repo)); continue
                if not o.force: die(f'{old.relative_to(repo)} exists with other content (use --force to replace it, or rename)')
            todo.append((f, old or base / 'Imports' / rel))
        folder = base / 'UnitData'; target = folder / f'{o.unit}.json'; exists = find_unit(folder, o.unit)
        if o.copy_from:
            clash = [x.name for x in folder.glob('*.json') if x.stem.lower() == o.unit.lower()]
            if clash: die(f'id {o.unit} is taken (or differs only in case): {clash}')
            s = find_unit(folder, o.copy_from) or die(f'{o.copy_from} not found in {m}')
            text, d = read_unit(s)
            text = re.sub(r'("NewId":\s*")[^"]*"', lambda k: k[1] + o.unit + '"', text, count=1) if 'NewId' in d else \
                re.sub(r'("OldId":\s*"[^"]*",)', lambda k: k[1] + f'\n  "NewId": "{o.unit}",', text, count=1)
        else:
            if not exists: die(f'{o.unit} not found in {m}; to create it use --copy-from')
            text, d = read_unit(exists)
        old_text = '' if o.copy_from else text
        ch = {'umdl': f'war3mapImported\\{model.stem}.mdl'}          # the repo writes .mdl in unit data
        if icon: ch['uico'] = f'ReplaceableTextures\\CommandButtons\\{icon}'
        if o.scale: ch['usca'] = int(o.scale) if o.scale == int(o.scale) else o.scale
        for kv in o.set:
            k, v = kv.split('=', 1); cur = next((x['Value'] for x in d['Modifications'] if x['Id'] == k), None)
            if isinstance(cur, (int, float)): v = json.loads(v)
            elif cur is None and re.fullmatch(r'-?\d+(\.\d+)?', v): die(f'{k} is not set yet and looks numeric; add it by hand with the right Type')
            ch[k] = v
        for k, v in ch.items():
            print(f"{m} {o.unit} {k}: {next((x['Value'] for x in d['Modifications'] if x['Id'] == k), None)!r} -> {v!r}"); text = set_field(text, k, v)
        now = {x['Id']: x['Value'] for x in json.loads(text)['Modifications'] if x['Id'] in ch}
        assert now == ch, 'JSON edit failed'
        if text != old_text: edits.append((target, text))
    rel = [str(d.relative_to(repo)) for _, d in todo]
    plain = plain_git(repo)
    if rel and not plain: check_lfs(repo, rel)
    for f, d in todo: print('import     :', d.relative_to(repo))
    for m in {} if o.copy_from else dict.fromkeys(o.map):
        old = next((x['Value'] for x in read_unit(repo / 'mapdata' / m / 'UnitData' / f'{o.unit}.json')[1]['Modifications'] if x['Id'] == 'umdl'), '')
        stem = re.split(r'[\\/]', old)[-1].rsplit('.', 1)[0]
        if not old or stem == model.stem: continue
        base = repo / 'mapdata' / m; mine = base / 'UnitData' / f'{o.unit}.json'
        imp = [p for p in (base / 'Imports').rglob('*') if p.suffix.lower() == '.mdx' and p.stem.lower() == stem.lower()]
        others = [p for p in [*base.rglob('*.json'), *(repo / 'src').rglob('*.cs')] if p != mine and 'Doodads' not in p.parts and stem.lower() in p.read_text('utf-8', 'ignore').lower()]
        if imp and not others: print(f'NOTE: {imp[0].relative_to(repo)} seems unused now; ImportedModelTests fails on unused models')
    if o.dry_run: print('dry run, nothing written'); return
    for f, d in todo: d.parent.mkdir(parents=True, exist_ok=True); shutil.copyfile(f, d)
    for p, t in edits: p.write_bytes(t.encode('utf-8'))
    js = [str(p.relative_to(repo)) for p, _ in edits]
    if rel or js: git(repo, 'add', '--sparse', '--', *rel, *js)
    ignored = set(rel + js) - set(git(repo, '-c', 'core.quotepath=off', 'ls-files', '--', *rel, *js).splitlines()) if rel or js else set()
    if ignored: die('git ignores: ' + ', '.join(ignored))
    if plain: print(f'staged {len(rel)} asset(s) as normal files (sandbox, no LFS) and {len(js)} JSON file(s); nothing committed'); return
    staged_are_pointers(repo, rel); print(f'staged {len(rel)} LFS asset(s) and {len(js)} JSON file(s); nothing committed')


if __name__ == '__main__': main()

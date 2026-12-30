"""Add package notices to isolated Windows candidates. No uploads or Steam login."""
import argparse
import csv
import hashlib
import json
import zipfile
import shutil
import re
from pathlib import Path

# Package names mapped to the assembly prefixes present in the Mono player.
# PackageCache also contains editor tools. Only include matches to shipped files.
MODULES = {
    "2d.common": "Unity.2D.Common.", "2d.spriteshape": "Unity.2D.SpriteShape.",
    "2d.tilemap.extras": "Unity.2D.Tilemap.Extras.", "ai.assistant": "Unity.AI.",
    "burst": "Unity.Burst.", "collections": "Unity.Collections.",
    "inputsystem": "Unity.InputSystem.", "mathematics": "Unity.Mathematics.",
    "multiplayer.center": "Unity.Multiplayer.Center.", "nuget.newtonsoft-json": "Newtonsoft.Json.",
    "render-pipelines.core": "Unity.RenderPipelines.Core.",
    "render-pipelines.universal": "Unity.RenderPipelines.Universal.",
    "render-pipelines.universal-config": "Unity.RenderPipelines.Universal.Config.",
    "shadergraph": "Unity.RenderPipelines.ShaderGraph.", "ugui": "Unity.TextMeshPro.",
    "timeline": "Unity.Timeline.", "visualscripting": "Unity.VisualScripting."
}

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def entries(path):
    return {p.relative_to(path).as_posix():digest(p) for p in sorted(path.rglob('*')) if p.is_file()}

def ensure(condition, error):
    if not condition:
        raise ValueError(error)

def package_notices(game, source, evidence):
    lock = json.loads((game/'Packages/packages-lock.json').read_text('utf-8-sig'))['dependencies']
    libs = [x.name for x in sorted((source/'OrbitSweeper_Data/Managed').glob('*.dll'))]
    notices = ["Orbit Sweeper | Unity package notices",
               "The following package notices may cover components used only during development. "
               "The text below is supplied by the packages. See also Galmuri-OFL.txt."]
    records = []
    for key, prefix in MODULES.items():
        matches = [n for n in libs if n.startswith(prefix)]
        if not matches:
            continue
        name = 'com.unity.'+key
        version = lock[name]['version']
        packages = [p for p in (game/'Library/PackageCache').glob(name+'@*')
                    if json.loads((p/'package.json').read_text('utf-8-sig'))['version'] == version]
        ensure(len(packages)==1, 'Check cached package '+name)
        docs = [f for f in sorted(packages[0].iterdir())
                if re.fullmatch(r'(license|third *party *notices)\.(md|txt)',f.name,re.I)]
        ensure(docs,'No notice for '+name)
        for f in docs:
            records.append([name,version,', '.join(matches),f.name,digest(f)])
            notices.append('----- '+name+' '+version+' / '+f.name+' -----')
            notices.append(f.read_text('utf-8-sig'))
    result = '\n\n'.join(notices)+'\n'
    ensure('James Newton-King' in result, 'Json.NET notice missing')
    with (evidence/'unity-packages.csv').open('w',encoding='utf-8-sig',newline='') as stream:
        w=csv.writer(stream)
        w.writerow(['Package','Version','Assembly indicator','License file','SHA256'])
        w.writerows(records)
    return result

def stage(root, game, dest):
    ensure(not dest.exists(),'Use a fresh output directory')
    source = root/'OrbitSweeper-steam'
    dest.mkdir(parents=True)
    notices = package_notices(game,source,dest)
    for channel in ['standalone','steam','stove']:
        name = 'OrbitSweeper-'+channel
        src = root/name
        ensure((src/'OrbitSweeper.exe').is_file() and (src/'Galmuri-OFL.txt').is_file(),name)
        with (root/(name+'.manifest.csv')).open(encoding='utf-8-sig') as f:
            expected = {row['File'].replace('\\','/'):row['SHA256'].lower() for row in csv.DictReader(f)}
        ensure(entries(src)==expected,'Input hash mismatch '+name)
        ensure(not any(re.search(r'(?:^|/)(?:\.git|steam_appid\.txt|DRMChecker(?:V3)?\.dll|playlog[^/]*|progress\.json|previous\.json|.*\.(?:log|pdb|cs|pem|key))$',n,re.I) for n in expected),'Unexpected file')
        dst = dest/name
        shutil.copytree(src,dst)
        (dst/'ThirdPartyNotices.txt').write_text(notices,encoding='utf8')
        check = entries(dst)
        expected['ThirdPartyNotices.txt']=digest(dst/'ThirdPartyNotices.txt')
        ensure(check == expected,'Staging hash mismatch')
        archive = dest/(name+'.zip')
        with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED,compresslevel=4) as z:
            for fn in check:
                z.write(dst/fn,name+'/'+fn)
        with zipfile.ZipFile(archive) as z:
            ensure(len(check)==len(z.namelist()), 'Unexpected ZIP entry count')
            for fn,sha in check.items():
                ensure(hashlib.sha256(z.read(name+'/'+fn)).hexdigest()==sha,fn)
        with (dest/(name+'.manifest.csv')).open('w',encoding='utf-8-sig',newline='') as f:
            w=csv.writer(f)
            w.writerow(['File','Bytes','SHA256'])
            w.writerows((fn,(dst/fn).stat().st_size,sha) for fn,sha in check.items())
        (dest/(name+'.zip.sha256')).write_text(digest(archive)+'  '+archive.name+'\n',encoding='ascii')
        print(name,len(check),digest(archive),flush=True)

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('source',type=Path)
    p.add_argument('unity_project',type=Path)
    p.add_argument('destination',type=Path)
    a=p.parse_args()
    stage(a.source,a.unity_project,a.destination)

from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
from hashlib import sha256
import json,os
os.chdir(Path(__file__).resolve().parents[1])
release=Path('ChineseNewYear')
items={p.as_posix():p for p in release.rglob('*') if p.is_file() and
       (p.suffix in {'.png', '.bytes', '.yaml', '.json'} or p.name=='ChineseNewYear.dll')}
assert len(items)==52 and 'ChineseNewYear/ChineseNewYear.dll' in items, 'Build the project before packaging.'
assert (release/'ChineseNewYear.dll').read_bytes()[:2]==b'MZ'
assert json.loads((release/'settings.json').read_text())['lionSuit']
items['ChineseNewYear/README.zh-CN.md']=Path('README.zh-CN.md')
src={}
for pat in ['README.md','README.zh-CN.md','tools/archive.py','BUILD.md','build.ps1','build.sh','package.json','art/painting_blank.png','art/painting_rim.png','art/grubgrub.png','art/window_paper_v3.png','art/window_paper_v3.prompt.txt','art/papercuts/*.png','art/wardrobe/*.png','art/wardrobe/frames.json','src/*.cs','tests/*.cs','tests/*.cjs','tools/build/pack.cjs','tools/build/paper-atlas.cjs','ChineseNewYear/*.yaml','ChineseNewYear/settings.json']:
    matches=list(Path('.').glob(pat))
    assert matches,pat
    for p in matches:
        src['ChineseNewYear-Source/'+p.as_posix()]=p
assert not any(x.endswith(('.dll','.exe')) for x in src)
for name,files in [('ChineseNewYear.zip',items),('ChineseNewYear-Source.zip',src)]:
    with ZipFile(name,'w',compression=ZIP_DEFLATED,compresslevel=6) as archive:
        for target,path in sorted(files.items()):
            archive.write(path,target)
    with ZipFile(name,'r') as archive:
        assert archive.testzip()==None
        assert sorted(archive.namelist())==sorted(files)
        for target,p in files.items():
            assert archive.read(target)==p.read_bytes()
    print('PASS',name,len(files),'files',Path(name).stat().st_size,'bytes')
for name in ['ChineseNewYear.zip','ChineseNewYear-Source.zip']:
    print(sha256(Path(name).read_bytes()).hexdigest(),name)

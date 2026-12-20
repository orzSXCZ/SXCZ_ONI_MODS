"""Independent reader for the final on-disk KAnim archives. No graphics are altered."""
import math, json, struct
from pathlib import Path
import kanimtool.parser as reader
assets=Path('ChineseNewYear/anim/assets')
preview={}
total=0
channels=0
def hash_name(text):
    s=0
    for ch in text.lower():s=(s*65599+ord(ch))&0xffffffff
    return s-0x100000000 if s>=0x80000000 else s
for folder in sorted(assets.iterdir()):
    if not folder.is_dir():continue
    name=folder.name
    key=name.removeprefix('sxcz_cny_')
    parser=reader.Parser()
    build=parser.parse_build((folder/(name+'_build.bytes')).read_bytes())
    anim=parser.parse_anim((folder/(name+'_anim.bytes')).read_bytes())
    with open(folder/(name+'_0.png'),'rb') as fh: header=fh.read(32)
    assert header[:8]==bytes.fromhex('89504e470d0a1a0a') and header[25]==6
    dims=struct.unpack('>II',header[16:24])
    assert build.name==name and all(i and (i&(i-1))==0 for i in dims)
    symbols={};lookup={}
    for symbol in build.symbols:
        n=build.strings[symbol.hash];assert hash_name(n)==symbol.hash
        assert len(symbol.frames)==1
        f=symbol.frames[0]
        assert f.build_image_idx==0 and f.seq_idx==0 and f.duration==1
        l,t,r,b=f.compute_box(dims)
        assert 0<l<r<dims[0] and 0<t<b<dims[1]
        k=n.removeprefix(name+'_')
        lookup[symbol.hash]=k
        symbols[k]=dict(name=n,bounds=f.bounds,rect=[l,t,r-l,b-t])
    clips=[]
    for a in anim.animations:
        assert a.frame_rate>0 and a.frames
        frames=[]
        for frame in a.frames:
            els=[]
            if key not in ('lion','long') and a.name!='ui':
                cx,cy,w,h=frame.bbox
                half=200 if key=='cloud' else 100
                height=400 if key in ('knot','crackers') else 200
                assert abs(cx)+w/2 <= half+6, (key,a.name,frame.bbox)
                assert cy+h/2 <= 6 and cy-h/2 >= -height-6, (key,a.name,frame.bbox)
            for e in frame.elements:
                assert e.symbol in lookup and e.frame==0 and e.mult_alpha==(1.,1.,1.,1.)
                assert all(math.isfinite(v) for v in (*e.transform,*frame.bbox))
                aa,c,x,b,d,y=e.transform
                assert abs(aa*d-b*c-1)<.0001
                els.append(dict(id=lookup[e.symbol],m=[aa,b,c,d,x,y]))
            assert els and all(z>0 for z in frame.bbox[2:])
            frames.append(els)
        clips.append(dict(n=a.name,fps=a.frame_rate,frames=frames));total+=len(frames)
    names=set(c['n'] for c in clips)
    assert len(clips)==len(names)
    assert 'ui' in symbols and {'on','ui'} <= names
    if key not in ['lion','long']:assert 'place' in names
    if key in ('knot','crackers','lantern'):
        angles=[]
        anchors=[]
        for f in anim.get_animation('on').frames:
            e=f.elements[0]
            aa,c,x,b,d,y=e.transform
            half_h=symbols[lookup[e.symbol]]['bounds'][3]/2
            anchors.append((x-c*half_h,y-d*half_h))
            angles.append(math.degrees(math.atan2(b,aa)))
        assert min(angles)<-1 and max(angles)>1
        assert max(math.dist(p,anchors[0]) for p in anchors)<.001
    if key=='lantern':assert 'off' in names and anim.get_animation('on').frames[0].elements[0].symbol!=anim.get_animation('off').frames[0].elements[0].symbol
    if key=='fu':
        for n in ('place','on','ui'):
            e=anim.get_animation(n).frames[0].elements[0]
            assert e.transform[0]==e.transform[4]==1
            assert symbols[lookup[e.symbol]]['rect']==symbols['ui']['rect']
    if key=='zodiac':
        targets=[lookup[anim.get_animation('animal_'+str(i)).frames[0].elements[0].symbol] for i in range(12)]
        assert targets=='rat ox tiger rabbit dragon snake horse goat monkey rooster dog pig'.split()
    if key=='long':
        assert {'idle','walk','rest','tend','bead_walk','tail_walk','bead_idle','tail_idle'}<=names
        assert {'blink','awake','chew','bead','tail','foot'}<=set(symbols)
        for clip,face in [('idle','blink'),('tend','chew')]:
            seen=[lookup[f.elements[0].symbol] for f in anim.get_animation(clip).frames]
            assert set(seen)=={face,'awake'}
        for seg in ('bead','tail'):
            feet=[f.elements[1] for f in anim.get_animation(seg+'_walk').frames]
            assert all(lookup[e.symbol]=='foot' for e in feet)
            assert max(e.transform[5] for e in feet)-min(e.transform[5] for e in feet)>6.9
    if key=='lion':assert {'helmet','jacket','glove','boot','pack'}<=names
    preview[key]=dict(name=name,syms=symbols,anims=clips)
    channels+=len(clips)
    print(name,dims,'clips',len(clips),'frames',sum(len(x['frames']) for x in clips))
assert set(preview)=={'knot','cloud','fu','crackers','zodiac','lantern','lion','long'}
Path('preview').mkdir(exist_ok=True)
Path('preview/decoded.json').write_text(json.dumps(preview,ensure_ascii=False))
print('PASS: verified',len(preview),'KAnim triples,',channels,'clips,',total,'frames')

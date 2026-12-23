// Klei BILD 10, ANIM 5. Units are 1/200 of one tile. Coordinates grow downwards.
const fs=require('fs');
const root='ChineseNewYear/anim/assets';
function hash(s){let v=0;for(const c of s.toLowerCase())v=(Math.imul(v,65599)+c.charCodeAt(0))|0;return v;}
class Writer{
 constructor(magic){this.items=[Buffer.from(magic)];}
 i(...a){for(let x of a){const b=Buffer.alloc(4);b.writeInt32LE(x);this.items.push(b);}return this;}
 f(...a){for(let x of a){if(!Number.isFinite(x))throw Error('non finite');let b=Buffer.alloc(4);b.writeFloatLE(x);this.items.push(b);}return this;}
 str(s){this.i(Buffer.byteLength(s));this.items.push(Buffer.from(s));return this;}
 save(fn,ns){let names=Array.from(new Set(ns));this.i(names.length);for(const n of names)this.i(hash(n)).str(n);fs.writeFileSync(fn,Buffer.concat(this.items));}
}
const rad=x=>x*Math.PI/180, tau=2*Math.PI;
function tr(id,x=0,y=0,r=0,s=1,sy=s){const c=Math.cos(rad(r)),d=Math.sin(rad(r));return {id,m:[s*c,s*d,-sy*d,sy*c,x,y]};}
function anim(n,count,fn,fps=24){return {n,fps,frames:Array.from({length:count},(_,i)=>fn(tau*i/count,i))};}
function still(n,...els){return anim(n,1,()=>els);}
function bbox(els,syms){
 let xs=[],ys=[];
 for(let e of els){
  let [a,b,c,d,tx,ty]=e.m,[x,y,w,h]=syms[e.id].bounds;
  for(let i of [-.5,.5])for(let j of [-.5,.5]){
    xs.push(a*(x+i*w)+c*(y+j*h)+tx);ys.push(b*(x+i*w)+d*(y+j*h)+ty);
  }
 }
 let x=Math.min(...xs),y=Math.min(...ys),w=Math.max(...xs)-x,h=Math.max(...ys)-y;
 return [x+w/2,y+h/2,w,h];
}
function pack(id,defs,anims,atlas){
 const name='sxcz_cny_'+id;
 const dir=root+'/'+name;fs.mkdirSync(dir,{recursive:true});const path=dir+'/'+name;
 const syms={}, names=[];
 const out={width:atlas.readUInt32BE(16),height:atlas.readUInt32BE(20)};
 const b=new Writer('BILD'),a=new Writer('ANIM');
 const symbols=Object.entries(defs).map(([key,d])=>[key,Array.isArray(d[0])?d:[d]]);
 b.i(10,symbols.length,symbols.reduce((n,[,frames])=>n+frames.length,0)).str(name);
 for(const [key,frames] of symbols){
  const keyName=key;
  names.push(keyName);
  b.i(hash(keyName),hash(keyName),0,0,frames.length);
  for(const [tile,w,h,cx=0,cy=0,seq=0,duration=1,rect] of frames){
  const [l,t,pw,ph]=rect,bounds=[cx,cy,w,h];
  if(l<0||t<0||l+pw>out.width||t+ph>out.height)throw Error('Frame outside '+id);
  if(!syms[key])syms[key]={name:keyName,bounds,rect};
  b.i(seq,duration,0).f(...bounds,l/out.width,t/out.height,(l+pw)/out.width,(t+ph)/out.height);
  }
 }
 b.save(path+'_build.bytes',names);
 let nFrames=0,nEls=0,max=1;
 for(let {frames} of anims)for(let frame of frames){nFrames++;nEls+=frame.length;max=Math.max(max,frame.length);}
 a.i(5,0,nFrames,anims.length);
 for(let {n,frames,fps} of anims){
  names.push(n);a.str(n).i(hash(n)).f(fps).i(frames.length);
  for(const frame of frames){
   a.f(...bbox(frame,syms)).i(frame.length);
   for(const e of frame){
    let h=hash(syms[e.id].name);a.i(h,0,h,0).f(1,1,1,1,...e.m,0);
   }
  }
 }
 a.i(max).save(path+'_anim.bytes',names);
 fs.writeFileSync(path+'_0.png',atlas);
}
// Wardrobe builds expose ONI's native symbol hashes, not the mod asset prefix.
// Rows: source index, duration, pivot, logical size and top-left atlas rectangle.
for(const [id,symbols] of Object.entries(require('../../art/wardrobe/frames.json'))){
 const atlas=fs.readFileSync('art/wardrobe/'+id+'.png');
 const defs={};
 for(const [key,rows] of Object.entries(symbols)){
  defs[key]=rows.map(([seq,len,x,y,w,h,...rect])=>[key+'_'+seq,w,h,x,y,seq,len,rect]);
 }
 pack(id,defs,[still('ui',tr('ui')),still('on',tr('ui'))],atlas);
}

const makeAtlas=require('./paper-atlas.cjs');
function paper(id,path,units){
 const source=fs.readFileSync(path), size=source.readUInt32BE(16);
 const blank=id==='window_paper';
 const defs={ui:['ui',units,units,0,0,0,1,[0,0,size,size]]};
 if(!blank) defs.cut=['cut',212,212,0,0,0,1,[size,0,size,size]];
 const states=['ui','place','on','off'].map(n=>
   still(n,tr(n==='ui'||blank?'ui':'cut',0,n==='ui'?0:-100)));
 pack(id,defs,states,blank?source:makeAtlas(source));
}
paper('window_paper', 'art/window_paper_v3.png', 216);
paper('grubgrub', 'art/grubgrub.png', 219);
for (const file of fs.readdirSync('art/papercuts').filter(f => f.endsWith('.png')))
 paper(file.slice(0,-4), 'art/papercuts/' + file, 219);

for(const style of ['blank','red','gold']){
 const states=['ui','place','off','on'].map(n=>still(n,tr('ui',0,n==='ui'?0:-200)));
 pack('frame_'+style,{ui:['ui',381.6,381.6,0,0,0,1,[0,0,512,512]]},states,makeAtlas.framed(style));
}

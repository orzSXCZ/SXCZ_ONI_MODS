// Klei BILD 10, ANIM 5. Units are 1/200 of one tile. Coordinates grow downwards.
// This file produces the game's binary animation bundles and the preview rig.
const fs=require('fs'), {PNG}=require('pngjs'), {parts,files}=require('./sheet.cjs');
const input=parts();
const root='ChineseNewYear/anim/assets', rigs={};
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
function pack(id,defs,anims){
 const name='sxcz_cny_'+id;
 let dir=root+'/'+name;fs.mkdirSync(dir,{recursive:true});const path=dir+'/'+name;
 const syms={}, names=[],rects={};
 // Symbol bindings can share UVs, particularly the mandatory ui symbol.
 const side=Object.keys(defs).length>5?2048:Object.keys(defs).length>2?1024:512;
 let out=new PNG({width:side,height:side});out.data.fill(0);
 let x=4,y=4,row=0;
 const b=new Writer('BILD'),a=new Writer('ANIM');
 b.i(10,Object.keys(defs).length,Object.keys(defs).length).str(name);
 for(const [key,[tile,w,h,cx=0,cy=0]] of Object.entries(defs)){
  const im=input[tile];if(!im)throw Error(tile);
  if(!rects[tile]){
   if(x+im.width+4>side){x=4;y+=row+8;row=0;}
   if(y+im.height+4>side)throw Error('atlas overflow at '+id+' '+tile);
   PNG.bitblt(im,out,0,0,im.width,im.height,x,y);
   rects[tile]=[x,y,im.width,im.height];x+=im.width+8;row=Math.max(row,im.height);
  }
  const [l,t,pw,ph]=rects[tile],bounds=[cx,cy,w,h],keyName=key==='ui'?'ui':name+'_'+key;
  syms[key]={name:keyName,bounds,rect:rects[tile]};names.push(keyName);
  b.i(hash(keyName),hash(keyName),0,0,1,0,1,0).f(...bounds,l/side,t/side,(l+pw)/side,(t+ph)/side);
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
 fs.writeFileSync(path+'_0.png',PNG.sync.write(out));rigs[id]={name,syms,anims};
 console.log(name,anims.length,nFrames,side);
}
function decoration(id,tile,w,h,cy,angle=0,turn=0){
 const mid=cy,pivot=mid+h/2;
 let base=tr('item',0,-mid,turn);
 const clips=[still('ui',tr('ui',0,0,turn)),still('place',base),still('preview',base),still('off',base)];
 if(angle)clips.push(anim('on',96,t=>{
  let r=angle*(Math.sin(t)+.11*Math.sin(2*t));
  return [tr('item',-Math.sin(rad(r))*h/2,-pivot+Math.cos(rad(r))*h/2,r)];
 }));else clips.push(still('on',base));
 clips.push({...clips[4],n:'idle'});
 pack(id,{item:[tile,w,h],ui:[tile,w,h]},clips);
}
// Some ONI menus read the ui symbol directly, without an animation transform.
// Pack this tile into the atlas upside down once, preserving the upright source.
const fuPixels=input.fu.data;
new Uint32Array(fuPixels.buffer,fuPixels.byteOffset,fuPixels.length/4).reverse();
decoration('fu','fu',182,182,100);
decoration('knot','knot',176,254,271,2.0);
decoration('crackers','string',181,355,219,1.15);
decoration('cloud','cloud',320,182,100);
let zodiac={ui:['rat',180,180]},za=[still('ui',tr('ui')),still('place',tr('rat',0,-100)),still('on',tr('rat',0,-100)),still('idle',tr('rat',0,-100))];
files.paper.forEach((n,i)=>{zodiac[n]=[n,180,180];za.push(still('animal_'+i,tr(n,0,-100)));});
pack('zodiac',zodiac,za);
let lamps=[still('ui',tr('ui')),still('place',tr('lit',0,-100)),still('idle',tr('dark',0,-100)),still('off',tr('dark',0,-100))];
lamps.push(anim('on',96,(t)=>{let r=2.5*Math.sin(t);return [tr('lit',-98*Math.sin(rad(r)),-198+98*Math.cos(rad(r)),r)];}));
for(const n of ['on_pre','on_pst','off_pre','off_pst','working_pre','working_pst'])lamps.push(still(n,tr(n==='on_pre'?'lit':'dark',0,-100)));
pack('lantern',{ui:['lit',146,196],lit:['lit',146,196],dark:['dark',146,196]},lamps);
// All character pieces have separate clocks. The game supplies the path, actor position and facing.
const dragon={ui:['alert',155,190],awake:['alert',155,190],blink:['blink',155,190],chew:['chew',155,190],
 bead:['bead',104,121],tail:['tail',133,126,-14,0],foot:['foot',28,25]};
const face=(name,t,i)=>[tr(name,0,-100-2*Math.cos(t),1.25*Math.sin(t))];
const tracks=[still('ui',tr('ui')),still('on',tr('awake',0,-100)),anim('idle',96,(t,i)=>face(i>=78&&i<82?'blink':'awake',t,i)),
 anim('walk',24,(t)=>[tr('awake',0,-100-4*Math.sin(2*t),2*Math.sin(2*t))]),
 anim('tend',32,(t,i)=>[tr(i%16>8?'chew':'awake',5*Math.sin(t),-97+4*Math.cos(2*t),4+4*Math.cos(2*t))]),
 anim('rest',72,t=>[tr('blink',0,-94+2*Math.cos(t),5)])];
for(let k of ['bead','tail'])for(let moving of [false,true]){
 tracks.push(anim(k+(moving?'_walk':'_idle'),moving?24:72,t=>{
  let lift=moving?Math.max(0,Math.sin(t))*7:0;
  return [tr(k,0,-70+(moving?4:1.4)*Math.sin(t),(k==='tail'?5:1.5)*Math.sin(t)),
   tr('foot',moving?11*Math.cos(t):0,-12-lift,moving?8*Math.cos(t):0)];
 }));
}
pack('long',dragon,tracks);
// (0,0) in the helmet is the centre of the open viewport. The face can still emote.
const lion={ui:['suit',146,212],helm:['helm',225,224,-16,-48],chest:['chest',115,102],
 tank:['tank',80,90],boot:['boot',55,50],glove:['glove',47,45]};
pack('lion',lion,[still('ui',tr('ui')),still('on',tr('ui')),still('helmet',tr('helm')),
 still('jacket',tr('chest')),still('pack',tr('tank')),still('glove',tr('glove')),still('boot',tr('boot'))]);
fs.mkdirSync('preview',{recursive:true});
fs.writeFileSync('preview/rigs.json',JSON.stringify(rigs));

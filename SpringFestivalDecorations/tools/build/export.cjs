// Export each distinct packed image once, from the same files that the mod loads.
const fs=require('fs'),{PNG}=require('pngjs');
const rigs=JSON.parse(fs.readFileSync('preview/decoded.json'));
let count=0;
for(const [key,rig] of Object.entries(rigs)){
 const atlas=PNG.sync.read(fs.readFileSync('ChineseNewYear/anim/assets/'+rig.name+'/'+rig.name+'_0.png'));
 const out='export/'+key,seen=new Set();fs.mkdirSync(out,{recursive:true});
 for(const name of Object.keys(rig.syms).sort((a,b)=>Number(a==='ui')-Number(b==='ui'))){
  const {rect}=rig.syms[name],id=rect.join(',');
  if(seen.has(id))continue;
  seen.add(id);
  const [x,y,w,h]=rect,im=new PNG({width:w,height:h});
  PNG.bitblt(atlas,im,x,y,w,h,0,0);
  const filename=name==='item'?key:(key==='lion'&&name==='ui'?'suit':name);
  fs.writeFileSync(out+'/'+filename+'.png',PNG.sync.write(im));count++;
 }
}
if(count!==30)throw Error('Expected 30 distinct images, found '+count);
console.log('PASS: '+count+' distinct images exported');

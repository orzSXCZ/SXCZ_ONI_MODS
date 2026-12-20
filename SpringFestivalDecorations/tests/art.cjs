// Verify the final texture pages using UVs from the independently decoded .bytes files.
const {PNG}=require('pngjs'),fs=require('fs'),assert=require('assert/strict');
const {parts}=require('../tools/build/sheet.cjs');
const source=parts(),rigs=JSON.parse(fs.readFileSync('preview/decoded.json'));
const images={};
function page(name) {
  const key=rigs[name].name;
  if(!images[key])images[key]=PNG.sync.read(fs.readFileSync('ChineseNewYear/anim/assets/'+key+'/'+key+'_0.png'));
  return images[key];
}
function read(name,id){
  const [x,y,w,h]=rigs[name].syms[id].rect,im=new PNG({width:w,height:h});
  PNG.bitblt(page(name),im,x,y,w,h,0,0);
  return im;
}
const fu=read('fu','ui'),orig=source.fu;
assert.equal(fu.width,orig.width);assert.equal(fu.height,orig.height);
for(let i=0;i<fu.data.length;i+=4)
  assert.equal(fu.data.readUInt32LE(i),orig.data.readUInt32LE(orig.data.length-i-4));
const helmet=read('lion','helm');
const [x,y,w,h]=rigs.lion.syms.helm.bounds;
let transparent=0,checked=0;
for(let i=-25;i<=25;i++)for(let j=-22;j<=22;j++){
 const u=Math.round((.5+(i-x)/w)*helmet.width),v=Math.round((.5+(j-y)/h)*helmet.height);
 if(helmet.data[4*(v*helmet.width+u)+3]<30)transparent++;
 checked++;
}
assert(transparent/checked>.99,'visor obstruction');
for(const name of ['rat','ox','tiger','rabbit','dragon','snake','horse','goat','monkey','rooster','dog','pig']){
 assert(read('zodiac',name).data.equals(source[name].data),'zodiac mapping '+name);
}
assert(read('lantern','lit').data.equals(source.lit.data));
assert(read('lantern','dark').data.equals(source.dark.data));
assert(!source.lit.data.equals(source.dark.data));
console.log('PASS: inverted Fu atlas, clear visor, two lantern states and 12 source matches');

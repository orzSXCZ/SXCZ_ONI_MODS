'use strict';
// KAnim palette atlas. Only the coverage channel of each cut is used.
const {inflateSync, deflateSync, crc32} = require('node:zlib');
function decode(png, size, channels=1) {
  const w=png.readUInt32BE(16), h=png.readUInt32BE(20);
  if (w!==size || h!==size || png[24]!==8 || png[25]!==6 || png[28]!==0)
    throw Error('Expected square non-interlaced RGBA art');
  const blocks=[];
  for(let p=8;p<png.length;) {
    const len=png.readUInt32BE(p);
    if(png.toString('ascii',p+4,p+8)==='IDAT') blocks.push(png.subarray(p+8,p+8+len));
    p+=12+len;
  }
  const rows=inflateSync(Buffer.concat(blocks)), pixels=Buffer.alloc(w*h*channels);
  if(rows.length!==h*(1+4*w)) throw Error('Invalid coverage data');
  for(let y=0;y<h;y++){
    const row=y*(1+4*w), filter=rows[row];
    const stride=w*channels;
    for(let x=0;x<stride;x++){
      const i=y*stride+x;
      const a=x>=channels?pixels[i-channels]:0, b=y?pixels[i-stride]:0;
      const c=x>=channels&&y?pixels[i-stride-channels]:0;
      let predict;
      switch(filter){
        case 0: predict=0; break;
        case 1: predict=a; break;
        case 2: predict=b; break;
        case 3: predict=(a+b)>>1; break;
        case 4: {
          const p=a+b-c, da=Math.abs(p-a), db=Math.abs(p-b), dc=Math.abs(p-c);
          predict=da<=db&&da<=dc?a:db<=dc?b:c;
          break;
        }
        default: throw Error('Invalid PNG row filter');
      }
      pixels[i]=rows[row+(channels===1?4*x+4:x+1)]+predict;
    }
  }
  return pixels;
}
function chunk(name,data){
  const block=Buffer.alloc(data.length+12);
  block.writeUInt32BE(data.length);
  block.write(name,4);
  data.copy(block,8);
  block.writeUInt32BE(crc32(block.subarray(4,-4)),block.length-4);
  return block;
}
// Distinguish the outside of the silhouette from enclosed negative space.
// Use a slightly wider dark stroke outside and leave the background transparent.
function sticker(mask,w) {
  const outside=new Uint8Array(mask.length), queue=new Int32Array(mask.length);
  let head=0,tail=0;
  function visit(i){
    if(!outside[i] && mask[i]<128){outside[i]=1;queue[tail++]=i;}
  }
  visit(0);
  while(head<tail){
    const i=queue[head++],x=i%w;
    if(x)visit(i-1);
    if(x<w-1)visit(i+1);
    if(i>=w)visit(i-w);
    if(i<mask.length-w)visit(i+w);
  }
  const distance=new Float32Array(mask.length).fill(10);
  const kernel=[];
  for(let y=-4;y<=4;y++)for(let x=-4;x<=4;x++){
    const d=Math.hypot(x,y);
    if(d<=4)kernel.push([x,y,d]);
  }
  for(let i=0;i<mask.length;i++){
    if(!mask[i])continue;
    const x=i%w, y=Math.floor(i/w);
    if(mask[i]===255 && mask[i-1] && mask[i+1] && mask[i-w] && mask[i+w])continue;
    for(const [dx,dy,d] of kernel){
      if(x+dx<0||x+dx>=w||y+dy<0||y+dy>=w)continue;
      const j=i+dy*w+dx;
      distance[j]=Math.min(distance[j],d+0.5-mask[i]/255);
    }
  }
  const red=[255,92,63], ink=[63,21,29];
  const clamp=v=>Math.max(0,Math.min(1,v));
  return function pixel(i) {
    if(mask[i]===255)return 0xff5c3fff;
    const d=distance[i], fill=mask[i]/255;
    const dark=outside[i]?clamp(3.5-d):0.92*clamp(2.35-d);
    const line=(1-fill)*dark;
    const a=fill+line;
    if(!a)return 0;
    const c=k=>Math.round((red[k]*fill+ink[k]*line)/a);
    return c(0)*16777216+c(1)*65536+c(2)*256+Math.round(255*a);
  };
}
module.exports=function makeAtlas(png,outlined=true){
  const mask=decode(png,384), size=384, stride=1+size*8;
  const rows=Buffer.alloc(stride*size);
  const pixel=outlined?sticker(mask,size):i=>0xff594000+mask[i];
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
    const pos=y*stride+1+4*x, a=mask[y*size+x];
    rows.writeUInt32BE(0xffdf8900+a,pos);          // ui: pale gold
    rows.writeUInt32BE(pixel(y*size+x),pos+size*4); // cut: red paper with a transparent field
  }
  const header=Buffer.from(png.subarray(16,29));
  header.writeUInt32BE(size*2,0);
  return Buffer.concat([png.subarray(0,8),chunk('IHDR',header),
    chunk('IDAT',deflateSync(rows)),chunk('IEND',Buffer.alloc(0))]);
};

// Native painting_off layers rendered in the same 424-unit window as the album.
module.exports.framed=function framed(style){
  const fs=require('node:fs');
  const source=fs.readFileSync('art/painting_blank.png');
  if(style==='blank')return source;
  const size=512, stride=1+size*4;
  const base=decode(source,size,4);
  const rim=decode(fs.readFileSync('art/painting_rim.png'),size,4);
  const mask=decode(fs.readFileSync('art/papercuts/hatch.png'),384);
  const ground=style==='gold'?[155,16,23]:[234,234,234];
  const ink=style==='gold'?[255,214,102]:[224,0,0];
  // Sample the same silhouette for the cut edge and the contact shadow.
  // Offsets use mask pixels. Light falls from the upper left.
  const sample=(x,y)=>x>=0&&x<384&&y>=0&&y<384?mask[y*384+x]/255:0;
  const edgeColor=[139,12,14];
  function shadowAt(x,y,r){
    let sum=0;
    for(let j=-r;j<=r;j++)for(let i=-r;i<=r;i++)
      sum+=(r+1-Math.abs(i))*(r+1-Math.abs(j))*sample(x+i,y+j);
    return sum/(r+1)**4;
  }
  const rows=Buffer.alloc(stride*size);
  for(let y=0;y<size;y++){
    base.copy(rows,y*stride+1,y*size*4,(y+1)*size*4);
    // Tuck the paper edges under the rails, preserving the native outer pixels.
    if(y<59||y>=451)continue;
    for(let x=84;x<436;x++){
      const pos=y*stride+1+x*4, i=(y*size+x)*4;
      const u=Math.round((x-260)*384/316)+192,v=Math.round((y-255)*384/316)+192;
      const coverage=sample(u,v);
      const raised=style==='red' && coverage<1;
      const edge=raised ? .65*sample(u-1,v-2)+.35*sample(u-1,v-1) : 0;
      // Most of the sheet lies flat. Let two areas of the rim curl up a little.
      const lift=Math.exp(-((u-307)**2+(v-315)**2)/5200)+
        .72*Math.exp(-((u-47)**2+(v-90)**2)/4200);
      const shadow=raised ? .32*(1-lift)*shadowAt(u-2,v-3,2)
        +.24*lift*shadowAt(u-5,v-8,5) : 0;
      // A soft crease along the unfolded diameter and fine matte paper grain.
      const fold=(u-192)/10;
      const grain=((Math.imul(x*73856093^y*19349663,1597334677)>>>24)/255-.5)*8;
      const tone=style==='red' ? grain+lift*9+18*fold*Math.exp(-fold*fold) : 0;
      // The native rim includes a translucent black diagonal across the paper.
      // Keep the white variant flat while retaining the opaque rails and their edges.
      const a=style==='red' && rim[i+3]<=76 ? 0 : rim[i+3]/255;
      for(let k=0;k<3;k++){
        const under=ground[k]*(1-shadow)*(1-edge)+edgeColor[k]*edge;
        const face=ink[k]+(k===0?tone:Math.max(0,tone)*.7);
        const paper=under*(1-coverage)+face*coverage;
        rows[pos+k]=Math.round((1-a)*paper+a*rim[i+k]);
      }
      rows[pos+3]=255;
    }
  }
  return Buffer.concat([source.subarray(0,8),chunk('IHDR',source.subarray(16,29)),
    chunk('IDAT',deflateSync(rows)),chunk('IEND',Buffer.alloc(0))]);
};

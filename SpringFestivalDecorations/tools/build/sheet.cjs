const {PNG}=require("pngjs"),fs=require("fs");
const files={decor:["fu","knot","cloud","dark","string","lit"],paper:"rat ox tiger rabbit dragon snake horse goat monkey rooster dog pig".split(" "),lion:["helm","chest","boot","glove","tank","suit"],dragon:["alert","blink","chew","bead","tail","foot"]};
function parts(){
 const parts={};
 for(let [id,labels] of Object.entries(files)){
  const p=PNG.sync.read(fs.readFileSync("art/"+id+".png")),cols=id==="paper"?4:3,rows=labels.length/cols;
  labels.forEach((name,i)=>{
   const X=Math.floor((i%cols)*p.width/cols),Y=Math.floor(Math.floor(i/cols)*p.height/rows);
   const W=p.width/cols,H=p.height/rows;
   let x0=W,y0=H,x1=-1,y1=-1;
   for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    let a=p.data[4*((Y+y)*p.width+X+x)+3];
    if(a<100)continue;
    x0=Math.min(x,x0);x1=Math.max(x,x1);y0=Math.min(y,y0);y1=Math.max(y,y1);
   }
   if(x1<=x0||y1<=y0)throw Error(name);
   let w=x1-x0+1,h=y1-y0+1;
   const tile=new PNG({width:w,height:h}); PNG.bitblt(p,tile,X+x0,Y+y0,w,h,0,0);
   // Exclude near-zero alpha noise from bilinear sampling at the sheet margins.
   for(let j=3;j<tile.data.length;j+=4)if(tile.data[j]<12)tile.data[j]=0;
   parts[name]=tile;
   if(require.main===module)console.log(name,JSON.stringify([X+x0,Y+y0,w,h]),"margins",x0,y0,W-1-x1,H-1-y1);
  });
 }
 return parts;
}
if(require.main===module)parts();
module.exports={parts,files};

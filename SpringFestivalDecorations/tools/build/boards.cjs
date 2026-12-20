const fs = require('fs'),path=require('path'),{createCanvas,loadImage,GlobalFonts}=require('@napi-rs/canvas');
// Optional art comparison boards. Inputs in local-reference/ are external study materials.
const root=path.resolve(__dirname,'../..');
const refs=path.join(root,'local-reference');
const refImage=f=>loadImage(path.join(refs,f));
GlobalFonts.registerFromPath(path.join(refs,'SCRegular.otf'),'HanSC');GlobalFonts.registerFromPath(path.join(refs,'SCBold.otf'),'HanBold');
const W=1920,margin=60,bg='#f6f5f0',ink='#1c292f',muted='#495860',red='#a63c2d',rule='#c5c9c5',paper='#e7e9e5';
let surface,g,H;
function txt(s,x,y,sz,bold=false,color=ink,align='left'){
 g.font=(bold?'bold ':'')+sz+'px '+(bold?'HanBold':'HanSC');g.textAlign=align;g.textBaseline='middle';g.fillStyle=color;g.fillText(s,x,y);
}
function fill(x,y,w,h,c){g.fillStyle=c;g.fillRect(x,y,w,h);}
function line(x,y,w,c=rule){fill(x,y,w,2,c);}
function start(h,n,title,sub){
 H=h;surface=createCanvas(W,h);g=surface.getContext('2d');g.imageSmoothingEnabled=true;g.imageSmoothingQuality='high';fill(0,0,W,h,bg);
 txt('0'+n,margin,66,43,true,red);fill(131,47,3,41,rule);
 txt(title,164,64,45,true);txt(sub,W-margin,69,25,false,muted,'right');
 line(margin,123,W-2*margin,ink)
}
function save(name){fs.writeFileSync(path.join(root,'docs',name+'.png'),surface.toBuffer('image/png'))}
function within(pic,x,y,w,h){let k=Math.min(w/pic.width,h/pic.height),nw=Math.round(k*pic.width),nh=Math.round(k*pic.height);g.drawImage(pic,Math.round(x+(w-nw)/2),Math.round(y+(h-nh)/2),nw,nh);}
function caption(s,x,y,size=22,col=muted){txt(s,x,y,size,false,col)}
(async()=>{
 const sheets=[18,28,29], names=[['霸王鹦','Rhex'],['树鼠','Pip'],['哈奇','Hatch']];
 const gear=await Promise.all(sheets.map(i=>Promise.all(Array.from({length:5},(_,j)=>refImage('oni'+i+'-'+j+'.png')))));
 const [puft,scene,bb,ww,gg,newdupes,parts]=await Promise.all(['wearer.png','puftscene.png','l1_3.jpg','l4_2.jpg','stampgold.png'].map(refImage).concat(['Lion-Atmo-Suits.png','Lion-Atmo-Parts.png'].map(n=>loadImage(path.join(root,'concepts/lion',n)))));
 start(1100,1,'《缺氧》气压服原图','左侧为供应柜原图标，右侧为 Klei 的穿戴参考');
 const left=235,col=230;
 for(let j=0;j<5;j++)txt(['头盔','连体服','手套','腰带','靴子'][j],left+col*(j+.5),173,27,true,ink,'center');
 let rows=[193,466,739];
 for(let i=0;i<3;i++){
  let y=rows[i]+17;
  if(i%2==0)fill(margin,y,1334,266,paper);
  txt(names[i][0],85,y+111,33,true);txt(names[i][1],87,y+160,22,false,muted);
  for(let j=0;j<5;j++){
   let img=gear[i][j],k=1.05;
   g.drawImage(img,Math.round(left+col*(j+.5)-img.width*k*.5),Math.round(y+133-img.height*k*.5),Math.round(img.width*k),Math.round(img.height*k));
  }
 }
 fill(1422,150,2,864,rule);
 txt('飞鱼气压服  ·  Puft',1460,173,27,true);
 within(puft,1460,210,400,439);
 caption('Klei Fest 2023 宣传画局部',1460,680,21);
 within(scene,1460,727,400,196);
 caption('游戏截图局部',1460,953,21);
 line(60,1036,1800);caption('图标由《缺氧》Wiki 收录    /    右侧图片来自 Klei Entertainment',60,1064,20);
 txt('各部件按图标展示，实际穿戴比例见右图。',1858,1064,21,false,muted,'right')
 save('01-ONI-Atmo-Suits');
 start(844,2,'舞狮的三种参考','从左到右为醒狮实拍、狮头扎作和邮票插画');
 const cols=[{x:60,w:676,p:bb,n:'红黑醒狮',label:'佛山南海  ·  光明之行摄',note:'黑色厚眼圈、青绿卷鼻和红黑相间的狮被。'},
 {x:766,w:676,p:ww,n:'白毛彩狮',label:'香港狮头扎作展  ·  《文汇报》',note:'白眉向两侧挑起，橙蓝绒球下方是分瓣的下颌。'},
 {x:1472,w:388,p:gg,n:'黄狮',label:'香港邮政  ·  2021 年《舞狮》',note:'挑眉、短角和层叠的波浪边。'}];
 for(const [i,c] of cols.entries()){
  let x=c.x,w=c.w;
  if(i<2)within(c.p,x,158,w,452);
  else{fill(x,158,w,452,'#ffffff');within(c.p,x,158,w,452)}
  txt(c.n,x,654,32,true);caption(c.label,x,702,23);caption(c.note,x,747,23,ink);
 }
 line(60,782,1800);caption('照片与邮票均为原作。右图取自 Eric Chan Design 展示的《非物质文化遗产 · 龙狮文化》邮票中的 2 元票。',60,811,20)
 save('02-Lion-Dance-References');
 start(1675,3,'舞狮气压服上身稿','静态概念图    /    下方按头盔、连体服、手套、腰带、靴子的顺序排列');
 const ns=['红黑醒狮','白毛彩狮','黄狮'],desc=['青绿卷鼻压在面罩上沿，黑鬃收成护颈。','白眉顺着盔壳打开，分瓣下颌收进下巴护圈。','短角贴着盔顶，狮被的波浪边绕过腰腹和盔壳。'];
 within(newdupes,60,154,1800,900);
 for(let i=0;i<3;i++){
  const X=60+600*i+300;
  txt(ns[i],X,1092,32,true,ink,'center');
  txt(desc[i],X,1137,22,false,muted,'center');
  const t=[0,327,641],b=[327,641,978];
  g.drawImage(parts,0,t[i],1608,b[i]-t[i],X-288,1190,576,Math.round((b[i]-t[i])*576/1608))
 }
 const smally=1370,disp=162;
 line(60,1338,1800);
 txt('等高对照',62,1412,32,true);
 caption('按盔顶至鞋底统一为 162 像素。',62,1468,24);
 caption('左一取自 Klei 宣传画，其余为本次上身稿。',62,1512,24);
 // Lock each comparison to the same measured height, without changing aspect ratio.
 const coords=[[puft,0,24,530,536,'飞鱼原画'],[newdupes,16,61,584,772,'红黑醒狮'],[newdupes,611,93,580,743,'白毛彩狮'],[newdupes,1197,49,576,786,'黄狮']];
 for(const [i,[src,x,y,w,h,tag]] of coords.entries()){
  let mid=826+i*285;
  let d=disp/h;
  let a=w*d;
  fill(mid-130,smally-12,260,disp+24,i?'#e3e7e5':'#e7e9e5');
  g.drawImage(src,x,y-5,w,h+10,mid-a/2,smally-5*d,a,disp+10*d);
  txt(tag,mid,smally+202,23,true,ink,'center');
 }
 line(60,1612,1800);caption('以上为概念图。实际穿戴时的面罩位置、手脚关节和头盔旋转范围仍需在游戏中核对。',60,1643,21);
 save('03-Lion-Atmo-Suits')
})().catch(err=>{console.error(err);process.exit(1)})

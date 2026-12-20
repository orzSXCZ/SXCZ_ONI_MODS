// Offline review reel. Uses only the decoded KAnim frames in preview/decoded.json.
// The traversed path is our preview path, independent of the game simulation.
const fs=require("fs"),{createCanvas,loadImage}=require("@napi-rs/canvas");
const W=1600,H=900,c=createCanvas(W,H),g=c.getContext("2d"),fps=24;
const rigs=JSON.parse(fs.readFileSync("preview/decoded.json"));
const TAU=Math.PI*2,ivory="#fff3d7",gold="#ffd17b",ink="#17232b",jade="#1f3940";
const clamp=x=>Math.min(1,Math.max(0,x)),ease=x=>.5-.5*Math.cos(clamp(x)*Math.PI);
function box(x,y,w,h,r,fill,stroke=null,l=1){
 g.beginPath();g.roundRect(x,y,w,h,r);g.fillStyle=fill;g.fill();
 if(stroke){g.strokeStyle=stroke;g.lineWidth=l;g.stroke();}
}
function circle(x,y,r,color){g.beginPath();g.arc(x,y,r,0,TAU);g.fillStyle=color;g.fill();}
function line(x,y,x2,y2,color,width){g.beginPath();g.moveTo(x,y);g.lineTo(x2,y2);g.strokeStyle=color;g.lineWidth=width;g.stroke();}
function label(s,x,y,size,col,font='Noto Sans CJK SC',weight=500,align='left'){
 g.fillStyle=col;g.font=weight+' '+size+'px "'+font+'"';g.textAlign=align;g.textBaseline='middle';g.fillText(s,x,y);
}
function glow(x,y,r,color){let grad=g.createRadialGradient(x,y,0,x,y,r);grad.addColorStop(0,color);grad.addColorStop(1,'#ffb14f00');circle(x,y,r,grad);}
function sprite(key,clip,x,y,k=1,t=0,angle=0,mirror=false){
 const rig=rigs[key],a=rig.anims.find(a=>a.n==clip);if(!a)throw Error(key+'/'+clip);
 let f=a.frames[Math.floor(t*a.fps)%a.frames.length];
 g.save();g.translate(x,y);g.rotate(angle);g.scale(mirror?-k:k,k);
 for(let j=f.length-1;j>=0;j--){
  const el=f[j],s=rig.syms[el.id],[cx,cy,w,h]=s.bounds;
  g.save();g.transform(...el.m);
  g.drawImage(rig.pic,...s.rect,cx-w/2,cy-h/2,w,h);g.restore();
 }
 g.restore();
}
function bg(turn,title,subtitle){
 const gradient=g.createLinearGradient(0,0,0,900);gradient.addColorStop(0,'#26383d');gradient.addColorStop(1,'#101f28');
 g.fillStyle=gradient;g.fillRect(0,0,W,H);
 for(let i=0;i<46;i++){let x=(i*1199)%1600,y=(i*1031)%900;circle(x,y,1+i%3,'#ebcf9621');}
 label(title,68,74,58,ivory,'Noto Serif CJK SC',700);
 label(subtitle,70,137,23,'#a9c5bf','Noto Sans CJK SC',400);
 label("离线动画预览",1534,70,24,gold,'Noto Sans CJK SC',600,'right');
 for(let i=0;i<3;i++)box(1388+i*52,112,42,5,2,i===turn?gold:'#53686d');
 line(66,173,1534,173,'#e7cf963a',2);
}
function shadow(x,y,w,h){g.beginPath();g.ellipse(x,y,w,h,0,0,TAU);g.fillStyle='#0b131984';g.fill();}
function dragon(x,y,k,t,action='walk'){
 // Five following links. Feet and toe lifts are keyed in KAnim, and the
 // centre of each piece follows its own phase of a travelling compression wave.
 let walk=action==='walk';
 g.save();g.translate(x,y);g.scale(k,k);
 shadow(-125,1,200,9);
 let px=0,sp=[0],sy=[0];
 for(let i=1;i<=5;i++){
  px-=walk?49+8*Math.sin(TAU*t-(i-1)*.97):41+2*Math.cos(t*3-(i*.37));
  sp.push(px);sy.push(-4*(walk?Math.sin(TAU*t-i*.8):Math.cos(t*2-i*.32)));
 }
 for(let i=5;i>0;i--){
  const clip=(i===5?'tail':'bead')+(walk?'_walk':'_idle');
  sprite('long',clip,sp[i],sy[i],1.06,t+4-i*.16);
 }
 sprite('long',action,0,0,1.05,t);
 g.restore();
}
function hero(t){
 bg(0,'新春装扮包','Chinese New Year Docoration Pack');
 const lit=t<3.35 || t>4.55;
 box(66,222,1468,568,30,'#14272c','#0d1e26',6);
 for(let i=0;i<10;i++){
  let x=78+145*i;
  box(x,240,138,534,11,i%2?'#325259':'#315057','#233c42',2);
  for(let y of [252,758])circle(x+12,y,4,'#193237');
 }
 box(60,206,1480,29,9,'#714639','#241f21',5);line(74,212,1528,212,'#c38355',4);
 for(let i=0;i<10;i++) {
  let x=60+148*i;
  box(x,763,148,46,9,'#795342','#201e21',4);line(x+8,770,x+140,770,'#c18c60',4);
  box(x+9,783,130,12,5,'#4e3734');circle(x+18,789,4,'#ba8663');circle(x+130,789,4,'#ba8663');
 }
 for(const x of [204,1396]){
  if(lit)glow(x,310,260,'#ffb03676');
  sprite('lantern',lit?'on':'off',x,229+166,.83,t+(x>800?.15:0));
 }
 sprite('knot','on',424,230+284,.71,t+.5);
 sprite('crackers','on',1176,230+284,.71,t+.8);
 sprite('cloud','on',600,353,.535);sprite('cloud','on',1000,353,.535,0,0,true);
 sprite('fu','on',800,495,1.17);
 for(let j=0;j<3;j++){
  if(j===1)continue;let x=596+j*204;
  box(x-73,362,146,146,8,'#c4d4bc','#1c3135',5);
  sprite('zodiac','animal_'+((Math.floor(t/2)+j+6)%12),x,504,.69);
 }
 shadow(262,759,123,10);
 sprite('lion','ui',262,587,1.58);
 let walking=t<5, dx=walking?t*118+7*Math.sin(TAU*t):590;
 dragon(764+dx,754,1.14,t,walking?'walk':(t<6.55?'tend':'idle'));
 label("舞狮气压服",260,850,26,ivory,'Noto Sans CJK SC',600,'center');
 label("灯笼  /  中国结  /  祥云  /  倒福  /  窗花  /  挂鞭炮",800,850,23,'#c7d9cf','Noto Sans CJK SC',400,'center');
 label("中国龙",1370,850,26,ivory,'Noto Sans CJK SC',600,'center');
}
function paper(t){
 bg(1,'十二生肖窗花','选中窗花后切换生肖，同一座建筑保留一个图案。');
 const names=Array.from('鼠牛虎兔龙蛇马羊猴鸡狗猪');
 for(let i=0;i<12;i++){
  let x=IC(i),y=i<6?344:666;
  function IC(a){return 192+(a%6)*243;}
  let active=Math.floor(t*2)%12===i;
  let s=active?1.09:1;
  circle(x,y,107*s,active?gold:'#926c4d');
  circle(x,y,102*s,'#fff1cd');
  sprite('zodiac','animal_'+i,x,y+106*s,1.06*s);
  label(names[i],x,y+145,33,active?gold:ivory,'Noto Serif CJK SC',700,'center');
 }
}
function parts(t){
 bg(2,'舞狮与中国龙','气压服分件与龙身动作演示');
 line(653,217,653,825,'#f9cf8644',2);
 const x=343,y=471;
 let spread=1-ease((t-.5)/2.1)+ease((t-5)/1.7);
 // Pivots deliberately coincide with the open visor and the chest.
 const k=1.57;
 function piece(n,cx,cy,ax,ay,r=0,flip=false){
  sprite('lion',n,x+(cx+ax*spread)*k,y+(cy+ay*spread)*k,k,0,r,flip);
 }
 shadow(325,759,143,13);
 piece('pack',-60,76,-66,3);
 piece('boot',-28,156,-19,24,0,true);
 piece('boot',28,156,19,24);
 piece('jacket',0,92,0,3);
 piece('glove',-57,100,-45,20,.4,true);
 piece('glove',57,100,42,20,-.4);
 piece('helmet',8,0,18,-9);
 label('舞狮气压服',343,832,28,ivory,'Noto Sans CJK SC',600,'center');
 const move=t<2?'idle':t<4?'walk':t<6?'tend':'rest';
 let pos=1190+125*clamp((t-2)/2);
 dragon(pos,595,1.4,t+1.4,move);
 const states=['待机眨眼','爬行','进食','休息'];
 for(let i=0;i<4;i++){
  const hilite=Math.floor(t/2)===i;
  let cx=801+192*i;
  label(states[i],cx,716,28,hilite?gold:'#91a9a9','Noto Sans CJK SC',hilite?700:400,'center');
  if(hilite)box(cx-40,748,80,4,2,gold);
 }
 label('成年果虫  ·  中国龙皮肤',1090,832,28,ivory,'Noto Sans CJK SC',600,'center');
}
(async()=>{
 for(const r of Object.values(rigs))r.pic=await loadImage('ChineseNewYear/anim/assets/'+r.name+'/'+r.name+'_0.png');
 g.imageSmoothingEnabled=true;g.imageSmoothingQuality='high';
 const review=process.argv.includes('--stills');
 const count=22*fps;
 for(let i=0;i<count;i++){
  if(review&&![0,93,166,232,387,445].includes(i))continue;
  let s=i/fps;
  if(s<8)hero(s);else if(s<14)paper(s-8);else parts(s-14);
  if(review){fs.writeFileSync('preview/'+i+'.png',c.toBuffer('image/png'));continue;}
  if(!process.stdout.write(c.data()))await new Promise(done=>process.stdout.once('drain',done));
 }
})().catch(e=>{console.error(e);process.exit(1)});

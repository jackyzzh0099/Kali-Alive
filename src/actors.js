// Tiny, independently scheduled sprite actions. With idle frames we change nothing.
function actors(){
 // Replace a glyph on the original baseline, using the adjacent dark paper for erasure.
 function glyph(x,y,w,h,frames,ms,col=cyan,delay=0){
  const c=canvas(x,y,w,h);
  let last='';
  later(Math.min(ms,248),t=>{
   const v=frames[Math.floor((t+delay)/ms)%frames.length];
   if(v===last)return;
   last=v;clear(c);if(v==null)return;
   c.drawImage(img,x-2,y,2,h,0,0,w,h);
   c.font='bold '+Math.round(h*.85)+'px Consolas,monospace';c.textAlign='center';c.textBaseline='middle';
   c.fillStyle=col;c.fillText(v,w/2,h*.56,w-1)
  })
 }
 // Slide a strip cyclically. Only the repeated cells in the strip are shifted.
 function roll(x,y,w,h,advance,ms,cycle=0){
  const c=canvas(x,y,w,h);
  let prev=0;
  later(ms,t=>{
   const f=cycle?(t%cycle)/cycle:0;
   const d=f>.5?0:Math.round((Math.floor(t/ms)*advance)%w);
   if(prev===d)return;prev=d;clear(c);
   if(d){src(c,d,0,w-d,h,0,0);src(c,0,0,d,h,w-d,0)}
  })
 }
 // Local clean plate and alpha sprites. Motion leaves no stationary twin on the source.
 function sprite(x,y,w,h,pad,period,span,phase,pose,tag){
  const c=canvas(x-pad,y-pad,w+pad*2,h+pad*2);
  c.canvas.dataset.actor=tag;
  const part=canvas(x,y,w,h,false);src(part);
  const fg=part.getImageData(0,0,w,h),p=fg.data;
  const base=canvas(x,y,w,h,false);
  // Only remove ink. Leave the original gradient and grain completely untouched
  // elsewhere, especially between the rat's tail and its ears.
  const clean=base.createImageData(w,h),q=clean.data;
  for(let j=0;j<h;j++){
   const edge=[];
   for(let u=0;u<w;u++){
    const k=(j*w+u)*4;
    if(Math.max(p[k],p[k+1],p[k+2])<55)edge.push(k)
   }
   edge.sort((a,b)=>p[a+2]-p[b+2]);
   const m=edge[edge.length>>1],a=m===undefined?[2,4,10]:p.subarray(m,m+3);
   for(let u=0;u<w;u++){
    const k=(j*w+u)*4;
    const strength=Math.max(p[k]-a[0],p[k+1]-a[1],p[k+2]-a[2]);
    if(strength>5){q.set(a,k);q[k+3]=255}
    p[k+3]=clamp((strength-5)/25)*255
   }
  }
  base.putImageData(clean,0,0);
  part.putImageData(fg,0,0);
  let shown=false;
  later(72,t=>{
   const near=inside(x-18,y-18,w+36,h+36);
   const q=near?t%span:((t-tour<18000?t-tour+phase:t+phase)%period);
   if(q>=span){if(shown)clear(c);shown=false;return Math.min(245,period-q+5)}
   shown=true;clear(c);c.drawImage(base.canvas,pad,pad);
   const f=q/span;c.save();c.translate(pad,pad);
   pose(c,part.canvas,f,w,h);c.restore()
  })
 }
 const nod=(c,b,f,w,h)=>{c.translate(w/2,h);c.rotate(.079*sin(2*pi*f));c.drawImage(b,-w/2,-h)};
 const bob=(c,b,f)=>c.drawImage(b,0,-Math.round(6*sin(pi*f)**2));
 // Rat. Tail pivots at the body, ears fold and the snout twitches.
 sprite(1071,1706,76,164,21,4380,2680,430,(c,b,f,w,h)=>{
  for(let y=0;y<h;y+=3){
   let v=(1-y/h);
   c.drawImage(b,0,y,w,Math.min(h-y,3),Math.round(18*v*sin(4*pi*f-v*2.7)*sin(pi*f)),y,w,Math.min(h-y,3))
  }
 },'rat-tail');
 sprite(952,1843,112,99,10,4200,1170,170,nod,'rat-left');
 sprite(1126,1843,94,99,10,4200,1250,355,nod,'rat-right');
 glyph(1085,2042,35,27,[null,null,null,'+',null,'*',null,null],285,white);
 // Lower tank. Tracks turn independently, gun recoils and its muzzle flashes.
 roll(1501,1885,352,25,11,112,6700);
 roll(1492,1914,359,19,3,124,6700);
 sprite(1706,1741,192,31,12,6700,640,220,(c,b,f)=>c.drawImage(b,-Math.round(10*sin(pi*f)),0),'tank-gun');
 const burst=canvas(1892,1715,69,49);
 later(125,t=>{const f=(t+220)%6700;clear(burst);if(f<480)txt(burst,f<240?'✳':'·',5+f*.064,39-f*.045,24,gold);return f>=480?Math.min(540,6700-f):100});
 // Payload truck. Wheel hubs, rolling road, exhaust rings and a blinking headlamp.
 const road=canvas(2385,2150,463,68);road.canvas.dataset.actor='truck';
 const hubs=[36,93,265,322,437];
 let prev=-1;
 later(107,t=>{
  const driving=(t%9300<6450||inside(2360,1960,505,265));
  const step=driving?Math.floor(t/107)%4:-1;
  if(step===prev)return;prev=step;clear(road);if(step===-1)return;
  for(let x of hubs){road.fillStyle=bg;road.fillRect(x-10,8,20,26);txt(road,['o','/','•','\\'][step],x,31,23,red,'center')}
  const d=step*6;src(road,d,47,455-d,15,0,47);if(d)src(road,0,47,d,15,455-d,47)
 });
 const smoke=canvas(2426,1943,290,115);smoke.canvas.dataset.actor='exhaust';
 later(145,t=>{
  clear(smoke);
  for(const [x,y,w] of [[38,31,104],[190,60,67],[250,94,24]])smoke.drawImage(img,smoke.x+x,smoke.y+y-3,w,2,x,y,w,24);
  for(let j=0;j<6;j++){
   const f=(t/2280+j/6)%1;
   smoke.globalAlpha=clamp((1-f)*2.6);
   txt(smoke,'oO°'[Math.floor(f*3)],254-234*f,114-85*f-11*sin(f*5.7),20+f*6,white)
  }smoke.globalAlpha=1
 });
 glyph(2827,2118,18,26,[null,null,null,'*','o',null],390,gold);
 // Telescope tilts on its axis. The bag's coin and knot move on different beats.
 sprite(905,1450,373,44,17,7860,4110,360,(c,b,f,w,h)=>{
  c.translate(w/2,h/2);c.rotate(.066*sin(f*pi*2));c.drawImage(b,-w/2,-h/2)
 },'scope');
 sprite(2123,1991,168,62,9,5110,1370,460,bob,'loot');
 glyph(2195,2082,29,35,[null,null,'$','S','$',null,null,null],265,cyan);
 // Top hat, blinking face, mecha visor, sword/satellite, little gun and revolving sight.
 sprite(1330,126,168,124,13,7500,1850,715,bob,'hat');
 glyph(1412,251,36,26,[null,null,null,null,null,'--',null,null,null],243,white);
 glyph(2697,494,42,31,[null,null,'--',null,null,null],340,blue);
 glyph(2727,555,53,34,['<<','< ',' <<',null],345,blue);
 glyph(2821,762,40,23,[null,'v','V',null],405,gold);
 glyph(1930,421,32,32,['o','+','x','+'],260,blue);
 const visor=canvas(2232,873,135,30);
 later(184,t=>{
  const k=Math.floor(t/184)%20;clear(visor);if(k>6)return;
  for(const x of [0,95]){visor.fillStyle='rgba(255,39,36,.77)';visor.fillRect(x+(x?6-k:k)*6,6,3,14)}
 });
 glyph(3151,1576,36,32,[null,null,'==','--',null],382,cyan);
 // A low-intensity light acts on the visible backdrop, including moving strokes.
 const signs=[
  [62,179,118,554],[221,119,979,183],[646,370,542,144],[264,584,698,158],
  [1603,185,458,134],[2010,339,576,139],[1900,546,315,66],[2938,301,848,81],
  [2948,435,144,504],[2468,1002,91,723],[2625,1023,651,153],[3543,944,212,796],
  [42,1609,818,403],[46,2040,825,71],[1290,1425,135,780],[1461,1986,597,226],
  [1930,1761,930,162],[520,1315,600,88],[1491,1552,173,176],[1926,1740,260,25],
  [2780,1227,198,33],[62,2176,523,42],[991,1616,209,36],[1520,1766,150,42]
 ];
 signs.forEach(([x,y,w,h],n)=>{
  const vert=w<h,period=4450+(n*683)%7870;
  const len=vert?h:w,band=Math.min(len,64),c=canvas(x,y,vert?w:band,vert?band:h);
  c.decor=true;c.canvas.style.mixBlendMode='color-dodge';
  const g=c.createLinearGradient(0,0,vert?0:band,vert?band:0);
  g.addColorStop(0,'#0000');g.addColorStop(.5,'#707070');g.addColorStop(1,'#0000');
  c.fillStyle=g;c.fillRect(0,0,c.w,c.h);c.canvas.hidden=true;
  let visible=false;
  later(126,t=>{
   const u=((t+n*911)%period)/period;
   if(u>.23||eco||dim){if(visible)c.canvas.hidden=true;visible=false;return 390}
   visible=true;c.canvas.hidden=false;
   const off=Math.round((len-band)*u/.23),dx=vert?0:off,dy=vert?off:0;
   c.canvas.style.transform='translate('+dx+'px,'+dy+'px)';
   c.canvas.style.opacity=.76*sin(pi*u/.23)
  })
 })
}

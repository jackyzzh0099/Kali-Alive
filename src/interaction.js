// A read-only local snapshot of the *current* sprite stack is used to find glyphs.
// Only erase and replace glyphs. All other pixels stay transparent.
function pointer(){
 const R=117,D=2*R;
 const view=canvas(0,0,D,D,false),eraser=canvas(0,0,D,D),patch=canvas(0,0,D,D);
 eraser.decor=true;eraser.canvas.id='glyphMask';
 const fadeIn=180,hold=300,fadeOut=280;
 let lastMove=-Infinity,riseAt=0,from=0,amount=0;
 const smooth=u=>u*u*(3-2*u);
 patch.canvas.id='substitute';
 let dirty=true,prevX=-1e5,prevY=-1e5,lastPaint=-1e5,lastChange=-1e5,seed=0,shown=false;
 let edits=0;
 const glyphs='01#$%?@/+=:_<>[]{}*';
 function intersects(l,x,y){
  return l.x<x+D&&l.y<y+D&&l.x+l.w>x&&l.y+l.h>y
 }
 function sample(x,y){
  clear(view);
  // img is the repaired plate. Every covering sprite, including opaque erasers, is then
  // composited in actual stacking order. Skip decorative light and transition canvases.
  for(const l of surfaces){
   if(l===patch||l.decor||l.canvas.hidden||!l.canvas.isConnected||!intersects(l,x,y))continue;
   const ax=Math.max(l.x,x),ay=Math.max(l.y,y),w=Math.min(x+D,l.x+l.w)-ax,h=Math.min(y+D,l.y+l.h)-ay;
   view.drawImage(l.canvas,ax-l.x,ay-l.y,w,h,ax-x,ay-y,w,h)
  }
  return view.getImageData(0,0,D,D)
 }
 // Native advances of the original terminal faces. For moving sprites the ink
 // boundaries below also follow horizontal motion and vertical baselines.
 function pitch(x,y){
  if(y<96||y>2260)return 20;
  if(x>2930&&y<400)return 11.1;
  if(x>3130&&y<930)return 11.55;
  if(x>2850&&y>1775)return 12;
  if(y>1730&&x>1900&&x<2860)return 14;
  if(x<880&&y>1450)return (y<1580||y>2030)?13:24;
  if(x<610&&y<975)return 15;
  if(x>2500&&y>1200&&y<1710)return 21;
  if(x<1240&&y<780)return 15;
  return 18
 }
 function update(cx,cy){
  const x=cx-R,y=cy-R;
  clear(eraser);clear(patch);
  eraser.canvas.style.transform=patch.canvas.style.transform='translate('+x+'px,'+y+'px)';
  edits=0;
  const frame=sample(x,y),a=frame.data;
  const mask=new Uint8Array(D*D),rows=new Uint16Array(D),cols=new Uint8Array(D);
  const candidates=[];let nearInk=false,nearest,nearestCost=Infinity;
  for(let k=0,i=0;k<mask.length;k++,i+=4){
   if(Math.max(a[i],a[i+1],a[i+2])>88&&a[i+3]>200){
    const yy=(k/D)|0,xx=k-yy*D;
    mask[k]=1;rows[yy]++;
    const cost=(xx-R)**2+(yy-R)**2-2*Math.max(a[i],a[i+1],a[i+2]);
    if(cost<nearestCost){nearest=i;nearestCost=cost}
   }
  }
  function propose(left,right,top,end){
   const mx=(left+right)>>1,my=(top+end)>>1,dx=mx-R,dy=my-R;
   if(dx*dx+dy*dy>103*103||left<2||right>D-3||top<2||end>D-3)return;
   // The smooth foreground logo has no text cells. Preserve its strokes.
   if(inLogo(mx+x,my+y))return;
   let peak=0,num=0,color=0;
   for(let row=top;row<end;row++)for(let col=left;col<right;col++){
    const k=row*D+col;if(!mask[k])continue;
    let i=k*4,v=a[i]+a[i+1]+a[i+2];num++;
    if(v>peak){color=i;peak=v}
   }
   if(num<3||peak===0)return;
   if(dx*dx+dy*dy<53*53)nearInk=true;
   const hash=Math.imul((mx+x)*6679+(my+y)*109+seed,0x45d9f3b)>>>0;
   candidates.push({left,right,top,end,mx,my,color,hash,score:(dx*dx+dy*dy)*(1+(hash%277)/280)})
  }
  function line(start,end){
   cols.fill(0);
   for(let row=start;row<end;row++)for(let col=0;col<D;col++)if(mask[row*D+col])cols[col]=1;
   const advance=pitch(cx,y+start);
   for(let i=0;i<D;){
    if(!cols[i]){i++;continue}
    const left=i;while(i<D&&cols[i])i++;
    const n=Math.max(1,Math.round((i-left)/advance));
    for(let k=0;k<n;k++)propose(Math.round(left+k*(i-left)/n),Math.round(left+(k+1)*(i-left)/n),start,end)
   }
  }
  for(let i=0;i<D;){
   if(!rows[i]){i++;continue}
   const top=i;
   // Join the separate dots of ':' and the dot on 'i', but not adjacent text rows.
   while(i<D&&i-top<33){
    if(rows[i]){i++;continue}
    let j=i;while(j<D&&!rows[j]&&j-i<7)j++;
    if(j>=D||!rows[j]||i-top>12||j-top>21)break;
    i=j
   }
   if(i>top)line(top,i);
   if(i===top)i++
  }
  candidates.sort((p,q)=>p.score-q.score);
  const selected=[];
  if(nearInk)for(const c of candidates){
   if(selected.length>=14)break;
   if(selected.some(k=>Math.abs(c.mx-k.mx)<12&&Math.abs(c.my-k.my)<16))continue;
   selected.push(c);
   const {left,right,top,end,mx,my,color:i,hash}=c;
   const size=Math.min(31,Math.max(14,Math.round((end-top)*1.18)));
   // Erase the original ink down to the local background, including its AA fringe.
   // No full cropped image is ever painted back. Neighbouring cells stay live.
   const l=Math.max(0,left-1),r=Math.min(D,right+1);
   const b=Math.min(D,end+1),t=Math.max(0,top-1);
   let sampleIndex=0,lowest=1e6;
   for(let yy=Math.max(0,t-2);yy<Math.min(b+2,D);yy++)for(let xx=Math.max(0,l-2);xx<Math.min(D,r+2);xx++){
    const idx=4*(yy*D+xx),v=a[idx]+a[idx+1]+a[idx+2];
    if(v<lowest&&a[idx+3]===255){lowest=v;sampleIndex=idx}
   }
   const base=lowest<166?'rgb('+a[sampleIndex]+','+a[sampleIndex+1]+','+a[sampleIndex+2]+')':bg;
   eraser.fillStyle=base;
   for(let yy=t;yy<b;yy++){
    let from=-1;
    for(let xx=l;xx<=r;xx++){
     const idx=(yy*D+xx)*4;
     const erase=xx<r&&Math.max(a[idx],a[idx+1],a[idx+2])>Math.min(72,lowest/3+12);
     if(erase&&from<0)from=xx;
     if(!erase&&from>=0){eraser.fillRect(from,yy,xx-from,1);from=-1}
    }
   }
   const col='rgb('+a[i]+','+a[i+1]+','+a[i+2]+')';
   patch.fillStyle=col;patch.font='bold '+size+'px Consolas,monospace';patch.textAlign='center';patch.textBaseline='middle';
   let w=Math.min(pitch(x+mx,y+my),Math.max(11,r-l));
   patch.fillText(glyphs[hash%glyphs.length],mx,my+1,w);edits++
  }
  // Empty space uses an absolute 18 x 27 terminal grid. Never place a filler
  // where it would overlap ink, even at the edge of a moving sprite.
  patch.canvas.dataset.kind=edits?'replace':'grid';
  if(!edits&&!inLogo(cx,cy)){
   const gx=Math.round((cx-9)/18)*18+9,gy=Math.round((cy-13)/27)*27+13;
   patch.font='bold 21px Consolas,monospace';patch.textAlign='center';patch.textBaseline='middle';
   const pigment=candidates[0]?.color??nearest;
   patch.fillStyle=pigment===undefined?cyan:'rgb('+a[pigment]+','+a[pigment+1]+','+a[pigment+2]+')';
   for(let k=0;k<35&&edits<10;k++){
    const cell=((seed%35)+k*13)%35,xx=gx+18*(cell%7-3),yy=gy+27*(Math.floor(cell/7)-2);
    const u=xx-x,v=yy-y;
    if(inLogo(xx,yy))continue;
    let empty=true;
    for(let row=v-13;row<=v+13&&empty;row++)for(let col=u-8;col<=u+8;col++)if(mask[row*D+col]){empty=false;break}
    if(!empty)continue;
    patch.globalAlpha=.86-.3*(k%3);patch.fillText(glyphs[(seed+k*7)%glyphs.length],u,v);edits++;
   }
   patch.globalAlpha=1;
  }
  patch.canvas.dataset.count=edits;
 }
 function hide(){
  eraser.canvas.hidden=patch.canvas.hidden=true;
  eraser.canvas.style.opacity=patch.canvas.style.opacity=0;
  shown=false;amount=0
 }
 resetPointer=()=>{px=py=-1e4;hide();lastMove=-Infinity;eyeHover(false);dirty=true};
 resetPointer();
 // If an underlying cell changes, update its substitution during that same scene tick.
 markDirty=l=>{if(shown&&intersects(l,prevX-R,prevY-R))dirty=true};
 pointerTick=now=>{
  const age=now-lastMove;
  if(!$('interact').checked||px<0||py<0||px>=W||py>=H||age>=hold+fadeOut){
   if(shown)hide();
   return
  }
  if(!shown){eraser.canvas.hidden=patch.canvas.hidden=false;shown=true;dirty=true}
  const x=Math.round(px),y=Math.round(py);
  if(age<hold&&now-lastChange>=93){lastChange=now;seed=(Math.random()*0x7fffffff)|0;dirty=true}
  if(dirty||((x-prevX)**2+(y-prevY)**2>49&&now-lastPaint>=16)){
   update(x,y);lastPaint=now;prevX=x;prevY=y;dirty=false
  }
  // Fade out the source ink first and restore it only after its replacement is gone.
  // Animate layer opacity without re-sampling the artwork on every fade frame.
  const next=age>hold?1-smooth(clamp((age-hold)/fadeOut)):
   from+(1-from)*clamp((now-riseAt)/fadeIn);
  if(next!==amount||lastPaint===now){
   amount=next;
   const replace=patch.canvas.dataset.kind==='replace';
   eraser.canvas.style.opacity=replace?smooth(clamp(amount/.23)):0;
   patch.canvas.style.opacity=replace?smooth(clamp((amount-.23)/.77)):smooth(amount)
  }
 };
 S.onpointermove=e=>{
  lastInput=performance.now();S.classList.remove('quiet');
  if(!active()||booting||!$('interact').checked)return;
  if(lastInput-lastMove>=hold){from=amount;riseAt=lastInput}
  lastMove=lastInput;
  px=(e.clientX-originX)/scale;py=(e.clientY-originY)/scale;
  eyeHover(inside(2060,1014,190,146));
  if(dim||resting)wake()
 };
 S.onpointerleave=resetPointer;$('interact').onchange=resetPointer;
 later(1060,()=>{S.classList.toggle('quiet',performance.now()-lastInput>3100)},1)
}

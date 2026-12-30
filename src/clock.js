// One phase-locked gate drives the whole scene. The monitor counts accepted ticks only.
let frameId=0,due=0,limit=120,flowStart=0,rateCount=0,frameHook=null;
let eyeHover=()=>{},eyeTick=null,resetPointer=()=>{},pointerTick=()=>{},setFlow=()=>{};
const num=/[-+]?(?:\d*\.?\d+)/g;
function animate(el,keys,duration,delay=0,group='ambient'){
 // Compile opacity and equal-format transforms once. Slow twinkles don't need 240 style writes/s.
 let props={opacity:[],transform:[]};
 for(let i=0;i<keys.length;i++){
  const k=keys[i],t=(k.offset??i/(keys.length-1))*duration;
  if(k.opacity!=null)props.opacity.push({t,v:k.opacity});
  if(k.transform)props.transform.push({t,v:k.transform.match(num).map(Number),parts:k.transform.split(num)});
 }
 let lastOpacity=-1,lastTime=-1e9,speed=1,phase=0;
 const slow=keys[0].transform?.startsWith('scale')||(!props.transform.length&&group!=='cursor');
 const tick=(now,force=false)=>{
  if(!force&&slow&&now>=lastTime&&now-lastTime<65)return;
  lastTime=now;
  let x=((now*speed+phase-delay)%duration+duration)%duration,arr=props.opacity;
  let i=1;while(i<arr.length-1&&x>arr[i].t)i++;
  let a=arr[i-1],b=arr[i],f=clamp((x-a.t)/(b.t-a.t));
  let op=group==='cursor'?(x>duration*.5?1:0):Math.round((a.v+(b.v-a.v)*f)*128)/128;
  if(op!==lastOpacity){el.style.opacity=op;lastOpacity=op}
  if(!op||!props.transform.length)return;
  arr=props.transform;i=1;while(i<arr.length-1&&x>arr[i].t)i++;
  a=arr[i-1];b=arr[i];f=clamp((x-a.t)/(b.t-a.t));
  let str=b.parts[0];
  for(let k=0;k<a.v.length;k++)str+=(Math.round((a.v[k]+(b.v[k]-a.v[k])*f)*1000)/1000)+b.parts[k+1];
  el.style.transform=str
 };
 el.style.opacity=0;
 if(!slow&&props.transform.length)el.style.willChange='transform,opacity';
 const track={el,group,tick,enabled:true,updatePlaybackRate(s){if(s!==speed){phase+=(world-flowStart)*(speed-s);speed=s}}};
 tracks.push(track);return track
}
function later(ms,fn,slow=2){jobs.push({ms,fn,next:0,slow})}
function motion(){
 for(const track of tracks){
  const show=track.enabled&&!dim&&(!eco||track.group==='cursor');
  track.el.hidden=!show
 }
}
function policy(){
 const m=$('mode').value;
 const low=m==='eco'||(m==='auto'&&(resting||battery?.charging===false));
 const target=dim?3:low?10:Number($('cap').value);
 if(target!==limit){limit=target;due=0;checkFps()}
 eco=low;motion()
}
function run(timestamp){
 frameId=timer=0;
 if(!active()||!ready)return;
 const now=performance.now(),idle=now-lastInput;
 const rest=idle>32000&&panel.hidden&&!booting;
 const dark=$('oled').checked&&idle>90000&&panel.hidden&&!booting;
 if(rest!==resting||dark!==dim){
  resting=rest;dim=dark;$('shade').style.opacity=dim?.46:0;policy()
 }
 let t=timestamp??now;
 const step=1000/(booting?Math.min(+$('cap').value,60):limit);
 if(!due||t>=due-.55){
  due=!due||t-due>step*2?t+step:due+step;
  if(due<=t+.55)due+=step;
  world=now-epoch;
  if(booting)bootTick(world-bootAt);
  if(!booting){
   if($('oled').checked&&world-lastShift>65000){shift=(shift+1)%8;lastShift=world;resize()}
   for(const j of jobs)if(world>=j.next-.5){
    const next=j.fn(world);
    j.next=world+(next||j.ms)*(dim?Math.max(j.slow,3):eco?j.slow:1)
   }
   for(const tr of tracks)if(!tr.el.hidden)tr.tick(world-flowStart);
   if(frameHook)frameHook(world);
   if(eyeTick)eyeTick(world);
   pointerTick(now)
  }
  rateCount++;
  if($('fps').checked&&!booting)measure(t)
 }
 if(!active())return;
 if(limit<=10&&!booting)timer=setTimeout(()=>requestTick(),Math.max(10,due-performance.now()-5));
 else requestTick()
}
function requestTick(){if(!frameId&&active()&&ready)frameId=requestAnimationFrame(run)}
function wake(){
 clearTimeout(timer);timer=0;due=0;requestTick()
}
function sync(){
 const h=!active();
 if(h!==hidden){
  if(h){freeze=elapsed();clearTimeout(timer);cancelAnimationFrame(frameId);frameId=timer=0;resetPointer()}
  else epoch=performance.now()-freeze;
  hidden=h
 }
 policy();balanceLive();if(!h&&ready)wake();checkFps()
}
function refresh(){for(const j of jobs)j.next=0;if(ready)wake()}


// The host sends only settings, monitor samples and desktop-relative pointer coordinates.
let entered=false,suspended=false;
const post=s=>chrome.webview.postMessage(s);
chrome.webview.addEventListener('message',({data:m})=>{
 if(m.settings){
  for(const [id,value] of Object.entries(m.settings)){
   const e=$(id);
   if(!e)continue;
   if(e.type==='checkbox')e.checked=value==='1';else e.value=value;
   e.onchange?.()
  }
  lastInput=performance.now();refresh()
 }
 if(m.metrics){
  liveData=m.metrics;
  if(liveData.ac!==null){
   if(lastPower===false&&liveData.ac)charge=elapsed();
   lastPower=liveData.ac;
   battery={charging:lastPower,level:liveData.bat==null?null:liveData.bat/100};policy()
  }
 }
 if(m.move)S.onpointermove({clientX:m.move[0]/devicePixelRatio,clientY:m.move[1]/devicePixelRatio});
 if(m.leave)resetPointer();
 if(m.sleep!==undefined){suspended=m.sleep;sync()}
 if(m.pause!==undefined){paused=m.pause;sync()}
 if(m.start){
  entered=true;paused=false;suspended=false;
  epoch=performance.now();freeze=0;world=0;sync();
  if(m.start==='skip'){endBoot();story=0;refresh();post('playing')}else boot();S.style.visibility='visible'
 }
 if(m.tour)perform();
 if(m.inspect)post('check '+JSON.stringify({ready,entered,booting,suspended,paused,frames:rateCount,cap:limit,stats:$('stats').value,cpu:liveData?.cpu!=null,px,py,screen:$('screen').textContent,visibility:document.visibilityState}))
});

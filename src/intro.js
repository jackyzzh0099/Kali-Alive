// The silhouette follows the supplied logo's black outer stroke, including the gaps
// between the three wings. It is shared by the intro, glyph hit test and sprites.
const logoOutline=new Path2D('M1166 964 Q1168 938 1194 932 Q1518 839 1777 890 Q1797 895 1801 923 Q1809 966 1848 1000 L1890 997 Q1871 951 1909 939 Q2070 950 2181 1067 L2203 1087 Q2222 1094 2246 1092 Q2279 1087 2298 1114 L2454 1091 Q2492 1090 2485 1138 L2472 1151 L2480 1229 L2469 1243 L2488 1258 L2498 1378 L2525 1446 Q2547 1516 2443 1501 L2401 1476 L2380 1481 Q2397 1540 2396 1573 Q2399 1620 2344 1600 L2307 1491 L2244 1498 L2203 1498 L2194 1547 L2129 1559 L2082 1537 L1982 1556 Q1976 1588 1919 1581 L1873 1563 L1741 1581 L1711 1615 L1646 1620 L1610 1608 L1552 1625 L1514 1588 L1465 1590 L1432 1567 L1440 1509 L1417 1318 Q1369 1253 1431 1235 L1722 1195 Q1715 1111 1776 1042 Q1565 1094 1332 1266 Q1277 1291 1270 1248 Q1264 1227 1293 1203 Q1376 1122 1527 1034 Q1366 1075 1196 1151 Q1148 1160 1146 1114 Q1145 1088 1180 1075 Q1324 998 1516 952 Q1375 957 1201 996 Q1164 998 1166 964 Z M1824 1177 Q1829 1072 1939 1075 L2082 1095 L2105 1123 L2151 1143 Z');
const hit=document.createElement('canvas').getContext('2d');
function inLogo(x,y){return x>1138&&x<2545&&y>850&&y<1630&&hit.isPointInPath(logoOutline,x,y,'evenodd')}
const groups=[
 [25,100,185,675],[213,102,1008,219],[1219,100,39,675],[226,327,391,240],[635,338,562,195],[220,568,983,207],
 [35,777,1555,30],[22,815,435,157],[95,981,449,450],[511,808,727,612],[1238,807,342,610],
 [1260,96,313,680],[1574,99,1008,238],[1574,337,418,300],[1992,337,594,183],[1890,520,525,116],
 [2400,509,184,27],[1680,640,765,555],[1580,1195,865,521],[2590,99,334,841],
 [2930,113,900,294],[2935,422,163,528],[3137,410,584,519],[2446,965,140,770],[2600,971,942,235],
 [3543,936,257,820],[2600,1218,930,537],[23,1438,868,147],[23,1590,864,437],[23,2031,864,110],
 [23,2162,819,62],[895,1438,393,260],[883,1701,394,532],[1289,1421,174,815],
 [1464,1420,207,309],[1464,1732,444,210],[1910,1733,953,204],[1452,1968,617,262],
 [2072,1963,290,267],[2363,1962,493,271],[2864,1771,965,232],[2864,2005,965,229]
];
const edges=[
 [0,0,313,90],[313,0,566,90],[879,0,558,90],[1437,0,55,90],[1492,0,743,90],[2235,0,52,90],
 [2287,0,565,90],[2852,0,589,90],[3441,0,197,90],[3638,0,202,90],
 [0,2270,325,130],[325,2270,397,130],[722,2270,444,130],[1166,2270,195,130],
 [1361,2270,447,130],[1808,2270,220,130],[2028,2270,437,130],[2465,2270,260,130],
 [2725,2270,427,130],[3152,2270,311,130],[3463,2270,377,130]
];
let intro=null,renderBars=()=>{};
function elementLayer(root,x,y,w,h){
 const c=canvas(x,y,w,h,false);root.append(c.canvas);
 Object.assign(c.canvas.style,{position:'absolute',left:x+'px',top:y+'px',opacity:'0'});
 return c
}
function bootSprites(list,start,span,edge=false){
 const slots=[...list];
 for(let i=slots.length-1;i>0;i--){
  const j=Math.floor(Math.random()*(i+1));[slots[i],slots[j]]=[slots[j],slots[i]];
 }
 for(let n=0;n<slots.length;n++){
  const [x,y,w,h]=slots[n],c=elementLayer(intro.root,x,y,w,h);
  src(c);
  if(edge&&$('stats').value!=='art')for(const ctx of bars)if(x+w>ctx.x&&x<ctx.x+ctx.w)c.drawImage(ctx.canvas,ctx.x-x,ctx.y-y);
  // The alpha mask contains strokes only. No visible tiles or rectangular wipes.
  const pixels=c.getImageData(0,0,w,h),a=pixels.data;
  for(let i=0;i<a.length;i+=4){
    let max=Math.max(a[i],a[i+1],a[i+2]);
    a[i+3]=edge?Math.min(255,Math.max(0,(max-12)*6)):Math.min(255,Math.max(0,(max-62)*5))
  }
  c.putImageData(pixels,0,0);
  if(!edge&&x<2550&&x+w>1140&&y<1630&&y+h>860){
   c.save();c.translate(-x,-y);c.globalCompositeOperation='destination-out';c.fill(logoOutline,'evenodd');c.restore()
  }
  intro.nodes.push({el:c.canvas,at:start+span*n/slots.length,done:false})
 }
}
function boot(){
 endBoot();resetPointer();tour=-1e6;panic=eye=hop=-1e6;
 const root=layer(0,0,W,H,'background:#000;overflow:hidden;z-index:8');
 root.id='intro';
 const glow=document.createElement('div');
 glow.style.cssText='position:absolute;inset:0;opacity:0;background:radial-gradient(ellipse 1320px 815px at 50% 52%,#383a43 0%,#1e2028 49%,#02040a 100%)';
 root.append(glow);
 const logo=elementLayer(root,1120,843,1440,810);
 logo.save();logo.translate(-1120,-843);logo.clip(logoOutline,'evenodd');logo.drawImage(img,0,0);logo.restore();
 // Any colour touching the exterior of the silhouette belongs to another
 // element. The actual white and red artwork is enclosed in a black outline.
 const raster=logo.getImageData(0,0,logo.w,logo.h),ink=raster.data;
 const stride=logo.w,stack=new Uint32Array(stride*logo.h);
 let size=0;
 const visit=i=>{
  const k=i*4;
  if(!ink[k+3]||Math.max(ink[k],ink[k+1],ink[k+2])<14)return;
  ink[k+3]=0;stack[size++]=i
 };
 for(let y=1;y<logo.h-1;y++)for(let i=y*stride+1;i<(y+1)*stride-1;i++){
  if(!ink[4*i+3])continue;
  if(!ink[4*(i-1)+3]||!ink[4*(i+1)+3]||!ink[4*(i-stride)+3]||!ink[4*(i+stride)+3])visit(i)
 }
 while(size>0){const i=stack[--size];visit(i-1);visit(i+1);visit(i-stride);visit(i+stride)}
 logo.putImageData(raster,0,0);
 logo.canvas.style.filter='drop-shadow(0 9px 11px #0008)';
 const iris=elementLayer(root,2068,1022,180,140);
 const halo=iris.createRadialGradient(90,70,0,90,70,68);
 halo.addColorStop(0,'#ff2b23');halo.addColorStop(.15,'#ff20159b');halo.addColorStop(1,'#ff211000');
 iris.fillStyle=halo;iris.fillRect(0,0,180,140);iris.fillStyle='#fff3cc';iris.fillRect(87,69,7,3);
 const cmd=elementLayer(root,31,2287,1250,82);
 intro={root,glow,logo:logo.canvas,iris:iris.canvas,cmd,nodes:[],typed:-1,edges:false,art:false};
 booting=true;bootAt=elapsed();lastInput=performance.now();wake()
}
function bootTick(t){
 const p=intro;
 if(!p)return;
 const text='kali@lab:~$ ./kali-alive --start';
 const n=Math.min(text.length,Math.max(0,Math.floor((t-175)/41)));
 if(t<1750){
  if(n!==p.typed){
   p.typed=n;const c=p.cmd;clear(c);
   c.font='bold 38px Consolas,monospace';
   const prefix=text.slice(0,Math.min(12,n));
   txt(c,prefix,0,52,38,red);
   let dx=c.measureText(prefix).width;
   if(n>12){txt(c,text.slice(12,n),dx,52,38,cyan);dx+=c.measureText(text.slice(12,n)).width}
   if(t>115){c.fillStyle=red;c.fillRect(dx+3,20,19,37)}
  }
  p.cmd.canvas.style.opacity=t>140?clamp((1750-t)/126):0
 }else p.cmd.canvas.style.opacity=0;
 if(t>1450&&!p.edges){p.edges=true;renderBars(world);bootSprites(edges,1830,1290,true)}
 if(t>2250&&!p.art){p.art=true;bootSprites(groups,5070,1810)}
 if(t>2930){
  const g=clamp((t-3100)/1100);p.glow.style.opacity=g*g*(3-2*g)
 }
 if(t>=3600){
  p.logo.style.opacity=t<3680?.32:t<3780?0:t<3910?.76:t<3980?.17:t<4160?.93:t<4220?.44:1;
  p.iris.style.opacity=clamp((t-4360)/105)*clamp((5230-t)/440)
 }
 for(let node of p.nodes){
  let u=t-node.at;if(u<0||node.done)continue;
  node.el.style.opacity=u<65?.68:u<131?.06:u<216?.92:u<261?.38:clamp((u-213)/149);
  node.done=u>=362
 }
 if(t>7240)p.root.style.opacity=clamp((7560-t)/320);
 if(t>=7560)endBoot()
}
function endBoot(){
 if(!intro)return;
 intro.root.remove();intro=null;booting=false;checkFps();
 story=elapsed()+270;flowStart=elapsed()-3730;
 for(const j of jobs)j.next=0;
 due=0
}

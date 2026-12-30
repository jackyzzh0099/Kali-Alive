// Share every visual effect and the exact PNG with the standalone web preview.
const fs=require('fs'), path=require('path');
process.chdir(__dirname);
const read=p=>fs.readFileSync(p,'utf8');
function replace(a,b){
 if(!html.includes(a))throw Error('Web template changed: '+a);
 html=html.replace(a,()=>b)
}
let html=read('../src/wall.html').replace(/\/\* @([a-z]+) \*\//g,(_,m)=>read('../src/'+m+'.js'));
replace('#stage{position:absolute;', '#stage{visibility:hidden;position:absolute;');
replace('@@IMAGE@@','');
replace('unpack();',"raw.src='art.png';");
replace('active=()=>!document.hidden','active=()=>entered&&!suspended&&!document.hidden');
replace('if(location.hash!==\'#skip\')boot();else{story=0;refresh()}',"post('ready')");
replace("setTimeout(()=>{if(!booting&&!original&&!paused&&panel.hidden&&tour<0&&!document.hidden)toast('H  控制台　 ·　 F  全屏　 ·　 E  彩蛋巡演　 ·　 P  帧率',4400)},7900)","$('open').hidden=true");
replace('if(t>=7560)endBoot()', "if(t>=7560){endBoot();post('playing')}");
replace("console.error(e);S.style.visibility", "post('failed');console.error(e);S.style.visibility");
replace("S.style.visibility='visible';","S.style.visibility='hidden';");
replace("addEventListener('keydown',e=>{","if(false)addEventListener('keydown',e=>{");
replace("S.ondblclick=()=>action('f');","S.ondblclick=null;");
replace('start().catch(',read('bridge.js')+'\nstart().catch(');
replace('<head>',`<head><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src 'self' data:; script-src 'unsafe-inline'; style-src 'unsafe-inline'; base-uri 'none'">`);
new Function(html.split('<script>')[1].split('</script>')[0]);
fs.mkdirSync('bin/Scene',{recursive:true});
fs.writeFileSync('bin/Scene/index.html',html);
fs.copyFileSync('../src/Kali-ASCII-Aligned-3840x2400.png','bin/Scene/art.png');
// Compile only the sampling code. The desktop version has no server or loopback listener.
let code=read('../src/MonitorPreview.cs').split(' static void Send(')[0];
if(!code.includes('static string Sample()'))throw Error('Missing counters');
fs.writeFileSync('bin/Counters.g.cs',code+`
 static bool attempted;
 static IntPtr module;
 public static string Get(){
  Power power;
  bool ac=GetSystemPowerStatus(out power)&&power.AC==1;
  if(ac&&!attempted){attempted=true;InitGPU();}
  if(!ac&&attempted)Release();
  return Sample();
 }
 [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr h);
 public static void Release(){
  device=IntPtr.Zero;attempted=false;
  if(nv){nv=false;try{nvmlShutdown();}catch{}}
  if(module!=IntPtr.Zero){FreeLibrary(module);module=IntPtr.Zero;}
 }
}`.trimEnd());
const f='bin/Counters.g.cs';
fs.writeFileSync(f,read(f).replace('if(LoadLibraryW(Path.Combine(Environment.SystemDirectory,"nvml.dll"))','if((module=LoadLibraryW(Path.Combine(Environment.SystemDirectory,"nvml.dll")))'));

using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
[assembly:System.Reflection.AssemblyTitle("Kali Alive")]
[assembly:System.Reflection.AssemblyProduct("Kali Alive")]
[assembly:System.Reflection.AssemblyVersion("1.1.0.0")]

sealed class Kali : Form {
 static readonly bool qa=Array.IndexOf(Environment.GetCommandLineArgs(),"--test")>=0;
 static readonly string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),qa?"Kali Alive QA":"Kali Alive");
 static readonly string app=AppDomain.CurrentDomain.BaseDirectory;
 static readonly string pref=Path.Combine(home,"settings.json");
 static readonly string log=Path.Combine(home,"desktop.log");
 static readonly JavaScriptSerializer json=new JavaScriptSerializer();
 static readonly Dictionary<string,string> settings=new Dictionary<string,string>{
  {"adapter","auto"},{"workspace","your workspace"},{"cap","120"},{"mode","auto"},{"stats","real"},{"oled","1"},{"interact","1"},{"glitch","1"},{"fps","0"},{"wait","1"},{"autoPause","1"}
 };
 static bool test;
 static void Log(string msg){
  try{File.AppendAllText(log,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+msg+Environment.NewLine);}catch{}
 }
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static Icon Symbol(){
  using(var b=new Bitmap(64,64))using(var g=Graphics.FromImage(b)){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var p=new Pen(Color.FromArgb(62,232,200),9)){
    g.DrawLines(p,new[]{new Point(6,12),new Point(26,31),new Point(6,50)});
    p.Color=Color.FromArgb(255,65,55);g.DrawLine(p,32,49,60,49);
   }
   IntPtr h=b.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
  }
 }
 [STAThread]static int Main(string[] args){
  Directory.CreateDirectory(home);
  if(File.Exists(log)&&new FileInfo(log).Length>262144)File.WriteAllText(log,"");
  if(args.Length>0&&args[0]=="--icon"){using(var ico=Symbol())using(var f=File.Create("Kali.ico"))ico.Save(f);return 0;}
  if(args.Length>0&&(args[0]=="--enable"||args[0]=="--disable")){
   try{bool on=args[0]=="--enable";string result=Startup.Set(on);Log("startup "+result);return (result!="off")==on?0:1;}
   catch(Exception e){Log(e.ToString());return 2;}
  }
  test=Array.IndexOf(args,"--test")>=0;
  bool first;
  using(var single=new System.Threading.Mutex(true,test?@"Local\KaliAlive.Test":@"Local\KaliAlive.Jacky.Desktop",out first)){
   if(!first)return 0;
   Desktop.SetProcessDpiAwarenessContext((IntPtr)(-4));
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.ThreadException+=(s,e)=>{Log(e.Exception.ToString());Application.Exit();};
   try{
    if(File.Exists(pref))try{
     foreach(var kv in json.Deserialize<Dictionary<string,string>>(File.ReadAllText(pref)))
      if(settings.ContainsKey(kv.Key))settings[kv.Key]=kv.Value;
    }catch{Log("Invalid settings, using defaults");}
    if(test)settings["stats"]="sim";
    if(String.IsNullOrWhiteSpace(settings["workspace"])||settings["workspace"].Length>46)settings["workspace"]="your workspace";
    using(var f=new Kali())Application.Run(f);
    return 0;
   }catch(Exception e){Log(e.ToString());return 3;}
  }
 }
 readonly Timer heart=new Timer(),cursor=new Timer(),blink=new Timer();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly Stopwatch time=Stopwatch.StartNew();
 readonly ToolStripMenuItem pause=new ToolStripMenuItem(),enter=new ToolStripMenuItem(),launch=new ToolStripMenuItem("登录时立即启动");
 CoreWebView2Controller controller;
 CoreWebView2 web;
 bool waiting,loaded,started,docked,paused,locked,covered,sleep,closed,sampling,visibleCursor,caret=true,finishing;
 long nextSample,startedAt,lastMotion;
 Point lastPoint=new Point(-1,-1);
 int failures;
 string State {get{return waiting?"等待按键":!started?"正在加载":paused?"已暂停":!docked?"开场动画":sleep?"已自动暂停":"动态壁纸";}}
 public Kali(){
  Text="Kali Alive";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
  StartPosition=FormStartPosition.Manual;Bounds=Screen.PrimaryScreen.Bounds;BackColor=Color.Black;
  DoubleBuffered=true;KeyPreview=true;Icon=Symbol();
  waiting=settings["wait"]=="1"||test;
  tray.Icon=Icon;tray.ContextMenuStrip=menu;tray.Text="Kali Alive · "+State;
  SetupMenu();tray.Visible=true;tray.DoubleClick+=(s,e)=>{if(waiting)EnterScene();else if(docked)TogglePause();};
  heart.Interval=500;heart.Tick+=Tick;
  cursor.Interval=16;cursor.Tick+=Pointer;
  blink.Interval=525;blink.Tick+=(s,e)=>{caret=!caret;Invalidate(new Rectangle(0,Height*8/10,Width,Height/5));};
  SystemEvents.SessionSwitch+=Session;
  SystemEvents.PowerModeChanged+=PowerChanged;
  SystemEvents.DisplaySettingsChanged+=DisplayChanged;
 }
 protected override bool ShowWithoutActivation {get{return test;}}
 protected override void OnPaint(PaintEventArgs e){
  if(!waiting)return;
  var g=e.Graphics;
  float k=Math.Min(ClientSize.Width/3840f,ClientSize.Height/2400f);
  float x=(ClientSize.Width-3840*k)/2+31*k,y=(ClientSize.Height+2400*k)/2-170*k;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  using(var font=new Font("Consolas",38*k,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var cyan=new SolidBrush(Color.FromArgb(59,227,196)))
  using(var red=new SolidBrush(Color.FromArgb(255,48,42)))
  using(var white=new SolidBrush(Color.FromArgb(218,229,245))){
   var fmt=StringFormat.GenericTypographic;
   Action<string,Brush> draw=(line,b)=>{g.DrawString(line,font,b,x,y,fmt);x+=g.MeasureString(line,font,10000,fmt).Width;};
   draw("kali@lab:~$",red);x+=23*k;draw("Press any key to enter ",white);x+=21*k;
   draw(settings["workspace"],cyan);draw("...",white);
   if(caret)g.FillRectangle(red,x+12*k,y+4*k,19*k,37*k);
  }
 }
 protected override bool ProcessKeyPreview(ref Message m){
  if(waiting&&(m.Msg==256||m.Msg==260)&&!(m.WParam.ToInt32()==115&&m.Msg==260)){EnterScene();return true;}
  return base.ProcessKeyPreview(ref m);
 }
 protected override void WndProc(ref Message m){
  if(waiting&&(m.Msg==256||m.Msg==260)&&!(m.WParam.ToInt32()==115&&m.Msg==260)){
   EnterScene();return;
  }
  if(m.Msg==0x219&&m.WParam.ToInt64()==7)HardwareChanged();
  base.WndProc(ref m);
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(waiting&&e.Button==MouseButtons.Right)menu.Show(Cursor.Position);
  base.OnMouseDown(e);
 }
 protected override async void OnShown(EventArgs e){
  base.OnShown(e);Log("start "+State+" "+Bounds);
  try{
   if(test)Desktop.BehindApps(Handle);
   else if(waiting)Activate();
   if(waiting)blink.Start();
   heart.Start();
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(home,"WebView2"),null);
   if(closed)return;
   controller=await env.CreateCoreWebView2ControllerAsync(Handle);
   if(closed){controller.Close();return;}
   controller.DefaultBackgroundColor=Color.Black;
   controller.Bounds=new Rectangle(0,0,2,2);controller.IsVisible=true;web=controller.CoreWebView2;
   Log("renderer ready");
   web.Settings.AreDevToolsEnabled=false;web.Settings.AreDefaultContextMenusEnabled=false;
   web.Settings.AreBrowserAcceleratorKeysEnabled=false;web.Settings.IsZoomControlEnabled=false;
   web.Settings.IsStatusBarEnabled=false;web.Settings.AreHostObjectsAllowed=false;
   web.SetVirtualHostNameToFolderMapping("kali-alive.invalid",Path.Combine(app,"Scene"),CoreWebView2HostResourceAccessKind.DenyCors);
   const string url="https://kali-alive.invalid/index.html";
   web.NavigationStarting+=(s,a)=>{a.Cancel=a.Uri!=url;};
   web.NewWindowRequested+=(s,a)=>a.Handled=true;
   web.PermissionRequested+=(s,a)=>a.State=CoreWebView2PermissionState.Deny;
   web.NavigationCompleted+=async(s,a)=>{Log("navigation "+a.IsSuccess);if(test)Log(await web.ExecuteScriptAsync("JSON.stringify([document.readyState,location.href,typeof ready,document.images[0]?.naturalWidth,window.lastError])"));if(!a.IsSuccess)Fail("Navigation "+a.WebErrorStatus);};
   web.ProcessFailed+=(s,a)=>{Log("webview "+a.ProcessFailedKind);if(a.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited||a.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited)Fail("renderer exited");};
   web.WebMessageReceived+=(s,a)=>{
    if(closed||a.Source!=url)return;
    string msg=a.TryGetWebMessageAsString();Log(msg);
    if(msg=="ready"){loaded=true;Configure();if(!waiting)BeginScene();else if(test)Verify();}
    else if(msg=="failed")Fail("scene load");
    else if(msg=="playing")BeginInvoke(new Action(DockScene));
   };
   await web.AddScriptToExecuteOnDocumentCreatedAsync("window.addEventListener('error',e=>{window.lastError=e.message;chrome.webview.postMessage('error '+e.message+' '+e.lineno)})");
   web.Navigate(url);
  }catch(Exception err){Fail(err.ToString());}
 }
 void Fail(string why){
  if(closed||finishing)return;finishing=true;Log(why);
  tray.ShowBalloonTip(2000,"Kali Alive","动画启动失败，已恢复系统桌面。详情见 desktop.log。",ToolTipIcon.Error);
  BeginInvoke(new Action(Close));
 }
 void Send(object m){if(loaded&&!closed)web.PostWebMessageAsJson(json.Serialize(m));}
 void Configure(){Send(new{settings=settings});nextSample=0;}
 void EnterScene(){
  if(!waiting)return;
  waiting=false;blink.Stop();Invalidate();Log("enter");
  if(loaded)BeginScene();
 }
 void BeginScene(){
  started=true;startedAt=time.ElapsedMilliseconds;
  controller.Bounds=ClientRectangle;controller.IsVisible=true;Send(new{start="play"});Sample();
 }
 void DockScene(){
  if(closed)return;
  if(test)docked=true;
  if(!docked){
   if(!Desktop.Attach(Handle)){if(++failures>18)Fail("desktop not ready");return;}
   docked=true;controller.Bounds=ClientRectangle;controller.NotifyParentWindowPositionChanged();
   Log(Desktop.Layout(Handle));
  }
  failures=0;UpdateState();
 }
 void Session(object sender,SessionSwitchEventArgs e){
  if(closed||!IsHandleCreated)return;
  BeginInvoke(new Action(()=>{if(e.Reason==SessionSwitchReason.SessionLock)locked=true;
    if(e.Reason==SessionSwitchReason.SessionUnlock)locked=false;UpdateState();}));
 }
 void DisplayChanged(object s,EventArgs e){
  if(closed||!IsHandleCreated)return;
  BeginInvoke(new Action(()=>{HardwareChanged();if(docked&&!test)Desktop.Place(Handle);else Bounds=Screen.PrimaryScreen.Bounds;
   if(controller!=null&&started){controller.Bounds=ClientRectangle;controller.NotifyParentWindowPositionChanged();}}));
 }
 void Tick(object sender,EventArgs e){
  long now=time.ElapsedMilliseconds;
  if(!loaded&&now>45000){Fail("timeout");return;}
  if(!started)return;
  if(!docked&&now-startedAt>11000){DockScene();return;}
  if(!test&&docked&&!Desktop.Attached(Handle)){
   if(!Desktop.Attach(Handle)){if(++failures>30)Fail("lost desktop");return;}
   failures=0;controller.Bounds=ClientRectangle;controller.NotifyParentWindowPositionChanged();
  }
  covered=docked&&!test&&settings["autoPause"]=="1"&&Desktop.Covered();
  UpdateState();
  if(!sleep&&!paused&&now>=nextSample&&settings["stats"]=="real")Sample();
 }
 void UpdateState(){
  if(!started||closed)return;
  bool stop=locked||covered;
  if(stop!=sleep){
   sleep=stop;Send(new{sleep=sleep});
   if(!sleep){nextSample=0;lastPoint=new Point(-1,-1);}
  }
  cursor.Enabled=!test&&docked&&!sleep&&!paused;
  if(!sampling&&(sleep||paused||settings["stats"]!="real"))MonitorPreview.Release();
  string t="Kali Alive · "+State;if(tray.Text!=t)tray.Text=t;
 }
 readonly ToolStripMenuItem gpuMenu=new ToolStripMenuItem("监控显卡");
 Adapter[] cards=new Adapter[0];
 int generation;
 bool discover=true;
 void HardwareChanged(){
  generation++;discover=true;nextSample=0;
 }
 void PowerChanged(object sender,PowerModeChangedEventArgs e){
  if(closed||!IsHandleCreated||e.Mode==PowerModes.Suspend)return;
  BeginInvoke(new Action(HardwareChanged));
 }
 void GpuMenu(){
  while(gpuMenu.DropDownItems.Count>0){
   var item=gpuMenu.DropDownItems[0];gpuMenu.DropDownItems.RemoveAt(0);item.Dispose();
  }
  string saved=settings["adapter"];
  var chosen=Adapter.Choose(cards,saved);
  var automatic=new ToolStripMenuItem("自动 · 跟随显示输出"+(chosen!=null&&chosen.Id!=saved?"  (GPU "+chosen.Index+")":"")){Checked=chosen==null||chosen.Id!=saved};
  automatic.Click+=(s,e)=>Change("adapter","auto");
  gpuMenu.DropDownItems.Add(automatic);
  var sorted=new List<Adapter>(cards);sorted.Sort((a,b)=>a.Index.CompareTo(b.Index));
  foreach(var a in sorted){
   string id=a.Id;
   var item=new ToolStripMenuItem("GPU "+a.Index+"  ·  "+a.Name.Replace("&","&&")){Checked=saved==id};
   item.Click+=(s,e)=>Change("adapter",id);
   gpuMenu.DropDownItems.Add(item);
  }
  if(cards.Length==0)gpuMenu.DropDownItems.Add(new ToolStripMenuItem("暂无可用显卡"){Enabled=false});
  gpuMenu.DropDownItems.Add("重新检测",null,(s,e)=>{HardwareChanged();Change("adapter",saved);});
 }
 async void Sample(){
  if(sampling||closed||settings["stats"]!="real")return;
  sampling=true;nextSample=time.ElapsedMilliseconds+2000;
  try{
   string id=settings["adapter"];
   bool refresh=discover;discover=false;
   int expected=generation;
   string data=await Task.Run(()=>MonitorPreview.Get(id,refresh));
   if(closed||expected!=generation||paused||sleep||settings["stats"]!="real")return;
   cards=MonitorPreview.Cards;
   web.PostWebMessageAsJson("{\"metrics\":"+data+"}");
  }catch(Exception e){Log(e.Message);}finally{sampling=false;}
 }
 void Pointer(object sender,EventArgs e){
  Point p=Cursor.Position;
  long now=time.ElapsedMilliseconds;
  if(lastPoint==p){
   if(now-lastMotion>1100&&cursor.Interval<75)cursor.Interval=75;
   return;
  }
  lastPoint=p;lastMotion=now;
  bool visible=Screen.PrimaryScreen.Bounds.Contains(p)&&Desktop.OverDesktop(p);
  int period=visible?16:120;if(cursor.Interval!=period)cursor.Interval=period;
  if(visible)Send(new{move=new[]{p.X,p.Y}});
  else if(visibleCursor)Send(new{leave=true});
  visibleCursor=visible;
 }
 void TogglePause(){paused=!paused;lastPoint=new Point(-1,-1);Send(new{pause=paused});UpdateState();}
 void Change(string key,string value){
  if(key=="adapter"){generation++;settings["stats"]="real";Send(new{resetGpu=true});}
  settings[key]=value;File.WriteAllText(pref,json.Serialize(settings));Configure();
  if(key=="adapter"&&started&&!sleep&&!paused)Sample();
 }
 void Options(string title,string key,params string[] values){
  var parent=new ToolStripMenuItem(title);menu.Items.Add(parent);
  for(int i=0;i<values.Length;i+=2){
   string v=values[i];var item=new ToolStripMenuItem(values[i+1]);parent.DropDownItems.Add(item);
   item.Click+=(s,e)=>Change(key,v);
   parent.DropDownOpening+=(s,e)=>item.Checked=settings[key]==v;
  }
 }
 void Toggle(string title,string key){
  var item=new ToolStripMenuItem(title);menu.Items.Add(item);
  menu.Opening+=(s,e)=>item.Checked=settings[key]=="1";
  item.Click+=(s,e)=>Change(key,settings[key]=="1"?"0":"1");
 }
 void SetupMenu(){
  menu.ShowImageMargin=true;
  var title=new ToolStripMenuItem("Kali Alive"){Enabled=false};menu.Items.Add(title);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(enter);enter.Click+=(s,e)=>EnterScene();enter.Text="进入工作区";
  menu.Items.Add(pause);pause.Click+=(s,e)=>TogglePause();
  var replay=menu.Items.Add("重播开场",null,(s,e)=>{if(paused)TogglePause();Send(new{start="play"});});
  var tour=menu.Items.Add("彩蛋巡演",null,(s,e)=>{if(paused)TogglePause();Send(new{tour=true});});
  menu.Items.Add(new ToolStripSeparator());
  Options("帧率上限","cap","60","60 FPS","120","120 FPS","240","240 FPS");
  Options("渲染策略","mode","auto","自适应","sync","固定上限","eco","节能");
  Options("状态栏","stats","real","负载 / 状态监视","art","原图","sim","模拟负载 · DEMO");
  menu.Items.Add(gpuMenu);gpuMenu.DropDownItems.Add("自动");gpuMenu.DropDownOpening+=(s,e)=>GpuMenu();
  if(Sensors.Cpu.Length>0)menu.Items.Insert(1,new ToolStripMenuItem(Sensors.Cpu){Enabled=false});
  Toggle("鼠标交互与字符替换","interact");Toggle("OLED 微移与闲置降亮","oled");
  Toggle("短暂故障效果","glitch");Toggle("显示场景更新频率","fps");
  Toggle("全屏或最大化时暂停","autoPause");
  menu.Items.Add(new ToolStripSeparator());
  Toggle("启动时等待任意键","wait");menu.Items.Add(launch);
  launch.Click+=(s,e)=>{try{Startup.Set(!launch.Checked);}catch(Exception err){MessageBox.Show(err.Message,"Kali Alive");}};
  menu.Opening+=(s,e)=>{
   title.Text="Kali Alive   /   "+State;enter.Visible=waiting;pause.Visible=replay.Visible=tour.Visible=!waiting;
   pause.Enabled=replay.Enabled=tour.Enabled=docked;pause.Text=paused?"继续播放":"暂停动画";
   launch.Checked=Startup.State()!="off";
  };
  menu.Items.Add("退出并恢复原壁纸",null,(s,e)=>Close());
 }
 async Task Snap(string name){
  using(var f=File.Create(Path.Combine(home,name+".png")))await web.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
 }
 async void Verify(){
  try{
   await Task.Delay(1200);if(closed)return;
   using(var b=new Bitmap(Width,Height)){DrawToBitmap(b,ClientRectangle);b.Save(Path.Combine(home,"gate.png"));}
   Log("gate ok, menu entries="+menu.Items.Count+" startup="+Startup.State());
   Message m=Message.Create(Handle,256,(IntPtr)65,IntPtr.Zero);WndProc(ref m);
   await Task.Delay(1150);await Snap("command");Send(new{inspect=true});
   await Task.Delay(8150);
   Send(new{inspect=true});await Snap("scene");Send(new{move=new[]{2360,472}});await Task.Delay(230);await Snap("hover");Log(Desktop.Layout(Handle));
   TogglePause();await Task.Delay(550);Send(new{inspect=true});await Task.Delay(550);Send(new{inspect=true});TogglePause();
   await Task.Delay(500);Send(new{inspect=true});await Task.Delay(300);
   foreach(string f in new[]{"60","240","120"}){
    Send(new{settings=new{cap=f}});await Task.Delay(1050);Send(new{inspect=true});
   }
   await Task.Delay(200);Log("verified");
  }catch(Exception e){Log(e.ToString());}
  if(!closed)Close();
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  closed=true;heart.Stop();cursor.Stop();blink.Stop();
  SystemEvents.PowerModeChanged-=PowerChanged;
  SystemEvents.SessionSwitch-=Session;SystemEvents.DisplaySettingsChanged-=DisplayChanged;
  tray.Visible=false;tray.Dispose();menu.Dispose();
  if(controller!=null)controller.Close();
  if(!sampling)MonitorPreview.Release();
  Log("exit");base.OnFormClosing(e);
 }
}

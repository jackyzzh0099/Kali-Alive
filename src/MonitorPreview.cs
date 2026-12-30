using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Collections.Generic;
class MonitorPreview {
 [StructLayout(LayoutKind.Sequential)] struct Power { public byte AC,Flags,Percent,Saver;public uint Life,Full; }
 [StructLayout(LayoutKind.Sequential)] struct Mem { public uint Len,Load;public ulong Total,Available,P1,P2,V1,V2,Ext; }
 [StructLayout(LayoutKind.Sequential)] struct Util { public uint Gpu,Memory; }
 [StructLayout(LayoutKind.Sequential)] struct VRAM { public ulong Total,Free,Used; }
 [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong Idle,out ulong Kernel,out ulong User);
 [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power info);
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
 [DllImport("kernel32.dll")] static extern ulong GetTickCount64();
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadLibraryW(string path);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlInit_v2();
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlShutdown();
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetHandleByPciBusId_v2(string bus,out IntPtr dev);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetUtilizationRates(IntPtr dev,out Util usage);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetMemoryInfo(IntPtr dev,out VRAM mem);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetTemperature(IntPtr dev,uint sensor,out uint degrees);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetPowerUsage(IntPtr dev,out uint milliwatts);
 static ulong total,idle,when;
 static long received,sent;
 static IntPtr device;
 static bool nv;
 static Dictionary<string,long[]> last=new Dictionary<string,long[]>();
 static void InitGPU(string bus){
  try {
   if((module=LoadLibraryW(Path.Combine(Environment.SystemDirectory,"nvml.dll")))!=IntPtr.Zero&&nvmlInit_v2()==0){
    nv=true;
    if(nvmlDeviceGetHandleByPciBusId_v2(bus,out device)!=0)device=IntPtr.Zero;
   }
  }catch{device=IntPtr.Zero;}
 }
 // One long-lived PDH query. Package already contains PP0 and PP1.
 [StructLayout(LayoutKind.Explicit)] struct Reading {
  [FieldOffset(0)] public uint Status;
  [FieldOffset(8)] public double Milliwatts;
 }
 [DllImport("pdh.dll")] static extern uint PdhOpenQueryW(IntPtr src,IntPtr user,out IntPtr query);
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr query,string path,IntPtr user,out IntPtr counter);
 [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
 [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint format,IntPtr type,out Reading value);
 [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);
 static IntPtr query,package,dram;
 static ulong retry;
 static double ReadW(IntPtr counter){
  Reading s;
  if(counter!=IntPtr.Zero&&PdhGetFormattedCounterValue(counter,0x200,IntPtr.Zero,out s)==0&&s.Status<=1&&s.Milliwatts>0&&s.Milliwatts<1000000)
   return s.Milliwatts/1000;
  return double.NaN;
 }
 static void CloseEnergy(){
  if(query!=IntPtr.Zero)PdhCloseQuery(query);
  query=package=dram=IntPtr.Zero;
 }
 static void Energy(ulong now,out double cpu,out double memory){
  cpu=memory=double.NaN;
  if(now<retry)return;
  if(query==IntPtr.Zero){
   retry=now+60000;
   if(PdhOpenQueryW(IntPtr.Zero,IntPtr.Zero,out query)!=0)return;
   if(PdhAddEnglishCounterW(query,@"\Energy Meter(RAPL_Package0_PKG)\Power",IntPtr.Zero,out package)!=0){
    CloseEnergy();return;
   }
   if(PdhAddEnglishCounterW(query,@"\Energy Meter(RAPL_Package0_DRAM)\Power",IntPtr.Zero,out dram)!=0)dram=IntPtr.Zero;
   retry=0;
  }
  if(PdhCollectQueryData(query)!=0){CloseEnergy();retry=now+30000;return;}
  cpu=ReadW(package);memory=ReadW(dram);
 }
 // SYSTEM_BATTERY_STATE.Rate is a signed mW value. Only accept an
 // unambiguous, current discharge; never substitute an AC estimate on DC.
 [StructLayout(LayoutKind.Sequential)] internal struct Battery {
  public byte Online,Present,Charging,Discharging;
  public uint Reserved,MaxCapacity,RemainingCapacity;
  public int Rate;
  public uint Time,Alert1,Alert2;
 }
 [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int level,IntPtr input,uint len,out Battery state,uint size);
 internal static double Discharge(Battery b){
  return b.Online==0&&b.Present!=0&&b.Charging==0&&b.Discharging!=0&&b.Rate < -1&&b.Rate > -1000000
   ? -b.Rate/1000.0 : double.NaN;
 }
 internal static double SystemWatts(string ac,double packageW,double dramW,double boardW,Battery b){
  if(ac=="false")return Discharge(b);
  if(ac!="true"||!(packageW>0)||!(boardW>=0))return double.NaN;
  // Approximate platform allowance, not a wall meter: panel, SSD, fans,
  // networking and other platform loads 10 W, CPU/memory regulators 6%.
  // Exclude battery charging and AC adapter loss; GPU is already board power.
  return 10.0+(packageW+(dramW>0?dramW:0))*1.06+boardW;
 }
 internal static double BoardForSystem(int count,int discrete,double board){
  if(count==0||discrete>1)return double.NaN;
  return discrete==0?0:board;
 }
 static string Watts(double w){
  return w>=0&&w<1000?w.ToString("0.0",CultureInfo.InvariantCulture):"null";
 }
 static ulong nextThermal;
 static string CpuTemp(ulong now){
  if(now<nextThermal)return "null";
  try{int c=AsusCpu.Read();if(c>=1&&c<=125)return c.ToString(CultureInfo.InvariantCulture);}catch{}
  nextThermal=now+60000;return "null";
 }
 // ASUS temperature query only. No device control settings are changed.
 static class AsusCpu{
 [DllImport("kernel32.dll", CharSet=CharSet.Unicode,SetLastError=true)]
 static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string n,uint access,uint sharing,IntPtr sa,int how,int flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h,uint command,uint[] input,int n,[Out] uint[] output,int size,out int returned,IntPtr overlapped);
 public static int Read(){
  using(var h=CreateFile(@"\\.\ATKACPI",0x80000000,3,IntPtr.Zero,3,128,IntPtr.Zero)){
   if(h.IsInvalid)return -Marshal.GetLastWin32Error();
   var data=new uint[4];int n;
   if(!DeviceIoControl(h,0x22240c,new uint[]{0x53545344,8,0x120094,0},16,data,16,out n,IntPtr.Zero))return -Marshal.GetLastWin32Error();
   return n>=4?(int)data[0]-65536:-1;
  }
 }
}
 static bool noGpu=false;
 static IntPtr module;
 static string bound;
 static ulong nextGpu;
 static int failures;
 [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr h);
 static void CloseGPU(){
  device=IntPtr.Zero;
  if(nv){nv=false;try{nvmlShutdown();}catch{}}
  if(module!=IntPtr.Zero){FreeLibrary(module);module=IntPtr.Zero;}
 }
 static void ResetGpu(){
  CloseGPU();nextGpu=0;failures=0;bound=null;
 }
 static void GpuFailed(ulong now){
  CloseGPU();
  failures=Math.Min(failures+1,5);
  nextGpu=now+(ulong)(2000<<(failures-1));
 }
 internal static Adapter NvidiaFor(Adapter[] cards,Adapter selected,string ac,bool needBoard){
  if(selected!=null&&selected.Vendor==0x10de&&(ac=="true"||selected.Attached))return selected;
  if(ac=="true"&&needBoard)foreach(var a in cards)if(a.Vendor==0x10de&&!a.Unified&&a.Attached)return a;
  return null;
 }
 static bool PrepareGpu(Adapter a,ulong now){
  if(a==null||a.Bus==null){ResetGpu();return false;}
  if(bound!=a.Id){ResetGpu();bound=a.Id;}
  if(device!=IntPtr.Zero)return true;
  if(now<nextGpu)return false;
  InitGPU(a.Bus);
  if(device!=IntPtr.Zero)return true;
  GpuFailed(now);return false;
 }
 public static void Release(){
  CloseEnergy();ResetGpu();GpuCounters.Release();total=idle=0;
 }
 static Adapter[] adapters=new Adapter[0];
 static Adapter selected;
 static ulong refreshAt;
 public static string Get(string id,bool refresh){
  ulong now=GetTickCount64();
  if(refresh||now>=refreshAt){
   Release();
   adapters=noGpu?new Adapter[0]:Adapter.Detect();
   refreshAt=now+(adapters.Length>0?300000UL:30000UL);
  }
  selected=Adapter.Choose(adapters,id);
  return Sample();
 }
 public static Adapter[] Cards {get{return adapters;}}
 internal static string BatteryPercent(byte flags,byte percent){
  return flags!=255&&(flags&128)==0&&percent<=100?percent.ToString():"null";
 }
 static string Sample(){
  ulong i,k,u,now=GetTickCount64();
  string cpu="null",gpu="null",ram="null",bat="null",ac="null",down="null",up="null";
  if(GetSystemTimes(out i,out k,out u)){
   if(total>0&&k+u>total&&i>=idle)cpu=Math.Max(0,Math.Round(100-100.0*(i-idle)/(k+u-total))).ToString();
   total=k+u;idle=i;
  }
  Mem m=new Mem();m.Len=(uint)Marshal.SizeOf(m);
  if(GlobalMemoryStatusEx(ref m)&&m.Load<=100)ram=m.Load.ToString();
  bool mainsOnly=false;
  Power p;if(GetSystemPowerStatus(out p)){
   if(p.AC!=255)ac=p.AC==1?"true":"false";
   mainsOnly=p.Flags!=255&&(p.Flags&128)!=0;
   bat=BatteryPercent(p.Flags,p.Percent);
  }
  double cpuW=double.NaN,dramW=double.NaN;
  try{Energy(now,out cpuW,out dramW);}catch{CloseEnergy();retry=now+60000;}
  string cpuTemp=Sensors.Asus?CpuTemp(now):"null";
  Battery b=new Battery();
  if(ac=="false"&&CallNtPowerInformation(5,IntPtr.Zero,0,out b,32)!=0)b=new Battery();
  var card=selected;
  int discrete=0,intelGraphics=0;
  foreach(var a in adapters){
   if(!a.Unified)discrete++;
   else if(a.Vendor==0x8086)intelGraphics++;
  }
  bool gt=card!=null&&card.Unified&&card.Vendor==0x8086&&Sensors.Intel&&intelGraphics==1;
  string temp="null",shared="null",vram="null";
  double gpuW=double.NaN;
  // Only bind NVML to the chosen PCI function. Never assume NVML index 0.
  var target=NvidiaFor(adapters,card,ac,discrete==1&&cpuW>0);
  double board=double.NaN;
  if(PrepareGpu(target,now))try{
   Util ur;VRAM v;uint value;
   bool read=false;
   if(target==card){
    try{if(nvmlDeviceGetUtilizationRates(device,out ur)==0&&ur.Gpu<=100){gpu=ur.Gpu.ToString();read=true;}}catch(EntryPointNotFoundException){}
    try{if(nvmlDeviceGetMemoryInfo(device,out v)==0&&v.Total>0&&v.Used<=v.Total){vram=Math.Round(100.0*v.Used/v.Total).ToString();read=true;}}catch(EntryPointNotFoundException){}
    try{if(nvmlDeviceGetTemperature(device,0,out value)==0&&value>0&&value<=135){temp=value.ToString();read=true;}}catch(EntryPointNotFoundException){}
   }
   try{if(nvmlDeviceGetPowerUsage(device,out value)==0&&value>0&&value<1000000){
    board=value/1000.0;read=true;
    if(target==card)gpuW=board;
   }}catch(EntryPointNotFoundException){}
   if(read)failures=0;else GpuFailed(now);
  }catch{GpuFailed(now);}
  if(card!=null&&(card.Unified||gpu=="null"||vram=="null")){
   string load,mem;double domain;
   GpuCounters.Read(card,gt,now,out load,out shared,out mem,out domain);
   if(gpu=="null")gpu=load;
   if(vram=="null"&&!card.Unified)vram=mem;
   if(gt)gpuW=domain;
  }else GpuCounters.Release();
  if(card!=null&&temp=="null"&&(ac=="true"||card.Attached||card.Unified)){
   double c=card.Temperature();if(c>0)temp=c.ToString(CultureInfo.InvariantCulture);
  }
  Sensors.Supplement(now,adapters,card,ref cpuW,ref cpuTemp,ref gpuW,ref temp);
  if(card!=null&&!card.Unified)board=gpuW;
  // Missing discrete boards cannot safely be treated as zero. Integrated
  // graphics are already in the CPU package. This is an AC estimate only.
  board=BoardForSystem(adapters.Length,discrete,board);
  string sysW=Watts(SystemWatts(ac,cpuW,dramW,board,b));
  string watts=gt&&gpuW>=0?gpuW.ToString("0.00",CultureInfo.InvariantCulture):Watts(gpuW);
  bool network=false;
  try{
   long rx=0,tx=0;
   var current=new Dictionary<string,long[]>();
   foreach(var a in NetworkInterface.GetAllNetworkInterfaces()){
    if(a.OperationalStatus!=OperationalStatus.Up||a.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
    try{
     var stat=a.GetIPStatistics();long[] prev;
     if(last.TryGetValue(a.Id,out prev)){rx+=Math.Max(0,stat.BytesReceived-prev[0]);tx+=Math.Max(0,stat.BytesSent-prev[1]);}
     current[a.Id]=new long[]{stat.BytesReceived,stat.BytesSent};
    }catch(NetworkInformationException){}
   }
   if(current.Count>0&&last.Count>0&&when>0&&now>when){
    down=(rx*1000/(long)(now-when)).ToString();up=(tx*1000/(long)(now-when)).ToString();
    received+=rx;sent+=tx;
   }
   network=current.Count>0;last=current;when=now;
  }catch{}
  return "{\"mainsOnly\":"+(mainsOnly?"true":"false")+",\"unified\":"+(card!=null&&card.Unified?"true":"false")+",\"gt\":"+(gt?"true":"false")+",\"gpuIndex\":"+(card==null?"null":card.Index.ToString())+",\"sharedMiB\":"+shared+",\"cpuTemp\":"+cpuTemp+",\"cpuWatts\":"+Watts(cpuW)+",\"sysWatts\":"+sysW+",\"cpu\":"+cpu+",\"gpu\":"+gpu+",\"temp\":"+temp+",\"watts\":"+watts+",\"vram\":"+vram+",\"ram\":"+ram+",\"bat\":"+bat+",\"ac\":"+ac+",\"uptime\":"+(now/1000)+",\"down\":"+down+",\"up\":"+up+",\"rx\":"+(network?received.ToString():"null")+",\"tx\":"+(network?sent.ToString():"null")+"}";
 }
 static void Send(Stream stream,string type,long length){
  byte[] header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: "+type+"; charset=utf-8\r\nContent-Length: "+length+"\r\nCache-Control: no-store\r\nConnection: close\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'none'; img-src data: blob:; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'\r\n\r\n");stream.Write(header,0,header.Length);
 }
 static void Main(string[] args){
  Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Kali Alive.html");
  if(!File.Exists(path)){Console.WriteLine("Keep Kali Alive.html next to this launcher.");Console.ReadLine();return;}
  bool test=Array.IndexOf(args,"--test")>=0;
  var server=new TcpListener(IPAddress.Loopback,0);server.Start(4);
  var host="127.0.0.1:"+((IPEndPoint)server.LocalEndpoint).Port;
  var key="/"+Guid.NewGuid().ToString("N")+"/";var url="http://"+host+key;
  Console.WriteLine(url);
  Console.WriteLine("KALI ALIVE  /  Local preview. Close this window to stop monitoring.");
  noGpu=Array.IndexOf(args,"--no-gpu")>=0;
  Get("auto",true);
  if(!test)Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
  var lastHit=DateTime.UtcNow;
  try{
   while((DateTime.UtcNow-lastHit).TotalSeconds<(test?55:900)){
    var request=server.AcceptTcpClientAsync();if(!request.Wait(test?55000:900000))break;
    using(var c=request.Result)try{
      c.ReceiveTimeout=2000;c.SendTimeout=5000;
      using(var stream=c.GetStream()){
       var b=new byte[8192];int n=0;string header="";
       do{int num=stream.Read(b,n,b.Length-n);if(num==0)break;n+=num;header=Encoding.ASCII.GetString(b,0,n);}while(n<b.Length&&!header.Contains("\r\n\r\n"));
       if(!header.Contains("\r\n\r\n")||header.IndexOf("\r\nHost: "+host+"\r\n",StringComparison.OrdinalIgnoreCase)<0)continue;
       var line=header.Split('\r')[0];
       if(line=="GET "+key+" HTTP/1.1"){
        using(var f=File.OpenRead(path)){Send(stream,"text/html",f.Length);f.CopyTo(stream);}
       }else if(line=="GET "+key+"metrics HTTP/1.1"){
        var bytes=Encoding.ASCII.GetBytes(Get("auto",false));Send(stream,"application/json",bytes.Length);stream.Write(bytes,0,bytes.Length);
       }else continue;
       lastHit=DateTime.UtcNow;
      }
    }catch(IOException){}catch(SocketException){}
   }
  }finally{server.Stop();Release();}
 }
}


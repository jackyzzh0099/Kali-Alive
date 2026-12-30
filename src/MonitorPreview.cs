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
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetHandleByIndex_v2(uint idx,out IntPtr dev);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetUtilizationRates(IntPtr dev,out Util usage);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetMemoryInfo(IntPtr dev,out VRAM mem);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetTemperature(IntPtr dev,uint sensor,out uint degrees);
 [DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)] static extern int nvmlDeviceGetPowerUsage(IntPtr dev,out uint milliwatts);
 static ulong total,idle,when;
 static long received,sent;
 static IntPtr device;
 static bool nv;
 static Dictionary<string,long[]> last=new Dictionary<string,long[]>();
 static void InitGPU(){
  try {
   if(LoadLibraryW(Path.Combine(Environment.SystemDirectory,"nvml.dll"))!=IntPtr.Zero&&nvmlInit_v2()==0){
    nv=true;if(nvmlDeviceGetHandleByIndex_v2(0,out device)!=0)device=IntPtr.Zero;
   }
  }catch{device=IntPtr.Zero;}
 }
 static string Sample(){
  ulong i,k,u,now=GetTickCount64(); string cpu="null",gpu="null",vram="null",ram="null",bat="null",ac="null",down="null",up="null";
  if(GetSystemTimes(out i,out k,out u)){
   if(total>0&&k+u>total)cpu=Math.Max(0,Math.Round(100-100.0*(i-idle)/(k+u-total))).ToString();
   total=k+u;idle=i;
  }
  Mem m=new Mem();m.Len=(uint)Marshal.SizeOf(m);if(GlobalMemoryStatusEx(ref m))ram=m.Load.ToString();
  Power p;if(GetSystemPowerStatus(out p)){if(p.AC!=255)ac=p.AC==1?"true":"false";if(p.Percent<=100)bat=p.Percent.ToString();}
  string temp="null",watts="null";
  if(device!=IntPtr.Zero&&ac=="true")try{
   Util ur;VRAM v;
   if(nvmlDeviceGetUtilizationRates(device,out ur)==0)gpu=ur.Gpu.ToString();
   if(nvmlDeviceGetMemoryInfo(device,out v)==0&&v.Total!=0)vram=Math.Round(100.0*v.Used/v.Total).ToString();
   uint value;
   try{if(nvmlDeviceGetTemperature(device,0,out value)==0)temp=value.ToString();}catch(EntryPointNotFoundException){}
   try{if(nvmlDeviceGetPowerUsage(device,out value)==0)watts=Math.Round(value/1000.0).ToString();}catch(EntryPointNotFoundException){}
  }catch{device=IntPtr.Zero;}
  try{
   long rx=0,tx=0;
   var current=new Dictionary<string,long[]>();
   foreach(var a in NetworkInterface.GetAllNetworkInterfaces()){
    if(a.OperationalStatus!=OperationalStatus.Up||a.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
    var stat=a.GetIPv4Statistics();long[] prev;
    if(last.TryGetValue(a.Id,out prev)){rx+=Math.Max(0,stat.BytesReceived-prev[0]);tx+=Math.Max(0,stat.BytesSent-prev[1]);}
    current[a.Id]=new long[]{stat.BytesReceived,stat.BytesSent};
   }
   if(when>0&&now>when){
    down=(rx*1000/(long)(now-when)).ToString();up=(tx*1000/(long)(now-when)).ToString();
    received+=rx;sent+=tx;
   }
   last=current;
  }catch{}
  when=now;
  return "{\"cpu\":"+cpu+",\"gpu\":"+gpu+",\"temp\":"+temp+",\"watts\":"+watts+",\"vram\":"+vram+",\"ram\":"+ram+",\"bat\":"+bat+",\"ac\":"+ac+",\"uptime\":"+(now/1000)+",\"down\":"+down+",\"up\":"+up+",\"rx\":"+received+",\"tx\":"+sent+"}";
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
  Power power;if(GetSystemPowerStatus(out power)&&power.AC==1&&Array.IndexOf(args,"--no-gpu")<0)InitGPU();
  Sample();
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
        var bytes=Encoding.ASCII.GetBytes(Sample());Send(stream,"application/json",bytes.Length);stream.Write(bytes,0,bytes.Length);
       }else continue;
       lastHit=DateTime.UtcNow;
      }
    }catch(IOException){}catch(SocketException){}
   }
  }finally{server.Stop();if(nv)nvmlShutdown();}
 }
}


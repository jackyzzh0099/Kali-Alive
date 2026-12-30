using System;
using System.Diagnostics;
using System.Management;
using Microsoft.Win32;

internal static class Sensors {
 static string Value(string path,string key){
  try{return Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\"+path,key,"")).Trim();}
  catch{return "";}
 }
 public static readonly string Cpu=Value(@"CentralProcessor\0","ProcessorNameString");
 public static readonly bool Intel=Value(@"CentralProcessor\0","VendorIdentifier")=="GenuineIntel";
 public static readonly bool Asus=Value("BIOS","SystemManufacturer").StartsWith("ASUS",StringComparison.OrdinalIgnoreCase);
 static ulong nextProbe;
 static bool provider;
 // Read an existing local provider only. Never install, elevate or start it.
 public static void Supplement(ulong now,Adapter[] cards,Adapter card,ref double package,ref string cpuTemp,ref double watts,ref string temp){
  if(package>0&&cpuTemp!="null"&&watts>=0&&temp!="null")return;
  try{
   if(now>=nextProbe){
    nextProbe=now+60000;
    var ps=Process.GetProcessesByName("LibreHardwareMonitor");
    provider=ps.Length!=0;
    foreach(var p in ps)p.Dispose();
   }
   if(!provider)return;
   string gpu=null;
   if(card!=null){
    int count=0;foreach(var other in cards)if(other.Vendor==card.Vendor)count++;
    if(count==1)gpu=card.Vendor==0x1002?"/gpu-amd/0":card.Vendor==0x10de?"/gpu-nvidia/0":null;
   }
   var opts=new EnumerationOptions{Timeout=TimeSpan.FromMilliseconds(700),Rewindable=false};
   using(var q=new ManagementObjectSearcher(new ManagementScope(@"\\.\root\LibreHardwareMonitor"),
     new ObjectQuery("SELECT Parent,Name,SensorType,Value FROM Sensor WHERE SensorType='Power' OR SensorType='Temperature'"),opts))
   using(var rows=q.Get()){
    foreach(ManagementBaseObject row in rows)using(row){
     if(row["Value"]==null)continue;
     string parent=row["Parent"] as string,name=row["Name"] as string;
     bool power=(string)row["SensorType"]=="Power";
     double v=Convert.ToDouble(row["Value"]);
     if(!(v>0&&v<(power?1000:135)))continue;
     string deg=Math.Round(v).ToString(System.Globalization.CultureInfo.InvariantCulture);
     if(parent=="/amdcpu/0"||parent=="/intelcpu/0"){
      if(power&&name=="CPU Package"&&double.IsNaN(package))package=v;
      if(!power&&(name=="CPU Package"||name=="Core (Tctl/Tdie)"||name=="Core (Tdie)")&&cpuTemp=="null")cpuTemp=deg;
     }
     if(gpu!=null&&parent==gpu){
      if(power&&(name=="GPU Board Power"||name=="GPU Package")&&double.IsNaN(watts))watts=v;
      if(!power&&name=="GPU Core"&&temp=="null")temp=deg;
     }
    }
   }
  }catch{provider=false;nextProbe=now+60000;}
 }
}

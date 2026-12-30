using System;
using System.Runtime.InteropServices;
using System.Globalization;

static class GpuCounters {
 [DllImport("pdh.dll")] static extern uint PdhOpenQueryW(IntPtr source,IntPtr user,out IntPtr handle);
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr handle,string path,IntPtr user,out IntPtr counter);
 [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr handle);
 [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter,uint format,IntPtr type,out Value value);
 [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterArrayW(IntPtr counter,uint fmt,ref uint bytes,out uint count,IntPtr buffer);
 [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr handle);
 [StructLayout(LayoutKind.Explicit)] struct Value {
  [FieldOffset(0)] public uint Status;
  [FieldOffset(8)] public double Number;
 }
 const uint AsDouble=0x200;
 static IntPtr query,engines,shared,dedicated,pp1,buffer;
 static uint capacity;
 static string luid;
 static readonly double[] activity=new double[256];
 static ulong retryAt;
 static int missed;
 static bool Open(Adapter card,bool gt){
  luid=card.Instance;
  if(PdhOpenQueryW(IntPtr.Zero,IntPtr.Zero,out query)!=0)return false;
  if(PdhAddEnglishCounterW(query,@"\GPU Engine(*)\Utilization Percentage",IntPtr.Zero,out engines)!=0)engines=IntPtr.Zero;
  if(PdhAddEnglishCounterW(query,@"\GPU Adapter Memory("+luid+@")\Shared Usage",IntPtr.Zero,out shared)!=0)shared=IntPtr.Zero;
  if(PdhAddEnglishCounterW(query,@"\GPU Adapter Memory("+luid+@")\Dedicated Usage",IntPtr.Zero,out dedicated)!=0)dedicated=IntPtr.Zero;
  if(gt&&PdhAddEnglishCounterW(query,@"\Energy Meter(RAPL_Package0_PP1)\Power",IntPtr.Zero,out pp1)!=0)pp1=IntPtr.Zero;
  return true;
 }
 public static void Release(){
  if(query!=IntPtr.Zero)PdhCloseQuery(query);
  if(buffer!=IntPtr.Zero)Marshal.FreeHGlobal(buffer);
  capacity=0;query=engines=shared=dedicated=pp1=buffer=IntPtr.Zero;
  missed=0;luid=null;retryAt=0;
 }
 static double Gauge(IntPtr c){
  Value v;
  return c!=IntPtr.Zero&&PdhGetFormattedCounterValue(c,AsDouble,IntPtr.Zero,out v)==0&&v.Status<=1?v.Number:double.NaN;
 }
 // PDH names start with pid_<id>_luid_... . Avoid creating managed strings
 // for the many process/engine pairs belonging to other adapters.
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
 static extern int CompareStringOrdinal(IntPtr a,int alen,string b,int blen,bool ignoreCase);
 static double Busy(){
  if(engines==IntPtr.Zero)return double.NaN;
  uint n,bytes=capacity;
  uint rc=PdhGetFormattedCounterArrayW(engines,AsDouble,ref bytes,out n,buffer);
  if(rc==0x800007D2 && bytes>0 && bytes<16777216){
   uint size=bytes+16384;
   IntPtr allocation=Marshal.AllocHGlobal((int)size);
   if(buffer!=IntPtr.Zero)Marshal.FreeHGlobal(buffer);
   buffer=allocation;capacity=size;
   rc=PdhGetFormattedCounterArrayW(engines,AsDouble,ref size,out n,buffer);
  }
  if(rc!=0||n>capacity/24)return double.NaN;
  Array.Clear(activity,0,activity.Length);
  double peak=-1;
  for(int i=0;i<n;i++){
   int offset=i*24;
   if((uint)Marshal.ReadInt32(buffer,offset+8)>1)continue;
   var ptr=Marshal.ReadIntPtr(buffer,offset);
   if(ptr==IntPtr.Zero)continue;
   int p=0,chars=(int)Math.Min(128,(buffer.ToInt64()+capacity-ptr.ToInt64())/2);
   while(p<chars&&Marshal.ReadInt16(ptr,p*2)!='l'&&Marshal.ReadInt16(ptr,p*2)!=0)p++;
   if(p+luid.Length+5>=chars||CompareStringOrdinal(IntPtr.Add(ptr,p*2),luid.Length,luid,luid.Length,true)!=2)continue;
   p+=luid.Length;
   if(CompareStringOrdinal(IntPtr.Add(ptr,p*2),5,"_eng_",5,true)!=2)continue;
   int j=p+5,engine=0;
   while(j<chars&&engine<256){
    int digit=Marshal.ReadInt16(ptr,j*2)-'0';if(digit<0||digit>9)break;
    engine=engine*10+digit;j++;
   }
   if(j==p+5||engine>=activity.Length)continue;
   double v=BitConverter.Int64BitsToDouble(Marshal.ReadInt64(buffer,offset+16));
   if(v>=0)peak=Math.Max(peak,activity[engine]+=v);
  }
  return peak<0?double.NaN:Math.Min(100,peak);
 }
 public static void Read(Adapter card,bool gt,ulong now,out string load,out string sharedMiB,out string vram,out double watts){
  load=sharedMiB=vram="null";watts=double.NaN;
  if(card==null)return;
  if(luid!=null&&card.Instance!=luid)Release();
  if(now<retryAt)return;
  try{
   if(query==IntPtr.Zero&&!Open(card,gt))throw new InvalidOperationException();
   if(PdhCollectQueryData(query)!=0)throw new InvalidOperationException();
   double mem=Gauge(shared),usage=Gauge(dedicated),power=Gauge(pp1),busy=Busy();
   if(mem>=0)sharedMiB=Math.Round(mem/1048576.0).ToString(CultureInfo.InvariantCulture);
   if(usage>=0&&card.Dedicated>0)vram=Math.Min(100,Math.Round(100*usage/card.Dedicated)).ToString(CultureInfo.InvariantCulture);
   if(power>=0&&power<200000)watts=power/1000;
   if(busy>=0)load=Math.Round(busy).ToString(CultureInfo.InvariantCulture);
   if(mem>=0||usage>=0||busy>=0)missed=0;
   else if(++missed>=3)throw new InvalidOperationException();
  }catch{Release();retryAt=now+30000;}
 }
}

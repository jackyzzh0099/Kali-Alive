using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;

// A DXGI adapter is the unit of selection. Keep only values, never COM or kernel handles.
internal sealed class Adapter {
 public string Name,Bus,Id;
 public uint Vendor,Device,Subsys;
 public int Index;
 public long Luid;
 public ulong Dedicated;
 public bool Attached,Unified;
 public string Instance {get{return String.Format(CultureInfo.InvariantCulture,"luid_0x{0:X8}_0x{1:X8}_phys_0",(uint)(Luid>>32),(uint)Luid);}}
 public static Adapter Choose(Adapter[] all,string key){
  foreach(var a in all)if(a.Id==key)return a;
  foreach(var a in all)if(a.Attached)return a;
  return all.Length>0?all[0]:null;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Desc {
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Name;
  public uint Vendor,Device,Subsys,Revision;
  public ulong Video,System,Shared;
  public long Luid;
  public uint Flags;
 }
 [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid iid,out IntPtr factory);
 delegate int Enumerate(IntPtr self,uint index,out IntPtr item);
 delegate int Describe(IntPtr self,out Desc d);
 static T Slot<T>(IntPtr ptr,int index) where T:class{
  return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(ptr),index*IntPtr.Size),typeof(T));
 }
 [StructLayout(LayoutKind.Sequential)] struct Open {public long Luid;public uint Handle;}
 [StructLayout(LayoutKind.Sequential)] struct Info {public uint Handle,Kind;public IntPtr Data;public uint Size;}
 [DllImport("gdi32.dll")] static extern int D3DKMTOpenAdapterFromLuid(ref Open open);
 [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref Info info);
 [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint handle);
 // KMTQAITYPE_ADAPTERTYPE, ADAPTERADDRESS, ADAPTERPERFDATA (x64).
 int Query(bool discover){
  var open=new Open{Luid=Luid};
  if(D3DKMTOpenAdapterFromLuid(ref open)!=0)return 0;
  var ptr=Marshal.AllocHGlobal(64);
  try{
   var info=new Info{Handle=open.Handle,Data=ptr,Size=64,Kind=62};
   if(!discover){
    // Temperature is in tenths of a degree. Power here is % TDP, not watts.
    Marshal.WriteInt32(ptr,0);
    return D3DKMTQueryAdapterInfo(ref info)==0?Marshal.ReadInt32(ptr,56):0;
   }
   info.Size=12;info.Kind=6;
   if(D3DKMTQueryAdapterInfo(ref info)==0){
    uint bus=(uint)Marshal.ReadInt32(ptr),slot=(uint)Marshal.ReadInt32(ptr,4),fn=(uint)Marshal.ReadInt32(ptr,8);
    if(bus<256&&slot<32&&fn<8)
     Bus=String.Format(CultureInfo.InvariantCulture,"0000:{0:X2}:{1:X2}.{2}",bus,slot,fn);
   }
   info.Size=4;info.Kind=15;
   return D3DKMTQueryAdapterInfo(ref info)==0?Marshal.ReadInt32(ptr):0;
  }finally{Marshal.FreeHGlobal(ptr);D3DKMTCloseAdapter(ref open.Handle);}
 }
 public double Temperature(){
  try{int t=Query(false);if(t>0&&t<=1350)return Math.Round(t/10.0);}catch{}
  return double.NaN;
 }
 [DllImport("dxcore.dll")] static extern int DXCoreCreateAdapterFactory(ref Guid iid,out IntPtr factory);
 delegate int ByLuid(IntPtr self,ref long luid,ref Guid iid,out IntPtr adapter);
 delegate int ReadBool(IntPtr self,uint key,UIntPtr bytes,out byte value);
 static bool Integrated(long luid,bool fallback){
  IntPtr factory=IntPtr.Zero,adapter=IntPtr.Zero;
  try{
   var fid=new Guid("78ee5945-c36e-4b13-a669-005dd11c0f06");
   var aid=new Guid("f0db4c7f-fe5a-42a2-bd62-f2a6cf6fc83e");
   byte data;
   if(DXCoreCreateAdapterFactory(ref fid,out factory)==0&&
      Slot<ByLuid>(factory,4)(factory,ref luid,ref aid,out adapter)==0&&
      Slot<ReadBool>(adapter,6)(adapter,12,(UIntPtr)1,out data)==0)return data!=0;
  }catch{}finally{
   if(adapter!=IntPtr.Zero)Marshal.Release(adapter);
   if(factory!=IntPtr.Zero)Marshal.Release(factory);
  }
  return fallback;
 }
 public static Adapter[] Detect(){
  var cards=new List<Adapter>();
  IntPtr factory=IntPtr.Zero;
  try{
   var iid=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
   if(CreateDXGIFactory1(ref iid,out factory)!=0)return cards.ToArray();
   var get=Slot<Enumerate>(factory,12); // IDXGIFactory1.EnumAdapters1
   for(uint i=0;i<64;i++){
    IntPtr ptr;
    if(get(factory,i,out ptr)!=0)break;
    try{
     Desc d;
     if(Slot<Describe>(ptr,10)(ptr,out d)!=0||(d.Flags&3)!=0)continue;
     var a=new Adapter{Name=d.Name,Vendor=d.Vendor,Device=d.Device,Subsys=d.Subsys,Luid=d.Luid,Dedicated=d.Video};
     int flags=0;try{flags=a.Query(true);}catch{}
     if((flags&(4|64))!=0)continue;
     a.Unified=Integrated(d.Luid,(flags&32)!=0||((flags&16)==0&&d.Video<=256UL*1048576));
     IntPtr output;
     if(Slot<Enumerate>(ptr,7)(ptr,0,out output)==0){a.Attached=true;Marshal.Release(output);}
     cards.Add(a);
    }finally{Marshal.Release(ptr);}
   }
  }catch{}finally{if(factory!=IntPtr.Zero)Marshal.Release(factory);}
  return Order(cards);
 }
 internal static Adapter[] Order(List<Adapter> cards){
  // Keep the display adapter first for auto-selection, but number by PCI address.
  var order=new List<Adapter>(cards);
  order.Sort((a,b)=>String.CompareOrdinal(a.Bus??"~"+a.Name,b.Bus??"~"+b.Name));
  var conflicts=order.FindAll(a=>order.Exists(b=>b!=a&&b.Bus==a.Bus));
  int index=0;
  foreach(var a in order){
   a.Index=index++;
   string key=String.Format(CultureInfo.InvariantCulture,"{0:X4}-{1:X4}-{2:X8}",a.Vendor,a.Device,a.Subsys);
   if(conflicts.Contains(a))a.Bus=null;
   a.Id=key+"-"+(a.Bus??a.Luid.ToString("X16"));
  }
  return cards.ToArray();
 }
}

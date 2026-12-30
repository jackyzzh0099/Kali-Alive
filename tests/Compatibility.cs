using System;
using System.Collections.Generic;

static class Compatibility {
 static int checks;
 static void Check(bool pass,string name){
  if(!pass)throw new Exception(name);
  checks++;
 }
 static void Main(){
  var empty=new Adapter[0];
  Check(Adapter.Choose(empty,"auto")==null,"No display hardware");
  var amd=new Adapter{Bus="0000:04:00.0",Vendor=0x1002,Attached=true};
  var apu=new Adapter{Bus="0000:07:00.0",Vendor=0x1002,Unified=true};
  var nv=new Adapter{Bus="0000:02:00.0",Vendor=0x10de};
  var second=new Adapter{Bus="0000:03:00.0",Vendor=0x10de};
  var single=Adapter.Order(new List<Adapter>{amd});
  Check(Adapter.Choose(single,"auto")==amd&&amd.Index==0&&!amd.Unified,"Standalone card at index zero");
  Check(MonitorPreview.NvidiaFor(single,amd,"true",true)==null,"No NVIDIA");
  var many=Adapter.Order(new List<Adapter>{apu,amd,nv,second});
  Check(apu.Index==3&&apu.Unified,"Integrated at last slot");
  Check(Adapter.Choose(many,"auto")==amd,"Headless first");
  Check(Adapter.Choose(many,second.Id)==second,"Two identical GPUs");
  Check(Adapter.Choose(single,second.Id)==amd,"Disconnected external GPU");
  Check(MonitorPreview.NvidiaFor(many,nv,"false",false)==null,"Hybrid battery");
  nv.Attached=true;
  Check(MonitorPreview.NvidiaFor(many,nv,"false",false)==nv,"Direct output on battery");
  Check(MonitorPreview.NvidiaFor(many,apu,"false",true)==null,"No alternate GPU on battery");
  Check(MonitorPreview.NvidiaFor(many,second,"true",false)==second,"Explicit PCI selection");
  Check(MonitorPreview.BatteryPercent(128,100)=="null","No battery");
  Check(MonitorPreview.BatteryPercent(255,80)=="null","Unknown battery");
  Check(MonitorPreview.BatteryPercent(1,0)=="0","Flat battery");
  var b=new MonitorPreview.Battery{Present=1,Discharging=1,Rate=-61300};
  Check(MonitorPreview.SystemWatts("false",0,0,0,b)==61.3,"Battery rate");
  b.Rate=-1;
  Check(double.IsNaN(MonitorPreview.SystemWatts("false",12,1,40,b)),"Invalid discharge");
  b.Charging=1;b.Rate=-10000;
  Check(double.IsNaN(MonitorPreview.Discharge(b)),"Charging");
  Check(double.IsNaN(MonitorPreview.SystemWatts("true",double.NaN,2,40,b)),"Missing CPU");
  Check(double.IsNaN(MonitorPreview.SystemWatts("true",15,2,double.NaN,b)),"Missing board");
  Check(double.IsNaN(MonitorPreview.BoardForSystem(2,2,50)),"Multiple discrete boards");
  Check(double.IsNaN(MonitorPreview.BoardForSystem(0,0,0)),"No inventory");
  Check(MonitorPreview.BoardForSystem(1,0,5)==0,"No GT double counting");
  Console.WriteLine("Compatibility checks passed: "+checks);
 }
}

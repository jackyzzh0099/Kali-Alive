using System;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;
static class Startup {
 const string Name="Kali Alive";
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string Exe {get{return Application.ExecutablePath;}}
 static string Cmd {get{return "\""+Exe+"\" --login";}}
 static string User {get{return WindowsIdentity.GetCurrent().Name;}}
 static string Id {get{return Name+" - "+WindowsIdentity.GetCurrent().User.Value;}}
 static dynamic Root(){
  dynamic s=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));s.Connect();return s.GetFolder("\\");
 }
 static dynamic Owned(dynamic root){
  dynamic t;
  try{t=root.GetTask(Id);}catch(FileNotFoundException){return null;}
  if(!String.Equals(t.Definition.Actions.Item(1).Path,Exe,StringComparison.OrdinalIgnoreCase))throw new Exception("已存在其他路径的同名启动任务。");
  return t;
 }
 public static string State(){
  try{dynamic t=Owned(Root());if(t!=null&&t.Enabled)return "task";}catch{}
  return (string)Registry.GetValue("HKEY_CURRENT_USER\\"+Key,Name,null)==Cmd?"run":"off";
 }
 public static string Set(bool enable){
  bool fallback=false;
  try{
   dynamic root=Root(),t=Owned(root);
   if(!enable){if(t!=null)root.DeleteTask(Id,0);}
   else if(t!=null)t.Enabled=true;
   else{
    dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));service.Connect();
    dynamic d=service.NewTask(0);
    d.RegistrationInfo.Description="Kali Alive 动态壁纸 · 用户登录后立即启动";
    d.Principal.UserId=User; d.Principal.LogonType=3;d.Principal.RunLevel=0;
    dynamic s=d.Settings;s.DisallowStartIfOnBatteries=false;s.StopIfGoingOnBatteries=false;
    s.StartWhenAvailable=true;s.ExecutionTimeLimit="PT0S";s.MultipleInstances=2;
    dynamic trig=d.Triggers.Create(9);trig.UserId=User;trig.Enabled=true;
    dynamic a=d.Actions.Create(0);a.Path=Exe;a.Arguments="--login";a.WorkingDirectory=Path.GetDirectoryName(Exe);
    root.RegisterTaskDefinition(Id,d,2,User,null,3,null);
   }
  }catch(Exception ex){
   if(!enable&&State()!="run")throw;
   if(enable){fallback=true;Console.WriteLine(ex.Message);}
  }
  using(var key=Registry.CurrentUser.CreateSubKey(Key)){
   string old=key.GetValue(Name) as string;
   if(fallback){
    if(old!=null&&old!=Cmd)throw new Exception("已存在其他路径的同名登录项。");
    key.SetValue(Name,Cmd);
   }else if(old==Cmd)key.DeleteValue(Name,false);
  }
  return State();
 }
}

using System;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
internal static class Desktop {
 [DllImport("user32")] static extern IntPtr FindWindowEx(IntPtr p,IntPtr after,string cls,string title);
 [DllImport("user32")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32")] static extern int SetWindowLong(IntPtr h,int index,int v);
 [DllImport("user32")] static extern IntPtr SetParent(IntPtr h,IntPtr parent);
 [DllImport("user32")] static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32")] static extern bool ScreenToClient(IntPtr h,ref Point p);
 [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h,uint key,byte alpha,uint flags);
 [DllImport("user32")] static extern IntPtr SendMessageTimeout(IntPtr w,int msg,IntPtr wp,IntPtr lp,uint flags,int ms,out IntPtr r);
 [DllImport("user32")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32")] static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr h,int flag);
 [DllImport("user32")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32")] static extern int GetClassName(IntPtr h,StringBuilder b,int n);
 [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h,int dir);
 [DllImport("user32")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr v);
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int L,T,R,B;}
 static IntPtr zero=IntPtr.Zero,host,view;
 static bool raised;
 static IntPtr Child(IntPtr h,string cls){return FindWindowEx(h,zero,cls,null);}
 static bool Locate(){
  IntPtr prog=Child(zero,"Progman");if(prog==zero)return false;
  view=Child(prog,"SHELLDLL_DefView");
  if(view!=zero&&Child(prog,"WorkerW")==zero){
   IntPtr ignored;
   SendMessageTimeout(prog,0x52c,(IntPtr)13,(IntPtr)1,2,500,out ignored);
   view=Child(prog,"SHELLDLL_DefView");
  }
  // Windows 11 raised desktop. Insert above the wallpaper WorkerW, below the icon view.
  raised=view!=zero&&Child(prog,"WorkerW")!=zero;
  if(raised){host=prog;return true;}
  // Classic desktop: only use the separate worker behind the icon host.
  IntPtr h=zero;
  while((h=ChildAfter(h))!=zero){
   view=Child(h,"SHELLDLL_DefView");
   if(view!=zero){host=FindWindowEx(zero,h,"WorkerW",null);return host!=zero;}
  }
  return false;
 }
 static IntPtr ChildAfter(IntPtr after){return FindWindowEx(zero,after,null,null);}
 public static void BehindApps(IntPtr w){
  SetWindowPos(w,(IntPtr)1,0,0,0,0,0x13);
 }
 public static bool Attached(IntPtr w){return IsWindow(host)&&IsWindow(view)&&GetParent(w)==host;}
 public static bool Attach(IntPtr w){
  if(!Locate())return false;
  int style=GetWindowLong(w,-16);
  SetWindowLong(w,-16,(style&0x7fffffff)|0x40000000|0x02000000|0x04000000);
  int ex=GetWindowLong(w,-20)|0x08000080;
  if(raised)ex|=0x80000;
  SetWindowLong(w,-20,ex);
  SetParent(w,host);
  if(!Attached(w))return false;
  if(raised&&!SetLayeredWindowAttributes(w,0,255,2))return false;
  return Place(w);
 }
 public static bool Place(IntPtr w){
  Rectangle r=Screen.PrimaryScreen.Bounds;Point p=r.Location;ScreenToClient(host,ref p);
  return SetWindowPos(w,raised?view:zero,p.X,p.Y,r.Width,r.Height,0x70);
 }
 public static string Layout(IntPtr w){
  return "parent="+GetParent(w).ToInt64().ToString("X")+" raised="+raised+" belowIcons="+(!raised||GetWindow(view,2)==w)+" desktop="+Screen.PrimaryScreen.Bounds;
 }
 static string Class(IntPtr w){var b=new StringBuilder(64);GetClassName(w,b,64);return b.ToString();}
 public static bool OverDesktop(Point point){
  IntPtr root=GetAncestor(WindowFromPoint(point),2);return root==host||root==GetAncestor(view,2);
 }
 public static bool Covered(){
  IntPtr w=GetForegroundWindow();Rect r;
  if(w==zero||w==host||IsIconic(w)||!GetWindowRect(w,out r))return false;
  string name=Class(w);
  if(name=="Progman"||name=="WorkerW"||name=="Shell_TrayWnd")return false;
  Rectangle screen=IsZoomed(w)?Screen.PrimaryScreen.WorkingArea:Screen.PrimaryScreen.Bounds;
  return r.L<=screen.Left+2&&r.T<=screen.Top+2&&r.R>=screen.Right-2&&r.B>=screen.Bottom-2;
 }
}

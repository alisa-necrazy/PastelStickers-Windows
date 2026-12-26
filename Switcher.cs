using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
internal static class Switcher {
 const int Extended=-20,ToolWindow=0x80,AppWindow=0x40000;
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr handle,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr handle,int index,int style);
 internal static int Style(Window w)=>GetStyle(new WindowInteropHelper(w).Handle,Extended);
 internal static void Register(Window w){
  // Extended styles are DWORDs on both architectures. Do not assign an owner:
  // independent notes must not minimize or change z-order with the collection.
  w.SourceInitialized+=(s,e)=>{
   var h=new WindowInteropHelper(w).Handle;
   var style=Style(w);
   SetStyle(h,Extended,w.ShowInTaskbar?(style|AppWindow)&~ToolWindow:(style|ToolWindow)&~AppWindow);
  };
 }
}
public static partial class Host {
 internal static NoteMenu Hub;
 static void CreateHub(){
  Hub=new NoteMenu(false,null,true);
  app.MainWindow=Hub;
  Hub.Show();
 }
 internal static void RestoreHub(){
  if(Quitting)return;
  if(TeachingRail&&Tour.Step==0){Tour.Activate();return;}
  if(Hub.WindowState==WindowState.Minimized)Hub.WindowState=WindowState.Normal;
  Hub.Activate();Hub.FocusSearch();
 }
 internal sealed partial class NoteMenu {
  readonly bool shell;
  bool restoring;
  void ConfigureHub(){
   Title="Стикеры — все заметки";
   ShowActivated=false;ShowInTaskbar=true;Topmost=false;
   ResizeMode=ResizeMode.CanMinimize;
   WindowState=WindowState.Minimized;
   Closing+=(s,e)=>{if(!Quitting){e.Cancel=true;MinimizeHub();}};
   StateChanged+=(s,e)=>{
    if(Quitting)return;
    if(WindowState==WindowState.Minimized){
     EndPreview();if(CurrentMenu==this)CurrentMenu=null;return;
    }
    RestoreCollection();
   };
   Activated+=(s,e)=>{
    if(Quitting||restoring)return;
    if(WindowState==WindowState.Minimized){
     Dispatcher.BeginInvoke(new Action(()=>{if(!Quitting&&IsActive&&WindowState==WindowState.Minimized)WindowState=WindowState.Normal;}));
    }else if(CurrentMenu!=this)RestoreCollection();
   };
  }
  void RestoreCollection(){
   if(restoring||Quitting)return;
   restoring=true;
   try{
    // Switching to the collection must work even during practice.
    if(CurrentMenu!=this)CurrentMenu?.Dismiss();
    CurrentMenu=this;area=SystemParameters.WorkArea;
    Foreground=Ink;Resources["Ink"]=Ink;Sheet.Background=B("#FCFDFF");Sheet.BorderBrush=B("#68FFFFFF");
    if(Tour!=null&&Tour.WaitingForReturn){query="";category=null;filter=0;color=-1;}
    Library();
    Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>{
     if(!Quitting&&WindowState==WindowState.Normal&&page==1&&CurrentMenu==this)FocusSearch();
    }));
   }finally{restoring=false;}
  }
  internal void MinimizeHub(){
   if(!Quitting&&WindowState!=WindowState.Minimized)WindowState=WindowState.Minimized;
  }
 }
}
}

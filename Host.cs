using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 public static Store Data;
 public static Board Board;
 public static List<NoteWindow> Cards=new List<NoteWindow>();
 public static Surface Dock;
 public static bool Quitting;
 static Application app;
 static Forms.NotifyIcon tray;
 static System.Drawing.Icon appIcon;
 static DispatcherTimer saver,clock;
 static bool dirty,reported,loading=true;
 static EventWaitHandle wake;
 static RegisteredWaitHandle registration;
 static Mutex mutex;
 static string exe=>System.Reflection.Assembly.GetExecutingAssembly().Location;
 [STAThread] public static void Main(){
  try{
   // A replacement process must not trigger the single-instance shortcut.
   var args=Environment.GetCommandLineArgs();
   if(args.Length>=3&&args[1]=="--restart-after"&&int.TryParse(args[2],out int pid)){
    try{
     using(var previous=Process.GetProcessById(pid)){
      if(!previous.WaitForExit(30000)){
       Warn("Стикеры ещё закрываются. Запустите приложение снова после выхода.");return;
      }
     }
    }catch(ArgumentException){} // The previous process already exited.
   }
   var id=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;

#if TEST
   id+=".IsolatedTest";
#endif
   bool first;
   mutex=new Mutex(true,@"Local\PastelStickers.App."+id,out first);
   wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\PastelStickers.Show."+id);
   if(!first){wake.Set();return;}
   app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   app.SessionEnding+=(s,e)=>{Tour?.SaveOnExit();Quitting=true;Flush();};
   app.Exit+=(s,e)=>{Quitting=true;Flush();tray?.Dispose();appIcon?.Dispose();registration?.Unregister(null);};
   string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PastelStickers");
#if TEST
   dir=Path.Combine(Path.GetDirectoryName(exe),"profile");
#endif
   Data=new Store(dir);
   bool recovered;
   Board=Data.Load(out recovered);
   bool freshProfile=Board==null;
   if(freshProfile){
#if TEST
    Board=Examples();
#else
    Board=new Board{CompactLayout=true};
#endif
    Data.Save(Board);
   }else if(!File.Exists(Data.FileName+".before-1.12"))File.Copy(Data.FileName,Data.FileName+".before-1.12");
   if(!File.Exists(Data.FileName+".before-1.13"))File.Copy(Data.FileName,Data.FileName+".before-1.13");
   if(!Board.CompactLayout&&UpgradeLayout(Board)){

    string previous=Data.FileName+".before-1.1";
    if(!File.Exists(previous))File.Copy(Data.FileName,previous);
    Data.Save(Board);
   }
   if(!Board.HasTearOff){
    var before=Data.FileName+".before-1.2";
    if(!File.Exists(before))File.Copy(Data.FileName,before);
    Board.HasTearOff=true;Board.DockStyle=Rail;Board.DockHidden=false;
    Board.ScreenX=Board.DockX+25;Board.ScreenY=Board.DockY+20;
    Data.Save(Board);
   }
   if(!Board.ComfortUpdate){
    var before=Data.FileName+".before-1.3";
    if(!File.Exists(before))File.Copy(Data.FileName,before);
    ApplyComfort(Board);Data.Save(Board);
   }
   if(!File.Exists(Data.FileName+".before-1.4"))File.Copy(Data.FileName,Data.FileName+".before-1.4");
   if(Board.FollowSystem)Board.Dark=SystemDark();
   PaletteBook.Load(Board.Palette);
   SetupDesktop();
   saver=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
   saver.Tick+=(s,e)=>Flush();
   CreateDock();CreateTray();
#if TEST
   Tests.OpenStartupProbe();
#endif
   foreach(var c in Board.Notes)Cards.Add(new NoteWindow(c));
   // Lower the newest notes first so they stay above older overlapping notes.
   foreach(var w in Cards.Where(n=>n.Model.Pinned).Concat(Cards.Where(n=>!n.Model.Pinned).Reverse())){
    if(w.Model.Hidden||!Here(w.Model)||Board.PrivateMode)continue;
    w.ShowActivated=false;w.Show();
    if(!w.Model.Pinned)SendBehindWindows(w);
    w.ShowActivated=true;
   }
   if(!Board.DockHidden&&!Board.PrivateMode){Dock.Show();LowerRail();}
   app.Deactivated+=(s,e)=>LowerRail();
   loading=false;
   CreateHub();
   SetupHotkey();
   app.Exit+=(s,e)=>RemoveHotkey();

   #if !TEST
   app.Dispatcher.BeginInvoke(new Action(()=>{
    HandleStartup(freshProfile);
    if(!Board.PrivateMode){
    if(Environment.GetCommandLineArgs().Contains("--tour"))StartShortGuide();
    else if(Environment.GetCommandLineArgs().Contains("--show"))RestoreHub();
    else OfferGuide();
   }else RestoreHub();StartUpdates();}));
#endif
   registration=ThreadPool.RegisterWaitForSingleObject(wake,(s,t)=>app.Dispatcher.BeginInvoke(new Action(RestoreHub)),null,Timeout.Infinite,false);
   clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};clock.Tick+=(s,e)=>Tick();clock.Start();
   if(recovered)Warn("Заметки восстановлены из резервной копии. Предыдущий файл сохранён отдельно.");
   SystemEvents.DisplaySettingsChanged+=DisplayChanged;
#if TEST
   if(Environment.GetCommandLineArgs().Last()=="startup-new")HandleStartup(freshProfile);
   app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(Tests.Run));
#endif
   app.Run();
  }catch(Exception ex){
#if TEST
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe),"error.txt"),ex.ToString());Environment.ExitCode=1;
#else
   Warn("Не удалось открыть приложение.\n"+ex.Message+"\n"+Data?.FileName);
#endif
  }finally{tray?.Dispose();GC.KeepAlive(mutex);}
 }
 static void DisplayChanged(object sender,EventArgs e){
  app.Dispatcher.BeginInvoke(new Action(()=>{
   CancelPull();
   foreach(var w in Cards.Where(n=>n.Body!=null))w.Put(w.Left+Surface.Pad,w.Top+Surface.Pad,w.Width-46,w.Height-46);
   if(IsRail(PanelMode))DrawDock();else Dock.Put(Board.DockX,Board.DockY,PanelWidth(Board.DockStyle),48);
  }));
 }
 public static Board Examples(){
  var r=SystemParameters.WorkArea;double sx=Math.Min(1,r.Width/1600),sy=Math.Min(1,r.Height/852);
  double cx=r.Left+r.Width/2,cy=r.Top+r.Height/2;
  var b=new Board{DockX=cx-PanelWidth(0)/2,DockY=r.Bottom-86,CompactLayout=true};
  Action<Card,double,double> add=(c,x,y)=>{c.X=cx+(x-800)*sx-c.W/2;c.Y=cy+(y-426)*sy-c.H/2;c.Example=true;b.Notes.Add(c);};
  add(new Card{Title="На сегодня",Color=1,W=270,H=224,Pinned=true}.Line("Ответить на письма","checked").Line("Заказать упаковку","checked").Line("Согласовать макеты","box").Line("Забрать заказ","box").Line("Полить цветы","box"),319,251);
  add(new Card{Title="Код получения",Color=4,W=242,H=146,Code=true}.Line("482 916"),353,539);
  add(new Card{Title="Встреча с командой",Color=2,W=288,H=190,Pinned=true}.Line("Обсудить запуск коллекции и план съёмки."),1245,245);
  add(new Card{Title="На выходных",Color=3,W=266,H=160}.Line("Съездить на озеро.").Line("Взять плед и термос!"),1277,528);
  var main=new Card{Title="Идеи для сайта",W=362,H=242};
  main.Lines.Add(new List<Piece>{new Piece("Начать с "),new Piece("короткого видео",16),new Piece(" о том, как мы делаем посуду.")});
  add(main.Line("Снять процесс лепки","dot").Line("Добавить фото мастерской","dot").Line("Собрать отзывы покупателей","dot"),786,396);
  return b;
 }
 public static void Changed(){if(loading||Quitting)return;dirty=true;if(!saver.IsEnabled)saver.Start();}
 public static void Flush(){
  saver?.Stop();if(!dirty||Board==null)return;
  try{Data.Save(Board);dirty=false;reported=false;}
  catch(Exception e){
   if(!reported){reported=true;Warn("Не удалось сохранить заметки.\n"+Data.FileName+"\n"+e.Message);}
   if(!Quitting)saver.Start();
  }
 }
 public static void Warn(string message){
#if TEST
  File.AppendAllText(Path.Combine(Path.GetDirectoryName(exe),"warnings.txt"),message+"\n");
#else
  MessageBox.Show(message,"Стикеры",MessageBoxButton.OK,MessageBoxImage.Warning,MessageBoxResult.OK,MessageBoxOptions.DefaultDesktopOnly);
#endif
 }
 public static void New(int color){
  if(Board.PrivateMode){RestoreHub();return;}
  var count=Cards.Count(w=>!w.Model.Hidden);
  var r=Work(Dock.Left,Dock.Top,Dock.Width,Dock.Height);
  var model=new Card{Color=color,X=r.Left+r.Width/2-150+((count+1)%7-3)*26,Y=r.Top+r.Height/2-96+((count+1)%7-3)*25}.Line("");
  CreateNote(model,false);
 }
 static void CreateNote(Card model,bool land){
  if(Board.ActiveSpace!="")model.Space=Board.ActiveSpace;
  model.Created=model.Modified=DateTime.UtcNow.Ticks;model.Draft=true;var n=new NoteWindow(model);Board.Notes.Add(model);Cards.Add(n);Touch(n);n.Reveal();
  if(land&&Motion)PaperVisual.Stick(n);
  if(!string.IsNullOrEmpty(pendingText)){var paste=pendingText;pendingText=null;n.Body.AppendText(paste);}n.Body.Focus();Changed();Flush();
 }
 public static void Delete(NoteWindow w){
  Recycle(w);
 }
 public static void Quit()=>CloseProgram(null);
 static void CloseProgram(Action beforeExit){
  Tour?.SaveOnExit();Flush();if(dirty){Warn("Остались несохранённые изменения. Проверьте доступ к папке с заметками.");return;}
  beforeExit?.Invoke();
  Tour?.End(false);CancelPull();Quitting=true;clock.Stop();SystemEvents.DisplaySettingsChanged-=DisplayChanged;app.Shutdown();
 }
 static DateTime lastDate=DateTime.Today;
 public static void Tick(){
  bool dayChanged=DateTime.Today!=lastDate;lastDate=DateTime.Today;
  foreach(var w in Cards.ToArray()){
   var c=w.Model;if(c.Due==0)continue;
   if(c.Due>DateTime.UtcNow.Ticks){if(dayChanged)w.RefreshAlarm();continue;}
   if(Board.PrivateMode)continue;
   c.Due=NextDue(c,DateTime.UtcNow);w.RefreshAlarm();w.Refresh();Changed();Flush();
   NotifyDue(w);
  }
 }
  static void RememberDock(){
  if(RestoringPanel||IsRail(PanelMode)||!Dock.IsVisible||Dock.WindowState!=WindowState.Normal)return;
  Board.DockX=Dock.Left+Surface.Pad;Board.DockY=Dock.Top+Surface.Pad;Changed();
 }
 static void CreateDock(){
  Dock=new Surface{Title="Стикеры",ShowInTaskbar=false,ShowActivated=false};
  Dock.Put(Board.DockX,Board.DockY,PanelWidth(Board.DockStyle),48);
  Dock.Sheet.MouseLeftButtonDown+=(s,e)=>{if(!IsRail(PanelMode))Dock.MoveByMouse(s,e);};
  ConnectPull();
  Dock.LocationChanged+=(s,e)=>RememberDock();
  Dock.Closing+=(s,e)=>{if(!Quitting){e.Cancel=true;HideDock();}};
  Dock.Sheet.MouseRightButtonUp+=(s,e)=>{if(!e.Handled){e.Handled=true;OpenPanel(true);}};
  DrawDock();
 }
 public static void ShowDock(){
  if(Board.PrivateMode){RestoreHub();return;}
  if(TeachingRail){Tour.Activate();return;}
  Dock.Opacity=1;Board.DockHidden=false;Dock.ShowActivated=true;Dock.Show();Dock.WindowState=WindowState.Normal;Dock.Topmost=IsRail(Board.DockStyle)&&Board.RailTopmost;Dock.Activate();Changed();
 }
 static void HideDock(){if(TeachingRail)Tour.End();CancelPull();Board.DockHidden=true;Dock.Hide();Changed();Flush();}
 static string Label(Card c){
  var label=string.IsNullOrWhiteSpace(c.Title)?string.Join(" ",c.Lines.SelectMany(l=>l).Select(p=>p.Text)).Trim():c.Title;
  if(string.IsNullOrWhiteSpace(label))return "Без названия";
  return label.Length>40?label.Substring(0,39)+"…":label;
 }
 static void OpenFolder(){try{Process.Start(new ProcessStartInfo(Path.GetDirectoryName(Data.FileName)){UseShellExecute=true});}catch(Exception e){Warn(e.Message);}}
 static void CreateTray(){
  appIcon=System.Drawing.Icon.ExtractAssociatedIcon(exe);
  tray=new Forms.NotifyIcon{Text="Стикеры",Icon=appIcon,Visible=true};
  tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left)ShowDock();else if(e.Button==Forms.MouseButtons.Right)OpenPanel(true);};
 }
}
}








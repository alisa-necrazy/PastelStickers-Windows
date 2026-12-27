using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 public static bool Dark=>Board?.Dark==true;
 public static bool Motion=>Board?.ReduceMotion!=true&&!SystemParameters.HighContrast&&SystemParameters.ClientAreaAnimation;
 internal static bool Empty(Card n)=>string.IsNullOrEmpty(n.Image)&&string.IsNullOrWhiteSpace(n.Title)&&n.Due==0&&
  string.IsNullOrWhiteSpace(n.Category)&&!n.Pinned&&!n.Favorite&&n.Lines.All(l=>l.All(p=>p.Marker==null&&string.IsNullOrWhiteSpace(p.Text)));
 internal static void RemoveWindow(NoteWindow n){
  OnLeaving(n);Cards.Remove(n);Board.Notes.Remove(n.Model);
  if(reminders.TryGetValue(n.Model.Id,out var win))win.Close();
  n.AllowClose=true;n.Hide();n.Close();Changed();Flush();
 }
 internal static void Recycle(NoteWindow n){
  if(!Cards.Contains(n))return;
  var c=n.Model;c.Draft=false;Board.Trash.Insert(0,c);RemoveWindow(n);
  Toast("В корзине",Label(c),"Отменить",()=>Restore(c),null,null,8);
 }
 internal static void Restore(Card c){
  if(!Board.Trash.Remove(c))return;
  if(c.Due>0&&c.Due<=DateTime.UtcNow.Ticks)c.Due=NextDue(c,DateTime.UtcNow);
  c.Hidden=false;Board.Notes.Add(c);
  var w=new NoteWindow(c);Cards.Add(w);w.Reveal();Touch(w);Changed();Flush();
 }
 internal static void UndoDelete(){if(Board.Trash.Count>0)Restore(Board.Trash[0]);}
 internal static void Purge(Card c,Window owner){
  if(MessageBox.Show(owner,"Удалить «"+Label(c)+"» из корзины навсегда?","Стикеры",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes){
   Board.Trash.Remove(c);Changed();Flush();
  }
 }
 static readonly Dictionary<string,Surface> reminders=new Dictionary<string,Surface>();
 static readonly List<Surface> notices=new List<Surface>();
 static void ArrangeToasts(){
  var r=SystemParameters.WorkArea;int i=0;
  foreach(var w in notices.AsEnumerable().Reverse()){
   int rows=Math.Max(1,(int)((r.Height-12)/143));
   w.Put(r.Right-344-(i/rows)*340,r.Bottom-144-(i%rows)*143,330,132);i++;
  }
 }
 static Surface Toast(string title,string body,string first,Action a,string second,Action b,int seconds){
  var w=new Surface{Title=title,Topmost=true,ShowActivated=false};
  var p=new StackPanel{Margin=new Thickness(15,9,15,8)};w.Root.Children.Add(p);
  var head=new DockPanel();
  var x=Btn(Icon("X",16),"Закрыть",w.Close,28,28);DockPanel.SetDock(x,System.Windows.Controls.Dock.Right);
  head.Children.Add(x);head.Children.Add(Text(title,17,true));p.Children.Add(head);
  var msg=Text(body,14);msg.TextTrimming=TextTrimming.CharacterEllipsis;msg.TextWrapping=TextWrapping.Wrap;msg.Height=40;msg.ToolTip=body;
  msg.Margin=new Thickness(0,3,0,5);p.Children.Add(msg);
  var row=Row();p.Children.Add(row);
  Action<string,Action> add=(s,act)=>{
   double width=s==RestartLabel?212:s=="Позже"?84:s.Length>13?155:118;
   var btn=Btn(Text(s,14,true),s,()=>{w.Close();act?.Invoke();},width,32);
   if(row.Children.Count==0)btn.Background=B("#CEE9FF");
   row.Children.Add(btn);
  };
  if(first!=null)add(first,a);if(second!=null)add(second,b);
  var t=new DispatcherTimer{Interval=TimeSpan.FromSeconds(Math.Max(1,seconds))};
  t.Tick+=(s,e)=>{if(!w.IsMouseOver&&!w.IsKeyboardFocusWithin)w.Close();};
  w.Closed+=(s,e)=>{t.Stop();notices.Remove(w);if(!Quitting)ArrangeToasts();};
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};
  notices.Add(w);ArrangeToasts();w.Show();if(seconds>0)t.Start();
  return w;
 }
 internal static long NextDue(Card c,DateTime utc){
  if(c.Repeat==0)return 0;
  var origin=new DateTime(c.RepeatAnchor>0?c.RepeatAnchor:c.Due,DateTimeKind.Utc).ToLocalTime();
  var now=utc.ToLocalTime();
  if(origin>now)return origin.ToUniversalTime().Ticks;
  try{
   int days=(now.Date-origin.Date).Days;
   int n=c.Repeat==3?(now.Year-origin.Year)*12+now.Month-origin.Month:days/(c.Repeat==2?7:1);
   DateTime fire;
   do{fire=c.Repeat==3?origin.AddMonths(n):origin.AddDays(n*(c.Repeat==2?7:1));n++;}while(fire<=now);
   return fire.ToUniversalTime().Ticks;
  }catch(ArgumentOutOfRangeException){return 0;}
 }
 internal static void CancelReminder(Card c){if(reminders.TryGetValue(c.Id,out var w))w.Close();}
 static void NotifyDue(NoteWindow w){
  var c=w.Model;
  if(reminders.TryGetValue(c.Id,out var old))old.Close();
  bool temporary=Board.OpenOnReminder&&Here(c)&&c.Hidden;
  if(!Board.NoSound)System.Media.SystemSounds.Asterisk.Play();
  if(Board.OpenOnReminder&&Here(c))w.Reveal();
  var msg=Toast("Напоминание",Label(c),"Открыть",()=>{if(Cards.Contains(w)){w.Reveal();if(c.Folded)w.Fold();}},
   "Через 10 минут",()=>{if(!Cards.Contains(w))return;
    c.Due=DateTime.UtcNow.AddMinutes(10).Ticks;if(temporary&&w.IsVisible)w.Conceal(false);w.RefreshAlarm();w.Refresh();Changed();Flush();},0);
  reminders[c.Id]=msg;msg.Closed+=(s,e)=>reminders.Remove(c.Id);
 }
 static readonly Dictionary<Card,Point> oldPositions=new Dictionary<Card,Point>();
 internal static void AlignNotes(bool revert=false){
  if(revert){
   foreach(var n in Cards)if(oldPositions.TryGetValue(n.Model,out var pt)){
    n.Put(pt.X,pt.Y,n.Model.W,n.Height-46);n.Remember();
   }
   oldPositions.Clear();Changed();Flush();return;
  }
  var moves=new Dictionary<NoteWindow,Point>();
  var area=Work(Dock.Left,Dock.Top,Dock.Width,Dock.Height);
  double left=area.Left+48;
  var blocked=Cards.Where(n=>n.IsVisible&&n.Model.Pinned).Select(n=>new Rect(n.Left+23,n.Top+23,n.Width-46,n.Height-46)).ToList();
  foreach(var n in Cards.Where(w=>w.IsVisible&&!w.Model.Pinned&&w.WindowState==WindowState.Normal)){
   double width=n.Width-46,height=n.Height-46;
   bool placed=false;
   foreach(double y in blocked.Select(b=>b.Bottom+14).Append(area.Top+48).Where(v=>v>=area.Top+48&&v+height<=area.Bottom-44).Distinct().OrderBy(v=>v).ToArray()){
    double x=left;
    foreach(var b in blocked.Where(b=>b.Top<y+height+14&&b.Bottom+14>y).OrderBy(b=>b.Left)){
     if(x+width+14<=b.Left)break;
     x=Math.Max(x,b.Right+14);
    }
    if(x+width>area.Right-44)continue;
    blocked.Add(new Rect(x,y,width,height));moves.Add(n,new Point(x,y));placed=true;break;
   }
   if(!placed){Toast("Не хватает места","Скройте часть заметок или уменьшите их размер.","Понятно",null,null,null,7);return;}
  }
  if(moves.Count==0)return;
  oldPositions.Clear();
  foreach(var kv in moves){
   var n=kv.Key;oldPositions[n.Model]=new Point(n.Model.X,n.Model.Y);
   n.Put(kv.Value.X,kv.Value.Y,n.Width-46,n.Height-46);n.Remember();
  }
  Changed();Flush();
  Toast("Заметки выровнены","Закреплённые заметки остались на месте.","Отменить",()=>AlignNotes(true),null,null,8);
 }
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
 static HwndSource hotSource;
 internal static bool HotkeyReady;
 static IntPtr OnHotKey(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if(msg==0x312&&wp.ToInt32()==107&&!Quitting&&HotkeyReady){
   handled=true;app.Dispatcher.BeginInvoke(new Action(()=>{if(!Quitting)New(Board.Selected);}));
  }
  return IntPtr.Zero;
 }
 static void RemoveHotkey(){
  if(hotSource!=null&&!hotSource.IsDisposed){
   if(HotkeyReady)UnregisterHotKey(hotSource.Handle,107);
   hotSource.RemoveHook(OnHotKey);
  }
  hotSource=null;HotkeyReady=false;
 }
 internal static void SetupHotkey(){
#if !TEST
  RemoveHotkey();if(Board.HotkeyOff)return;
  var handle=new WindowInteropHelper(Dock).EnsureHandle();
  hotSource=HwndSource.FromHwnd(handle);hotSource.AddHook(OnHotKey);
  HotkeyReady=RegisterHotKey(handle,107,0x4003,0x4E);
  if(!HotkeyReady)Toast("Ctrl + Alt + N недоступно","Сочетание занято. Создавайте заметки с помощью язычков.","Понятно",null,null,null,7);
#endif
 }
}
}

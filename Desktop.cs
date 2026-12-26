using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using static Stickers.Ui;
namespace Stickers {
public static partial class Host {
 static string pendingText;
 static NoteWindow focus;
 static readonly HashSet<NoteWindow> tucked=new HashSet<NoteWindow>();
 static string stack;
 internal static bool SystemDark(){
  try{return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1))==0;}catch{return false;}
 }
 static void SetupDesktop(){
  var ticker=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
  int count=0;
  ticker.Tick+=(s,e)=>{
   if(Quitting||Dock==null||Board.PrivateMode)return;
   if(++count>=16){count=0;if(Board.FollowSystem&&SystemDark()!=Dark)ApplyTheme(!Dark);}
   if(!Board.AutoHide||!SlimRail||TeachingRail||Board.DockHidden||pull!=null||!Dock.IsVisible)return;
   var pos=Mouse.GetPosition(Dock);
   bool near=pos.X>=10&&pos.Y>=10&&pos.X<=Dock.Width-10&&pos.Y<=Dock.Height-10;
   if(near&&Dock.Opacity<1){Dock.Opacity=1;Dock.Topmost=true;ExpandRail(-1);}
   if(!near&&Dock.Opacity!=0&&!Dock.IsMouseOver){Dock.Opacity=0;Dock.Topmost=Board.RailTopmost;LowerRail();}
  };
  ticker.Start();app.Exit+=(s,e)=>ticker.Stop();
 }
 static void ApplyTheme(bool dark){
  Board.Dark=dark;PaletteBook.RefreshAccents();Changed();Flush();
  foreach(var w in Cards.Concat(Tour?.Sample==null?Enumerable.Empty<NoteWindow>():new[]{Tour.Sample})){
   w.Foreground=B("#222C39");w.Sheet.BorderBrush=B("#68FFFFFF");
   w.Paint();w.Body?.Repaint();w.RefreshAlarm();w.Refresh();
  }
  Dock.Resources["Ink"]=B("#222C39");Dock.Foreground=B("#222C39");DrawDock();
  if(CurrentMenu!=null)CurrentMenu.ThemeChanged();
 }
 internal static void SnapNote(NoteWindow n){
  if(Board.DisableSnap||Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))return;
  var a=Work(n.Left,n.Top,n.Width,n.Height);
  double dx=11,dy=11;
  Action<double> x=v=>{if(Math.Abs(v-n.Left)<Math.Abs(dx))dx=v-n.Left;};
  Action<double> y=v=>{if(Math.Abs(v-n.Top)<Math.Abs(dy))dy=v-n.Top;};
  foreach(var t in Cards.Where(t=>t!=n&&t.IsVisible)){
   if(t.Left>n.Left+n.Width||n.Left>t.Left+t.Width||t.Top>n.Top+n.Height||n.Top>t.Top+t.Height)continue;
   x(t.Left);x(t.Left+t.Width-34);x(t.Left-n.Width+34);x(t.Left+t.Width-n.Width);
   y(t.Top);y(t.Top+t.Height-34);y(t.Top-n.Height+34);y(t.Top+t.Height-n.Height);
  }
  if(Math.Abs(dx)<11)n.Left=Clamp(n.Left+dx,a.Left-23,a.Right-n.Width+23);
  if(Math.Abs(dy)<11)n.Top=Clamp(n.Top+dy,a.Top-23,a.Bottom-n.Height+23);
  n.Remember();
 }
 internal static void EndFocus(){
  if(focus==null)return;
  var old=focus;focus=null;stack=null;
  foreach(var w in tucked.Where(w=>Cards.Contains(w)&&!w.Model.Hidden)){w.ShowActivated=false;w.Show();w.ShowActivated=true;}
  tucked.Clear();old.FocusBadge(false);
 }
 internal static void FocusOnly(NoteWindow n,bool group=false){
  if(focus==n){EndFocus();return;}
  EndFocus();focus=n;stack=group?n.Model.Category:null;
  foreach(var w in Cards.Where(w=>w!=n&&w.IsVisible&&(!group||w.Model.Category==stack))){tucked.Add(w);w.Hide();}
  n.FocusBadge(true);n.Activate();
 }
 internal static void NextInStack(){
  if(stack==null||focus==null)return;
  var group=Cards.Where(w=>w.Model.Category==stack&&(w==focus||tucked.Contains(w))).ToList();
  if(group.Count<2){EndFocus();return;}
  var prev=focus;focus=group[(group.IndexOf(prev)+1)%group.Count];
  prev.FocusBadge(false);tucked.Add(prev);prev.Hide();focus.Show();focus.Activate();focus.FocusBadge(true);
 }
 internal static void OnLeaving(NoteWindow w){if(w==focus||tucked.Contains(w))EndFocus();}
 static void FromClipboard(){
  try{pendingText=Clipboard.GetText();if(string.IsNullOrWhiteSpace(pendingText)){pendingText=null;Toast("Буфер обмена пуст","Сначала скопируйте текст.","Понятно",null,null,null,4);return;}New(Board.Selected);}
  catch(Exception e){pendingText=null;Warn(e.Message);}
 }
 internal static void ExportTo(string path){
  Flush();if(dirty)throw new IOException("Сначала сохраните изменения.");
  if(Path.GetFullPath(path).Equals(Data.FileName,StringComparison.OrdinalIgnoreCase)||Path.GetFullPath(path).StartsWith(Data.FileName+".",StringComparison.OrdinalIgnoreCase))throw new IOException("Выберите отдельный файл для копии.");
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{File.Copy(Data.FileName,tmp);Store.Read(tmp);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
  finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 internal static int ImportFrom(string path){
  if(new FileInfo(path).Length>128L*1024*1024)throw new InvalidDataException("Слишком большой файл для импорта.");
  var incoming=Store.Read(path);
  var known=new HashSet<string>(Board.Notes.Concat(Board.Trash).Select(c=>c.Id));
  var add=incoming.Notes.Where(c=>known.Add(c.Id)).ToList();
  var trash=incoming.Trash.Where(c=>known.Add(c.Id)).ToList();
  if(add.Count+trash.Count==0)return 0;
  foreach(var c in add.Concat(trash)){
   if(!IsFinite(c.X)||!IsFinite(c.Y))throw new InvalidDataException("Ошибка положения стикера.");
   if(c.Image!=null&&NoteWindow.Decode(c.Image)==null)throw new InvalidDataException("Не удалось прочитать изображение.");
  }
  Flush();if(dirty)throw new IOException("Сначала сохраните изменения.");
  File.Copy(Data.FileName,Data.FileName+".before-import-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff"));
  foreach(var c in add)c.Hidden=true;
  var windows=add.Select(c=>new NoteWindow(c)).ToList();
  Board.Notes.AddRange(add);Board.Trash.AddRange(trash);
  try{Data.Save(Board);}catch{Board.Notes.RemoveAll(c=>add.Contains(c));Board.Trash.RemoveAll(c=>trash.Contains(c));foreach(var w in windows)w.Close();throw;}
  Cards.AddRange(windows);return add.Count+trash.Count;
 }
 static bool IsFinite(double d)=>!double.IsNaN(d)&&!double.IsInfinity(d);
}
public partial class NoteWindow {
 System.Windows.Controls.Button backFocus;
 internal void FocusBadge(bool on){
  if(backFocus==null){
   backFocus=Btn(Text("Вернуть все",12,true),"Вернуть все",Host.EndFocus,88,24);
   backFocus.Background=B("#FCFDFF");backFocus.Foreground=B("#185D9D");backFocus.HorizontalAlignment=HorizontalAlignment.Left;backFocus.Margin=new Thickness(38,0,0,0);top.Children.Add(backFocus);
  }
  backFocus.Visibility=on?Visibility.Visible:Visibility.Collapsed;
  if(on){Dots.Visibility=foldedTitle.Visibility=Visibility.Collapsed;}
  else{Dots.Visibility=Model.Folded?Visibility.Collapsed:Visibility.Visible;foldedTitle.Visibility=Model.Folded?Visibility.Visible:Visibility.Collapsed;}
 }
}
}

using System;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using static Stickers.Ui;
namespace Stickers {
public partial class NoteWindow {
 bool labelled;
 void AdjustBell(){
  if(Bell==null)return;
  bool active=!manualTools&&!Training&&Model.Due==0&&!Suggested.HasValue&&Width-46>=244;
  if(active==labelled)return;
  labelled=active;
  if(!active){Bell.Width=28;Bell.Content=Icon("Bell",18);return;}
  Bell.Width=110;
  var r=Row();r.Children.Add(Icon("Bell",16));r.Children.Add(Text("  Напомнить",13,true));Bell.Content=r;
 }
 internal DateTime? Suggested;
 internal Popup SelectionBar;
 DispatcherTimer suggestionTimer;
 internal static string WhenLabel(DateTime d){
  string day=d.Date==DateTime.Today?"Сегодня":d.Date==DateTime.Today.AddDays(1)?"Завтра":d.ToString(d.Year==DateTime.Today.Year?"d MMM":"d MMM yyyy",CultureInfo.GetCultureInfo("ru-RU"));
  return day+" в "+d.ToString("HH:mm");
 }
 internal static DateTime? ParseTime(string s,DateTime now){
  var m=Regex.Match(s,@"\b(сегодня|завтра|послезавтра)\s+(?:в\s+)?([01]?\d|2[0-3])[:.]([0-5]\d)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  if(!m.Success)return null;
  var word=m.Groups[1].Value.ToLowerInvariant();
  var dt=now.Date.AddDays(word=="сегодня"?0:word=="завтра"?1:2).AddHours(int.Parse(m.Groups[2].Value)).AddMinutes(int.Parse(m.Groups[3].Value));
  return dt>now&&!TimeZoneInfo.Local.IsInvalidTime(dt)?dt:(DateTime?)null;
 }
 internal void Suggest(){
  if(Body==null||Training)return;
  var candidate=Model.Due!=0||Host.Board.NoSmartDates||Model.Locked?null:ParseTime(Model.Title+"\n"+string.Join("\n",Model.Lines.Select(l=>string.Concat(l.Select(i=>i.Text)))),DateTime.Now);
  if(candidate==Suggested)return;
  Suggested=candidate;RefreshAlarm();Refresh();if(candidate.HasValue)QueueGrow();
 }
 void ShowSuggestion(){
  Alert.Visibility=Visibility.Visible;
  var r=Row();r.Margin=new Thickness(9,0,9,0);r.Children.Add(Icon("Bell",15));
  r.Children.Add(Text("  "+WhenLabel(Suggested.Value)+"?",13,true));Alert.Content=r;
  Alert.ToolTip="Предложение · Нажмите, чтобы настроить напоминание";
  System.Windows.Automation.AutomationProperties.SetName(Alert,"Напомнить "+WhenLabel(Suggested.Value));
 }
 void InstallContext(){
  suggestionTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(520)};
  suggestionTimer.Tick+=(s,e)=>{suggestionTimer.Stop();if(IsVisible)Suggest();};
  Action queue=()=>{suggestionTimer.Stop();if(!Training&&Model.Due==0)suggestionTimer.Start();};
  Heading.TextChanged+=(s,e)=>queue();Body.TextChanged+=(s,e)=>queue();
  var strip=Row();strip.Margin=new Thickness(4);
  SelectionBar=new Popup{PlacementTarget=Body,AllowsTransparency=true,Focusable=false,StaysOpen=true,Placement=PlacementMode.Top};
  var box=new Border{Child=strip,Background=B("#FCFDFF"),CornerRadius=new CornerRadius(10),BorderBrush=B("#E1E7EF"),BorderThickness=new Thickness(1)};
  box.Resources["Ink"]=B("#222C39");SelectionBar.Child=box;
  foreach(int i in new[]{1,2,3,4,6,7,8}){
   var original=(Button)FormatBar.Children[i];
   object item;
   if(original.Content is TextBlock t){var copy=Text(t.Text,15);copy.FontWeight=t.FontWeight;copy.FontStyle=t.FontStyle;copy.TextDecorations=t.TextDecorations;item=copy;}
   else item=Icon(i==6?"Highlighter":i==7?"List":"SquareCheckBig",17);
   var btn=Btn(item,original.ToolTip.ToString(),()=>{
    SelectionBar.IsOpen=false;Body.Focus();
    original.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   },30,30);
   btn.Focusable=false;strip.Children.Add(btn);
  }
  Body.SelectionChanged+=(s,e)=>{
   SelectionBar.IsOpen=false;
   if(!Body.Selection.IsEmpty&&IsVisible&&Body.IsKeyboardFocusWithin&&Mouse.LeftButton!=MouseButtonState.Pressed)Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(ShowSelection));
  };
  Body.AddHandler(Mouse.MouseUpEvent,new MouseButtonEventHandler((s,e)=>{if(e.ChangedButton==MouseButton.Left)ShowSelection();}),true);
  Body.LostKeyboardFocus+=(s,e)=>SelectionBar.IsOpen=false;
  Body.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((s,e)=>{if(e.VerticalChange!=0)SelectionBar.IsOpen=false;}));
  Body.PreviewMouseWheel+=(s,e)=>SelectionBar.IsOpen=false;
  LocationChanged+=(s,e)=>SelectionBar.IsOpen=false;SizeChanged+=(s,e)=>SelectionBar.IsOpen=false;
  IsVisibleChanged+=(s,e)=>{if(!IsVisible){SelectionBar.IsOpen=false;suggestionTimer.Stop();}else queue();};
  Deactivated+=(s,e)=>SelectionBar.IsOpen=false;
  Closed+=(s,e)=>{SelectionBar.IsOpen=false;suggestionTimer.Stop();};
  if(!Training){
   Bell.ToolTip="Напомнить · Ctrl + R";
   Bell.MouseEnter+=(s,e)=>Host.HintOnce(2,"Напоминания","Выберите время. Приложение может оставаться в трее.");
   ((Button)FormatBar.Children[8]).MouseEnter+=(s,e)=>Host.HintOnce(4,"Список дел","Выделите несколько строк и нажмите на галочку.");
   More.ToolTip="Цвет и действия";More.MouseEnter+=(s,e)=>Host.HintOnce(8,"Цвет заметки","Нажмите «…» и выберите цвет в верхнем ряду.");
  }
 }
 internal void ShowSelection(){
  if(!IsVisible||!IsActive||Training||Model.Locked||!Body.IsKeyboardFocusWithin||Body.Selection.IsEmpty||!Body.IsArrangeValid)return;
  var rect=(Body.Selection.Start.GetInsertionPosition(LogicalDirection.Forward)??Body.Selection.Start).GetCharacterRect(LogicalDirection.Forward);
  if(rect.IsEmpty)return;
  rect.Y=Clamp(rect.Y,0,Math.Max(0,Body.ActualHeight-rect.Height));
  SelectionBar.PlacementRectangle=new Rect(Clamp(rect.X-100,0,Math.Max(0,Body.ActualWidth-220)),rect.Top-5,220,rect.Height+10);
  SelectionBar.IsOpen=true;
 }
}
}

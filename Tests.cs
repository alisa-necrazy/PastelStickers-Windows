#if TEST
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Threading;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static Window probe;
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr GetWindow(IntPtr window,uint command);
 internal static void OpenStartupProbe(){
  if(!new[]{"one","two","three"}.Contains(Environment.GetCommandLineArgs().Last()))return;
  probe=new Window{WindowStyle=WindowStyle.None,ShowActivated=false,ShowInTaskbar=false,Width=48,Height=48,Title="Проверка запуска"};
  probe.Show();
 }
 static bool Above(Window a,Window b){
  var current=new WindowInteropHelper(a).Handle;
  var target=new WindowInteropHelper(b).Handle;
  for(int i=0;i<4096&&current!=IntPtr.Zero;i++){
   current=GetWindow(current,2); // GW_HWNDNEXT
   if(current==target&&target!=IntPtr.Zero)return true;
  }
  return false;
 }
 static void TestStartup(){
  if(probe==null)return;
  var ordinary=Cards.Where(n=>!n.Model.Hidden&&!n.Model.Pinned).ToList();
  Assert(ordinary.Count>0&&ordinary.All(n=>n.IsVisible&&!n.Topmost&&!n.IsActive&&Above(probe,n)),"ordinary notes behind existing window at startup");
  Assert(Cards.Where(n=>!n.Model.Hidden&&n.Model.Pinned).All(n=>n.Topmost&&Above(n,probe)),"pinned notes stay above existing window");
  Assert(Cards.Where(n=>n.Model.Hidden).All(n=>!n.IsVisible),"startup leaves hidden notes alone");
  if(IsRail(Host.Board.DockStyle)&&!Host.Board.RailTopmost)Assert(Above(probe,Host.Dock),"rail behind existing window");
  if(ordinary.Count>=2)Assert(Above(ordinary.Last(),ordinary.First()),"newer ordinary notes above older ones");
  ordinary.Last().Reveal();Assert(Above(ordinary.Last(),probe),"manual reveal brings ordinary note forward");
  probe.Close();
 }
 static string Dir=Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
 static void Assert(bool b,string text){
  File.AppendAllText(Path.Combine(Dir,"test.log"),(b?"OK ":"FAIL ")+text+"\n");
  if(!b)throw new Exception(text);
 }
 static void WaitForSlide(){
  var frame=new DispatcherFrame();
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(260)};
  timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};
  timer.Start();Dispatcher.PushFrame(frame);
 }
 static void Snap(Window w,string key){
  w.UpdateLayout();
  var bit=new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth),(int)Math.Ceiling(w.ActualHeight),96,96,PixelFormats.Pbgra32);
  bit.Render(w);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bit));
  using(var f=File.Create(Path.Combine(Dir,key+".png")))enc.Save(f);
 }
 static void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
 static System.Collections.Generic.IEnumerable<Button> Buttons(DependencyObject root){
  if(root is Button b)yield return b;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
   foreach(var child in Buttons(VisualTreeHelper.GetChild(root,i)))yield return child;
 }
 static void Pick(Window win,string label){
  win.UpdateLayout();
  var item=Buttons(win).FirstOrDefault(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label);
  if(item==null)throw new Exception("Missing button "+label+" in "+win.Title);
  Click(item);
 }
 static void KeyPress(UIElement win,Key key){
  win.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(win),0,key){RoutedEvent=Keyboard.PreviewKeyDownEvent});
 }
 static bool HasToolbar(NoteWindow n)=>n.Band.IsVisible&&n.Band.Opacity>0&&n.Dots.IsVisible&&
  new[]{n.NewBtn,n.Pin,n.More,n.CloseBtn}.All(b=>b.IsVisible&&b.Opacity>=.8&&b.IsHitTestVisible&&b.IsEnabled);
 public static void Run(){
  try{
   string stage=Environment.GetCommandLineArgs().Last();
   if(stage=="restart"||stage=="restart-child"){RestartTests(stage);return;}
   if(stage.StartsWith("startup-")){StartupTests(stage);Quit();return;}
   if(stage=="fresh"||stage=="restored"){Fresh(stage);Quit();return;}
   if(stage=="placement"){CheckPlacement();Quit();return;}
   if(stage=="light"||stage=="again"){LightTests(stage);Quit();return;}
   if(stage=="try-guide"){
    OpenGuide();
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(3)};
    timer.Tick+=(s,e)=>Quit();timer.Start();Tour.Finished+=(s,e)=>Application.Current.Dispatcher.BeginInvoke(new Action(Quit));return;
   }
   if(stage.StartsWith("tour")||stage=="update"){ReleaseTests(stage);Quit();return;}
   var w=Cards.Last();var body=w.Body;
   TestStartup();
   if(stage=="colors"||stage=="single"||stage=="saved"||stage=="custom"||stage=="v17"){
    ColorTests(stage);Quit();return;
   }
   if(stage=="upgrade"){
    Assert(File.Exists(Data.FileName+".before-1.12"),"upgrade creates snapshot");
    Assert(Host.Board.Trash.Count==0&&Cards.Count==8&&SlimRail,"load prior settings and all notes");
    Assert(Cards[4].Model.Lines.First().Last().Text.Contains("Запомнить")&&Cards[4].Model.Pinned,"old rich text and pin preserved");
    Assert(Cards[6].Model.Hidden&&!Cards[6].Model.Draft,"old hidden blank preserved");
    Changed();Flush();
   }else if(stage=="four"){
    Assert(Cards.Count==8&&SlimRail&&Host.Board.TextSize==16,"stage 4 uses 1.7 persisted notes");
    var count=Cards.Count;
    for(int k=0;k<3;k++){
     New(k);var fresh=Cards.Last();fresh.UpdateLayout();Assert(fresh.Body.IsKeyboardFocusWithin,"new note starts in body");
     Click(fresh.CloseBtn);
    }
    Assert(Cards.Count==count&&Host.Board.Trash.Count==0,"closing untouched drafts does not add blank records");
    Host.OpenPanel(true);var m=Host.CurrentMenu;Snap(m,"quick17");
    Assert(!Buttons(m).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b).StartsWith("Пустая заметка")),"no empty recent items");
    Cards[1].Conceal();Pick(m,"Все заметки");Pick(m,"Фильтры");Pick(m,"Скрытые");var total=m.Results.Children.Count;
    Pick(m,"Миниатюры");Assert(m.Results.Children.Count==total&&total==3&&total==Cards.Count(n=>n.Model.Hidden),"hidden status survives view switch");
    Pick(m,"Голубой");m.Search.Text="встреча";Pick(m,"Список");
    Assert(m.Search.Text=="встреча"&&m.Results.Children.Count==1&&m.Results.Children[0] is Button,"search and color retained");
    Pick(m,"Сбросить");Pick(m,"Пустые");Assert(m.Results.Children.Count==1,"existing blank accessible separately");
    Pick(m,"Сбросить");m.Dismiss();
    var n=Cards[6];n.Reveal();n.Heading.Focus();Snap(n,"heading17");
    Assert(!n.FormatBar.IsVisible,"formatting toolbar hidden during heading edit");
    n.Body.Focus();n.UpdateLayout();
    var pos1=new Rect(n.Bell.TranslatePoint(new Point(),n),n.Bell.RenderSize);
    var pos2=new Rect(n.Grip.TranslatePoint(new Point(),n),n.Grip.RenderSize);
    Assert(!pos1.IntersectsWith(pos2)&&n.FormatBar.IsVisible,"resize and bell separate");
    Assert(n.Pin.Focusable&&n.CloseBtn.Focusable&&n.More.Focusable&&n.NewBtn.Focusable,"focusable title controls");
    var h=n.Model.H;var width=n.Model.W;
    n.Fold();Snap(n,"folded");Assert(n.Height<=82&&n.Model.Folded&&n.Model.H==h,"fold keeps expanded bounds");
    n.Fold();n.UpdateLayout();Assert(n.Height==h+46&&n.Width==width+46,"unfold restores size");
    n.Model.Category="Работа";n.Body.AppendText("Проверить макеты");
    Click(n.More);m=Host.CurrentMenu;Pick(m,"Прозрачность");Pick(m,"10%");m.Dismiss();
    Assert(n.Model.Transparency==10,"opacity setting");
    Host.List();m=Host.CurrentMenu;Pick(m,"Фильтры");Pick(m,"Категории");Pick(m,"Работа");Snap(m,"category");
    Assert(m.Results.Children.Count==1&&m.Results.Children[0] is Button,"category filter");
    Pick(m,"Сбросить");Pick(m,"Настройки");Pick(m,"Оформление");Pick(m,"Тёмная тема");Snap(m,"dark-settings");
    Pick(m,"Назад");Pick(m,"Общие");Pick(m,"Анимация");Pick(m,"Назад");Pick(m,"Назад");Snap(m,"dark-list");
    Assert(Host.Dark&&Host.Board.ReduceMotion,"dark theme and reduced motion");m.Dismiss();
    var d=Cards[0];d.Reveal();d.Body.Focus();Snap(d,"dark");
    var marker=((InlineUIContainer)((Paragraph)d.Body.Document.Blocks.FirstBlock).Inlines.FirstInline).Child;
    var state=d.Body.Snapshot()[0][0].Marker;KeyPress(marker,Key.Space);
    Assert(marker.Focusable&&state!=d.Body.Snapshot()[0][0].Marker,"keyboard task toggle");KeyPress(marker,Key.Space);
    var prev=Cards[1];prev.Model.Repeat=1;prev.Model.RepeatAnchor=prev.Model.Due=DateTime.UtcNow.AddMinutes(-2).Ticks;
    prev.Conceal();Tick();
    var popup=Application.Current.Windows.OfType<Surface>().First(v=>v.Title=="Напоминание");Snap(popup,"reminder17");
    Assert(!popup.ShowActivated&&prev.Model.Hidden&&!prev.IsVisible&&prev.Model.Due>DateTime.UtcNow.AddHours(23).Ticks,"repeating alert does not unhide note");
    Pick(popup,"Через 10 минут");Assert(prev.Model.Hidden&&Math.Abs((new DateTime(prev.Model.Due)-DateTime.UtcNow).TotalMinutes-10)<.1,"snooze does not reveal note");
    Host.List();m=Host.CurrentMenu;Pick(m,"Настройки");Pick(m,"Напоминания");Pick(m,"Открывать при напоминании");m.Dismiss();
    prev.Model.Due=DateTime.UtcNow.AddSeconds(-5).Ticks;Tick();
    Assert(prev.IsVisible&&!prev.Model.Hidden,"opt-in reminder opens note");
    Pick(Application.Current.Windows.OfType<Surface>().First(v=>v.Title=="Напоминание"),"Через 10 минут");
    Assert(prev.Model.Hidden&&!prev.IsVisible,"opt-in snooze restores hidden state");
    Host.Board.OpenOnReminder=false;
    var monthly=new Card{Repeat=3,RepeatAnchor=new DateTime(2026,1,31,9,0,0,DateTimeKind.Local).ToUniversalTime().Ticks};
    var feb=new DateTime(NextDue(monthly,new DateTime(2026,2,2,12,0,0,DateTimeKind.Utc)),DateTimeKind.Utc).ToLocalTime();
    Assert(feb.Month==2&&feb.Day==28,"monthly recurrence handles month end");
    var p0=new Point(n.Model.X,n.Model.Y);AlignNotes();AlignNotes(true);
    Assert(Math.Abs(n.Model.X-p0.X)<2&&Math.Abs(n.Model.Y-p0.Y)<2,"undo alignment");
    n.Reveal();n.Fold();Host.Delete(n);Assert(Host.Board.Trash.Count==1&&!Cards.Contains(n),"move to trash");
    Host.List();m=Host.CurrentMenu;Pick(m,"Корзина");Snap(m,"trash");Pick(m,"Восстановить");
    Assert(Cards.Last().Model.Category=="Работа"&&Cards.Last().Model.Folded&&Host.Board.Trash.Count==0,"restore metadata from trash");
    Recycle(Cards.Last());UndoDelete();Assert(Cards.Count==count,"undo delete");
    Recycle(Cards.Last());Changed();Flush();
   }else if(stage=="five"){
    Assert(Host.Dark&&Host.Board.ReduceMotion&&Host.Board.Trash.Count==1,"persistent trash and theme");
    UndoDelete();var n=Cards.Last();Snap(n,"folded-after");
    Assert(n.Model.Folded&&n.Model.Category=="Работа"&&n.Model.Transparency==10&&n.Model.Lines[0][0].Text.Contains("Проверить"),"fold, opacity, category, contents after restart");
    n.Fold();n.UpdateLayout();Assert(n.Height>=190,"unfold restored window");
    n.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
     var a=Application.Current.Windows.OfType<Surface>().First(v=>v.Title=="Напоминание");Pick(a,"Неделя");Snap(a,"alarm17");Pick(a,"Установить");
    }));
    n.Alarm();Assert(n.Model.Repeat==2&&n.Model.Due>DateTime.UtcNow.Ticks,"weekly reminder via UI");
   }else if(stage=="practice"){
    Action<string> trace=s=>File.AppendAllText(Path.Combine(Dir,"gesture.log"),s+"\n");
    Host.Dock.AddHandler(UIElement.PreviewMouseDownEvent,new MouseButtonEventHandler((sender,e)=>trace("down "+e.GetPosition(Host.Dock))),true);
    Host.Dock.AddHandler(UIElement.PreviewMouseMoveEvent,new MouseEventHandler((sender,e)=>{if(e.LeftButton==MouseButtonState.Pressed)trace("move "+e.GetPosition(Host.Dock)+" color "+pull?.Color+" released "+pull?.Detached);}),true);
    Host.Dock.AddHandler(UIElement.PreviewMouseUpEvent,new MouseButtonEventHandler((sender,e)=>trace("up "+e.GetPosition(Host.Dock)+" notes "+Cards.Count)),true);
    Host.Dock.LostMouseCapture+=(s,e)=>trace("lost capture");
    Host.Dock.Deactivated+=(s,e)=>trace("inactive");
    File.WriteAllText(Path.Combine(Dir,"ready.txt"),"Ready");
    var closeTimer=new DispatcherTimer{Interval=TimeSpan.FromMinutes(4)};
    closeTimer.Tick+=(s,e)=>{closeTimer.Stop();Quit();};closeTimer.Start();
    return;
   }
   if(stage=="one"){
    var legacy=new Board{DockX=150,DockY=320};
    legacy.Notes.Add(new Card{Title="Личная заметка",W=380,H=280,Color=4,Pinned=true,X=66,Y=99}.Line("Текст","checked"));
    legacy.Notes.Add(new Card{W=410,H=253,Hidden=true});
    Assert(UpgradeLayout(legacy)&&!UpgradeLayout(legacy),"upgrade only once");
    var saved=legacy.Notes[0];
    Assert(saved.W==300&&saved.H==192&&saved.X==66&&saved.Y==99&&saved.Pinned&&saved.Color==4&&saved.Lines[0][0].Marker=="checked","keep content, coordinates and pin on upgrade");
    Assert(legacy.Notes[1].W==410&&legacy.Notes[1].H==253&&legacy.Notes[1].Hidden,"keep custom dimensions");
    Assert(Cards.Count==5,"first start");
    Assert(Cards.Select(n=>new WindowInteropHelper(n).Handle).Distinct().Count()==5&&Cards.All(n=>new WindowInteropHelper(n).Handle!=IntPtr.Zero),"five separate native window handles");
    for(int i=0;i<5;i++)Snap(Cards[i],"card"+i);
    Assert(Cards.All(HasToolbar),"all five toolbars visible on startup");
    Assert(Cards.All(n=>n.Band.ActualHeight==34&&n.Dots.IsVisible),"consistent 34 px headers with center grip");
    Assert(Cards.Any(n=>!n.IsActive&&!n.Sheet.IsMouseOver&&!n.Model.Pinned&&HasToolbar(n)&&!n.FormatBar.IsVisible),"inactive unpinned note shows only upper toolbar without hover");
    Snap(Host.Dock,"dock");
    Assert(Host.Board.DockStyle==Rail&&!Host.Dock.Topmost&&!Host.Board.RailTopmost&&Host.Board.PaperSound,"rail stays behind active windows");
    var earlier=new Board{TextSize=15,RailTopmost=true};
    earlier.Notes.Add(new Card{Landscape=true,W=266,H=227,Example=true}.Line("Проверка"));
    ApplyComfort(earlier);Assert(!earlier.RailTopmost&&earlier.TextSize==16&&!earlier.Notes[0].Landscape&&earlier.Notes[0].Lines[0][0].Text=="Проверка","upgrade old settings without removing text");
    var tasks=Cards[0];
    tasks.Activate();tasks.Body.Focus();Snap(tasks,"tasks");
    var paragraph=(Paragraph)tasks.Body.Document.Blocks.FirstBlock;
    var checkedBox=(InlineUIContainer)paragraph.Inlines.FirstInline;
    var firstRun=(Run)paragraph.Inlines.LastInline;
    Assert((paragraph.TextDecorations==null||paragraph.TextDecorations.Count==0)&&firstRun.TextDecorations?.Count==1&&tasks.Body.Snapshot()[0].Last().Style==0,"strike only the checked text, no checkbox or stored manual strike");
    Action toggle=()=>checkedBox.Child.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
    toggle();tasks.UpdateLayout();
    Assert(firstRun.TextDecorations==null||firstRun.TextDecorations.Count==0,"automatic strike removed");
    toggle();tasks.UpdateLayout();
    Assert(firstRun.TextDecorations?.Count==1,"automatic strike restored");
    Assert(tasks.Body.Scroll!=null&&tasks.Body.Scroll.IsVisible&&tasks.Body.Scroll.ActualWidth==10,"thin scroll host when needed");
    tasks.Body.ScrollToEnd();Snap(tasks,"tasks-end");
    Assert(tasks.Body.VerticalOffset>0,"scrolling to last task");
    tasks.Body.ScrollToHome();
    for(int edge=0;edge<4;edge++){
     Host.Board.Edge=edge;DrawDock();Snap(Host.Dock,"rail"+edge);
     Assert((edge%2==0?Host.Dock.Height:Host.Dock.Width)==184+46,"slim rail length "+edge);
     Assert(Tabs.All(t=>t.ActualHeight==32&&t.ActualWidth+((TranslateTransform)t.RenderTransform).X==10),"slim rail at rest "+edge);
     ExpandRail(2);WaitForSlide();Snap(Host.Dock,"hover"+edge);
     Assert(Tabs.Select((t,i)=>t.ActualWidth+((TranslateTransform)t.RenderTransform).X==(i==2?58:39)).All(b=>b),"expanded sheets "+edge);
     ExpandRail(-2);WaitForSlide();
     Assert(Tabs.All(t=>t.ActualWidth+((TranslateTransform)t.RenderTransform).X==10),"tabs collapse after hover "+edge);
     var a=Ui.Work(Host.Dock.Left,Host.Dock.Top,Host.Dock.Width,Host.Dock.Height);
     double x=Host.Dock.Left+23,y=Host.Dock.Top+23;
     var starts=new[]{new Point(x+5,y+92),new Point(x+92,y+5),new Point(x+53,y+92),new Point(x+92,y+53)};
     var normal=new[]{new Vector(1,0),new Vector(0,1),new Vector(-1,0),new Vector(0,-1)}[edge];
     var origin=starts[edge];BeginPull(origin,edge);
     var land=Landing(origin+normal*5,a);
     Assert(new[]{land.X-a.Left,land.Y-a.Top,a.Right-land.X-300,a.Bottom-land.Y-192}[edge]>=47,"keep header clear at edge "+edge);
     Track(origin+normal*25);Assert(pull!=null&&!pull.Detached&&pull.Ghost.IsVisible,"attached curl "+edge);
     Snap(pull.Ghost,"curl"+edge);
     Track(origin+normal*90);Assert(pull.Detached,"release threshold "+edge);
     CancelPull();Assert(pull==null&&Cards.Count==5,"cancel drag "+edge);
     BeginPull(origin,edge);FinishPull(origin+normal*22);
     Assert(Cards.Count==5&&pull==null,"short pull returns to stack "+edge);
    }
    File.WriteAllBytes(Path.Combine(Dir,"rustle.wav"),PaperSound.Wave());
    SwitchDock(ClassicRail);Snap(Host.Dock,"classic");Snap(w,"classic-header");
    Assert(Host.Dock.Width==308+46&&w.Band.ActualHeight==34&&w.Dots.IsVisible,"original rail and toolbar available");
    for(int j=0;j<3;j++){
     SwitchDock(j);Snap(Host.Dock,"dock"+j);
     Assert(Host.Dock.Sheet.ActualWidth==PanelWidth(j),"dock width "+j);
    }
    SwitchDock(0);
    var demo=new NoteWindow(new Card{Title="Планы на выходные",Color=0,W=300,H=192}.Line("Утром поехать на озеро.").Line("Взять плед и термос","box").Line("Купить свежий хлеб","box"));
    demo.ShowActivated=false;demo.Show();
    for(int j=0;j<Families.Length;j++){
     SetType(j,15);demo.ApplyType();Snap(demo,"font"+j);
     Assert(demo.Heading.FontFamily.Source==Families[j]&&demo.Body.Document.FontSize==15,"font option "+j);
    }
    SetType(0,16);demo.ApplyType();demo.Activate();demo.Heading.Focus();
    var title=demo.Heading;
    title.Text="Проверить все работы на столе";title.CaretIndex=title.Text.Length;Snap(demo,"heading-edit");
    Assert(title.LineCount==2&&title.HorizontalOffset==0&&title.Opacity==1&&title.ViewportHeight>=title.ExtentHeight-1,"two visible lines while typing");
    title.CaretIndex=0;KeyPress(title,Key.Down);
    Assert(title.IsKeyboardFocused,"down stays inside wrapped heading");
    title.CaretIndex=title.Text.Length;KeyPress(title,Key.Enter);Snap(demo,"heading-body");
    Assert(demo.Body.IsKeyboardFocused&&title.HorizontalOffset==0&&demo.Body.ActualHeight>=demo.Body.Document.LineHeight,"enter moves to body with enough room");
    tasks.Activate();Snap(demo,"heading");
    Assert(title.HorizontalOffset==0&&title.VerticalOffset==0&&title.Opacity==0,"heading starts at first letter after blur");
    demo.Activate();title.Focus();title.Text=string.Concat(Enumerable.Repeat("Очень длинный заголовок без потери текста. ",10));
    title.CaretIndex=title.Text.Length;title.ScrollToEnd();Snap(demo,"heading-long-edit");
    Assert(title.LineCount>title.MaxLines&&title.HorizontalOffset==0&&demo.Body.ActualHeight>=demo.Body.Document.LineHeight,"long heading limited without covering body");
    tasks.Activate();Snap(demo,"heading-long");
    Assert(title.Text==demo.Model.Title&&title.Text.Length>400,"long title saved in full");
    demo.Activate();title.Focus();title.Text=new string('Ш',70);demo.Width=238+2*Surface.Pad;demo.Height=144+2*Surface.Pad;Snap(demo,"heading-small-edit");
    Assert(title.LineCount>1&&title.HorizontalOffset==0&&demo.Body.ActualHeight>=demo.Body.Document.LineHeight,"unbroken title at minimum dimensions");
    tasks.Activate();Snap(demo,"heading-small");
    demo.Width=300+2*Surface.Pad;demo.Height=192+2*Surface.Pad;
    title.Text="Проверить все работы на столе";demo.UpdateLayout();
    demo.Width=485+2*Surface.Pad;demo.UpdateLayout();
    Assert(title.LineCount==1&&title.ActualHeight<35,"heading shrinks to one line after widening");
    demo.Width=300+2*Surface.Pad;demo.UpdateLayout();
    Assert(title.LineCount==2&&title.HorizontalOffset==0,"title rewraps after narrowing");
    demo.Hide();SetType(0,15);
    var blue=new NoteWindow(new Card{Title="Проверить все работы на столе",Color=2,W=300,H=192}.Line(""));
    SetType(0,16);blue.ApplyType();blue.ShowActivated=false;blue.Show();Snap(blue,"fixed");
    Assert(blue.Heading.LineCount==2&&blue.Heading.HorizontalOffset==0&&blue.Heading.ActualHeight>45,"saved title wraps on initial layout");
    blue.Hide();SetType(0,15);
    Host.OpenPanel(true);var m=Host.CurrentMenu;Snap(m,"quick");
    Assert(m.Sheet.ActualWidth==272&&m.Sheet.ActualHeight==248,"compact quick menu dimensions");
    Assert(Buttons(m).Count()==9,"quick menu and three recent notes");
    Pick(m,"Все заметки");Snap(m,"library");
    Assert(m.Results.Children.Count==5,"library with all five notes");
    m.Search.Text="ПОСУДУ короткого";Assert(m.Results.Children.Count==1&&(string)((Button)m.Results.Children[0]).Tag==w.Model.Id,"multi-word search across formatting");
    m.Search.Text="съемки";Assert(m.Results.Children.Count==1&&m.Results.Children[0] is Button,"search with ё");
    m.Search.Text="нет такого";Assert(m.Results.Children[0] is StackPanel,"empty results");
    KeyPress(m,Key.Escape);Assert(m.Search.Text==""&&m.IsVisible,"escape clears search");
    m.Search.Text="текст";Pick(m,"Очистить поиск");Pick(m,"Фильтры");Pick(m,"Закреплённые");Assert(m.Results.Children.Count==2,"pin filter");
    Pick(m,"Все");Pick(m,"Миниатюры");Snap(m,"tiles");
    Pick(m,"Жёлтый");Assert(m.Results.Children.Count==1&&m.Results is WrapPanel,"color filter");
    Pick(m,"Список");Pick(m,"Настройки");Snap(m,"settings");
    Pick(m,"Оформление");Pick(m,"Шрифт");Snap(m,"fonts");Pick(m,"Назад");Pick(m,"Назад");Pick(m,"Назад");Pick(m,"Действия на столе");Snap(m,"visibility");
    Pick(m,"Назад");Pick(m,"Назад");m.UpdateLayout();Assert(Buttons(m).Count()==9,"back to quick menu");
    m.Dismiss();
    w.Activate();body.Focus();Snap(w,"editing");
    Assert(HasToolbar(w)&&w.FormatBar.IsVisible,"both toolbars while editing");
    w.Width=390+2*Surface.Pad;w.UpdateLayout();
    Func<Button,Point> center=b=>b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),w.Sheet);
    var icons=new[]{w.NewBtn,w.Pin,w.More,w.CloseBtn}.Select(center).ToArray();
    Assert(icons.Zip(new[]{23,303,335,367},(p,x)=>Math.Abs(p.X-x)<=1&&Math.Abs(p.Y-19)<=1).All(ok=>ok),"reference toolbar spacing and button order");
    Assert(w.Band.ActualHeight==34&&w.Band.ActualWidth==388&&w.Band.Opacity>0,"full width tinted toolbar");
    for(int c=0;c<5;c++){
     w.Model.Color=c;w.Paint();Snap(w,"header"+c);
     Assert(w.Band.Background!=null&&w.Band.Opacity>0,"toolbar color "+c);
    }
    w.Model.Color=0;w.Paint();
    Assert(body.Snapshot()[0].Any(p=>p.Style==16),"highlight");
    Assert(Cards[0].Body.Snapshot()[0][0].Marker=="checked","checklist");
    w.Heading.Text="Русский текст ⛄";body.Document.Blocks.Clear();
    var first=new Paragraph(new Run("Запомнить после перезапуска"));body.Document.Blocks.Add(first);
    body.Selection.Select(first.ContentStart,first.ContentEnd);
    body.Format(1);body.Format(2);body.Format(4);body.Format(8);body.Format(16);
    Assert(body.Snapshot()[0][0].Style==31,"all five styles");
    body.CaretPosition=first.ContentEnd;body.Toggle("box");
    Assert(body.Snapshot()[0][0].Marker=="box","add task");
    var box=(InlineUIContainer)first.Inlines.FirstInline;
    box.Child.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent});
    Assert(body.Snapshot()[0][0].Marker=="checked","click task");
    Click(w.Pin);Assert(w.Topmost,"pin");
    w.Put(71,75,388,288);w.UpdateLayout();w.Remember();
    w.Model.Color=3;w.Paint();w.Model.Due=DateTime.UtcNow.AddDays(1).Ticks;w.RefreshAlarm();Changed();
    Cards[1].Conceal();
    Assert(!Cards[1].IsVisible,"hide");
    var panel=(StackPanel)Host.Dock.Root.Children[0];
    Click((Button)panel.Children[3]);
    Assert(Cards.Count==6&&Cards.Last().Model.Color==2&&Host.Board.Selected==2,"create blue note directly from dock");
    Cards.Last().Heading.Text="Проверка";Cards.Last().Body.AppendText("Новая заметка");
    Snap(Cards.Last(),"new");
    w.UpdateLayout();Assert(!w.IsActive&&HasToolbar(w)&&!w.FormatBar.IsVisible,"upper toolbar stays visible after focus change");
    Flush();
    Assert(File.Exists(Data.Backup),"backup");
    SetType(4,14);SwitchDock(1);
    Changed();Flush();
   }else if(stage=="two"){
    Assert(Host.Board.Typeface==4&&Host.Board.TextSize==14&&Host.Board.DockStyle==1,"style preferences after restart");
    Assert(w.Model.W==300&&w.Model.H==192,"compact new note size");
    Assert(Cards.Count==6&&w.Model.Title=="Проверка"&&w.Model.Lines[0][0].Text=="Новая заметка","new note persisted");
    w=Cards[4];body=w.Body;
    Assert(w.Model.Title=="Русский текст ⛄","Russian title");
    Assert(w.Model.Color==3&&w.Topmost,"pin and color");
    Assert(Math.Abs(w.Left+23-71)<2&&Math.Abs(w.Top+23-75)<2&&Math.Abs(w.Width-46-388)<2&&Math.Abs(w.Height-46-288)<2,"window size and position");
    Assert(w.Model.Due>DateTime.UtcNow.Ticks,"reminder");
    Assert(Cards[1].Model.Hidden&&!Cards[1].IsVisible,"hidden");
    var line=body.Snapshot()[0];
    Assert(line[0].Marker=="checked"&&line[1].Text=="Запомнить после перезапуска"&&line[1].Style==31,"rich text after restart");
    Cards[1].Reveal();Assert(Cards[1].IsVisible,"restore");
    Cards[1].UpdateLayout();Assert(Cards.All(HasToolbar),"all toolbars after restart and restore");
    var scratch=new Store(Path.Combine(Dir,"bad"));scratch.Save(Host.Board);scratch.Save(Host.Board);
    File.WriteAllText(scratch.FileName,"{!");bool recovered;
    var restored=scratch.Load(out recovered);
    Assert(recovered&&restored.Notes.Count==6,"recover after corruption");
    w.Model.Due=DateTime.UtcNow.AddMinutes(-1).Ticks;Host.Tick();
    Assert(w.Model.Due==0&&Application.Current.Windows.OfType<Surface>().Any(s=>s.Title=="Напоминание"),"overdue reminder");
    body.CaretPosition=body.Document.ContentEnd.GetInsertionPosition(LogicalDirection.Backward);
    body.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
    Assert(body.Snapshot().Count==2&&body.Snapshot()[1][0].Marker=="box","next task on Enter");
    body.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
    Assert(!body.Snapshot()[1].Any(p=>p.Marker!=null),"Enter ends empty list");
    var before=Cards[1].Model.Hidden;
    Cards[1].Close();
    Assert(!before&&Cards[1].Model.Hidden,"Alt+F4 hides note");
    Host.List();
    Assert(Host.CurrentMenu.IsVisible,"note list");
    Pick(Host.CurrentMenu,"Миниатюры");Host.CurrentMenu.Dismiss();
    SwitchDock(Rail);
    var rect=SystemParameters.WorkArea;
    var mid=new Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2);
    BeginPull(new Point(mid.X,rect.Bottom-5),-1);
    FinishPull(new Point(rect.Left+5,mid.Y));
    Assert(Host.Board.Edge==0,"drag grip to left");
    var start=new Point(rect.Left+29,mid.Y);
    BeginPull(start,3);FinishPull(mid);
    var dropped=Cards.Last();
    Assert(Cards.Count==7&&dropped.Model.Color==3&&dropped.IsVisible,"drop pink note");
    Assert(Math.Abs(dropped.Left+23-mid.X+150)<2&&Math.Abs(dropped.Top+23-mid.Y+21)<2,"drop under cursor");
    BeginPull(start,1);FinishPull(start);
    Assert(Cards.Count==8&&Cards.Last().Model.Color==1,"click creates green note");
    Host.Board.PaperSound=false;Host.Board.Edge=2;Host.Board.EdgeOffset=.2;DrawDock();Changed();Flush();
   }else if(stage=="three"){
    Assert(Host.Board.DockStyle==Rail&&Host.Board.Edge==2&&Math.Abs(Host.Board.EdgeOffset-.2)<.001&&!Host.Board.PaperSound,"restored side, offset and sound preference");
    Assert(Cards.Count==8&&Cards[6].Model.Color==3,"dropped note survives restart");
    Assert(Host.NoteMenu.Ordered().First()==Cards.Last(),"recent note after restart");
    Host.List();var m=Host.CurrentMenu;
    Assert(m.Results is WrapPanel,"grid view retained after restart");
    Pick(m,"Список");Snap(m,"longlist");
    Pick(m,"Настройки");Snap(m,"railsettings");Pick(m,"Общие");Pick(m,"Звук отрыва");
    Assert(Host.Board.PaperSound,"sound from settings");Pick(m,"Звук отрыва");
    Pick(m,"Назад");Pick(m,"Рабочий стол");Pick(m,"Панель создания");Snap(m,"style-list");Pick(m,"Отрывные листки");
    Assert(Host.Board.DockStyle==ClassicRail,"switch to classic from settings");
    Pick(m,"Панель создания");Pick(m,"Узкие язычки");Pick(m,"Назад");Pick(m,"Назад");Pick(m,"Фильтры");
    Assert(SlimRail&&Host.Board.Edge==2&&Math.Abs(Host.Board.EdgeOffset-.2)<.001,"restore slim rail without losing position");
    Pick(m,"Скрытые");Assert(m.Results.Children.Count==1,"hidden filter");
    Click((Button)m.Results.Children[0]);Assert(Cards[1].IsVisible&&Host.CurrentMenu==null&&Host.NoteMenu.Ordered().First()==Cards[1],"restore hidden note and update recents");
    Host.OpenPanel(true);Pick(Host.CurrentMenu,"На столе");Pick(Host.CurrentMenu,"Скрыть пустые");
    Assert(Cards.Count(n=>n.Model.Hidden)==2&&Cards.All(n=>!n.Model.Hidden||n.Model.Due==0),"hide two empty notes");
    Host.OpenPanel(true);Pick(Host.CurrentMenu,"На столе");Pick(Host.CurrentMenu,"Показать все");
    Assert(Cards.Where(n=>!Empty(n.Model)).All(n=>n.IsVisible&&!n.Model.Hidden)&&Cards.Count(n=>n.Model.Hidden)==2,"show all preserves hidden blanks");
    Host.List();m=Host.CurrentMenu;m.Search.Text="Новая заметка";m.UpdateLayout();m.FocusSearch();KeyPress(m,Key.Enter);
    Assert(Host.CurrentMenu==null&&Host.NoteMenu.Ordered().First()==Cards[5],"enter opens search result");
    var target=Cards[6];target.Reveal();target.UpdateLayout();
    Click(target.More);m=Host.CurrentMenu;Snap(m,"note-mixed");
    Assert(m.Owner==target&&m.Sheet.ActualWidth==268&&Buttons(m).Count()==16,"compact note menu with five colors and eleven commands");
    Pick(m,"Оформление всех заметок");Pick(m,"Шрифт");Snap(m,"note-font");Pick(m,"Calibri");
    Assert(Host.Board.Typeface==1&&Host.CurrentMenu==m&&target.Heading.FontFamily.Source=="Calibri","choose font without nested window");
    Pick(m,"Размер текста");Snap(m,"note-size");Pick(m,"16");
    Assert(Host.Board.TextSize==16&&Host.CurrentMenu==m,"choose size without nested window");
    Pick(m,"Назад");Pick(m,"Все заметки");Pick(m,"Назад");Pick(m,"Голубой");
    Assert(target.Model.Color==2&&Host.CurrentMenu==null,"note menu color");
    SetType(0,16);Click(target.More);Snap(Host.CurrentMenu,"note-menu");
    target.Heading.Text="Встреча в пятницу";Pick(Host.CurrentMenu,"Скрыть заметку");Assert(!target.IsVisible&&target.Model.Hidden,"hide from note menu");
   }
   Quit();
  }catch(Exception e){File.WriteAllText(Path.Combine(Dir,"error.txt"),e.ToString());Quitting=true;Application.Current.Shutdown(1);Environment.ExitCode=1;}
 }
}
}
#endif





using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 public const int Rail=3,ClassicRail=4;
 internal static bool IsRail(int mode)=>mode==Rail||mode==ClassicRail;
 internal static bool TeachingRail=>Tour!=null&&Tour.NeedsRail;
 internal static int PanelMode=>TeachingRail&&!IsRail(Board.DockStyle)?Rail:Board.DockStyle;
 internal static bool SlimRail=>PanelMode==Rail;
 [System.Runtime.InteropServices.DllImport("user32.dll",SetLastError=true)]
 static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
 internal static void LowerRail(){
  if(Quitting||TeachingRail||Dock==null||!IsRail(PanelMode)||Board.RailTopmost||!Dock.IsVisible||pull!=null)return;
  Dock.Topmost=false;
  SendBehindWindows(Dock);
 }
 internal static void RaiseExplicitly(Window w){
  if(w.IsVisible&&!w.Topmost)SetWindowPos(new System.Windows.Interop.WindowInteropHelper(w).Handle,IntPtr.Zero,0,0,0,0,0x0001|0x0002|0x0010|0x0200);
 }
 static void SendBehindWindows(Window window){
  if(window.Topmost||!window.IsVisible)return;
  var handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
  // HWND_BOTTOM, preserving position, size, focus and owner order.
  if(handle!=IntPtr.Zero)SetWindowPos(handle,new IntPtr(1),0,0,0,0,0x0001|0x0002|0x0010|0x0200);
 }
 static int Depth=>SlimRail?58:88;
 static int Length=>SlimRail?PaletteBook.Count*38-6:PaletteBook.Count*60+8;
 static readonly string[] Edges={"Слева","Сверху","Справа","Снизу"};
 static Rect Display=>Work(Board.ScreenX,Board.ScreenY,0,0);
 internal static Rect PullArea(Point p)=>pull!=null&&pull.Area.Contains(p)?pull.Area:Work(p.X,p.Y,0,0);
 internal static Point Landing(Point p,Rect a){
  double x=Clamp(p.X-150,a.Left,a.Right-300),y=Clamp(p.Y-21,a.Top,a.Bottom-192);
  double rx=Dock.Left+Surface.Pad,ry=Dock.Top+Surface.Pad;
  bool vertical=Board.Edge%2==0;
  var rail=new Rect(rx,ry,vertical?Depth:Length,vertical?Length:Depth);
  if(rail.IntersectsWith(new Rect(x,y,300,192))&&a.Contains(new Point(rx+1,ry+1))){
   const double gap=48;
   switch(Board.Edge){
    case 0:x=Math.Max(x,a.Left+gap);break;
    case 1:y=Math.Max(y,a.Top+gap);break;
    case 2:x=Math.Min(x,a.Right-300-gap);break;
    case 3:y=Math.Min(y,a.Bottom-192-gap);break;
   }
  }
  return new Point(Clamp(x,a.Left,a.Right-300),Clamp(y,a.Top,a.Bottom-192));
 }
 static Canvas railCanvas;
 internal static readonly Border[] Tabs=new Border[5];
 static void PositionRail(Rect area){
  bool vert=Board.Edge%2==0;
  double h=vert?Length:Depth,w=vert?Depth:Length;
  if(!TeachingRail){Board.ScreenX=area.Left+area.Width/2;Board.ScreenY=area.Top+area.Height/2;}
  double x=area.Left+(area.Width-w)*(vert?(Board.Edge==0?0:1):Board.EdgeOffset);
  double y=area.Top+(area.Height-h)*(vert?Board.EdgeOffset:(Board.Edge==1?0:1));
  Dock.Width=w+46;Dock.Height=h+46;Dock.Left=Math.Round(x)-Surface.Pad;Dock.Top=Math.Round(y)-Surface.Pad;
  railCanvas.LayoutTransform=new RotateTransform(Board.Edge*90);
  for(int i=0;i<PaletteBook.Count;i++)Canvas.SetTop(Tabs[i],(SlimRail?0:9)+(SlimRail?38:60)*((Board.Edge==1||Board.Edge==2)?PaletteBook.Count-1-i:i));
 }
 static void DrawRail(){
  slimHit=null;
  Array.Clear(Tabs,0,Tabs.Length);
  Dock.Topmost=TeachingRail||Board.RailTopmost;
  Dock.Sheet.Background=null;Dock.Sheet.BorderThickness=new Thickness(0);
  var rail=railCanvas=new Canvas{Width=Depth,Height=Length,ClipToBounds=true};
  Dock.Root.Children.Add(rail);
  if(SlimRail){
   DrawSlimRail(rail);PositionRail(Display);if(TeachingRail)ExpandRail(-1);return;
  }
  for(int c=0;c<PaletteBook.Count;c++){
   int color=c;
   var paper=new Grid{Width=78,Height=50};
   var hue=PaletteBook.Paint(Ui.Colors[color]).Color;
   paper.Children.Add(new Border{Background=PaletteBook.Paint(Dots[color]),CornerRadius=new CornerRadius(0,7,7,0),Margin=new Thickness(0,2,0,0)});
   var face=new Border{Margin=new Thickness(0,0,0,2),Background=new LinearGradientBrush(hue,PaletteBook.Paint(Dots[color]).Color,15),CornerRadius=new CornerRadius(0,7,7,0),BorderThickness=new Thickness(0,1,1,0),BorderBrush=B("#65ffffff")};
   paper.Children.Add(face);
   var edge=new Path{Data=Geometry.Parse("M0 10 Q0 0 3 0 H10 Z"),Width=10,Height=10,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,2),Fill=B("#99ffffff")};
   paper.Children.Add(edge);
   var dots=Icon("GripHorizontal",15);dots.Opacity=.58;dots.RenderTransformOrigin=new Point(.5,.5);dots.RenderTransform=new RotateTransform(90);
   dots.HorizontalAlignment=HorizontalAlignment.Right;dots.Margin=new Thickness(0,0,6,2);paper.Children.Add(new ContentControl{Content=dots,Foreground=PaletteBook.Paint(Inks[color]),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center});
   var tab=Tabs[c]=new Border{Child=paper,Cursor=Cursors.Hand,RenderTransform=new TranslateTransform(-39,0)};
   AutomationProperties.SetName(tab,Names[c]+" стикер");
   tab.MouseEnter+=(s,e)=>{if(pull==null)Slide(tab,true);};
   tab.MouseLeave+=(s,e)=>{if(pull==null||pull.Color!=color)Slide(tab,false);};
   tab.MouseLeftButtonDown+=(s,e)=>StartPull(e,color);
   rail.Children.Add(tab);
  }
  var grip=new Border{Height=Length,Width=12,CornerRadius=new CornerRadius(0,6,6,0),Background=new LinearGradientBrush(B("#DDE6F4").Color,B("#FAFCFF").Color,0),Cursor=Cursors.SizeAll,ToolTip="Перетащите колонку к краю экрана. Правая кнопка — меню"};
  var marks=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  for(int i=0;i<5;i++)marks.Children.Add(new Ellipse{Width=3,Height=3,Fill=B("#8191AB"),Margin=new Thickness(0,2,0,2)});
  grip.Child=marks;grip.MouseLeftButtonDown+=(s,e)=>StartPull(e,-1);rail.Children.Add(grip);
  PositionRail(Display);
 }
 static Border slimHit;
 static void DrawSlimRail(Canvas rail){
  slimHit=new Border{Width=10,Height=Length,Background=B("#01000000"),Cursor=Cursors.SizeAll};
  slimHit.MouseLeftButtonDown+=(s,e)=>StartPull(e,-1);
  rail.Children.Add(slimHit);
  for(int i=0;i<PaletteBook.Count;i++){
   int color=i;
   var face=new Grid{Width=58,Height=32,Opacity=0};
   face.Children.Add(new Border{Background=PaletteBook.Paint(Ui.Colors[i]),CornerRadius=new CornerRadius(0,6,6,0)});
   var grip=Icon("GripHorizontal",15);grip.Opacity=.58;
   grip.RenderTransformOrigin=new Point(.5,.5);grip.RenderTransform=new RotateTransform(90);
   grip.HorizontalAlignment=HorizontalAlignment.Right;grip.Margin=new Thickness(0,0,12,0);
   face.Children.Add(new ContentControl{Content=grip,Foreground=PaletteBook.Paint(Inks[color]),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center});
   face.Children.Add(new Path{Data=Geometry.Parse("M0 10 Q0 0 4 0 H10 Z"),Width=10,Height=10,Fill=B("#ACFFFFFF"),
    VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right});
   var tab=Tabs[i]=new Border{Child=face,Background=PaletteBook.Paint(Dots[i]),CornerRadius=new CornerRadius(0,6,6,0),
    Cursor=Cursors.Hand,RenderTransform=new TranslateTransform(-48,0)};
   AutomationProperties.SetName(tab,Names[i]+" стикер");
   tab.ToolTip=Names[i]+" · Нажмите или потяните на рабочий стол";
   ToolTipService.SetInitialShowDelay(tab,550);
   tab.MouseEnter+=(s,e)=>{if(!TeachingRail)HintOnce(1,"Новый стикер","Нажмите или потяните язычок на рабочий стол.");};
   tab.MouseLeftButtonDown+=(s,e)=>StartPull(e,(Keyboard.Modifiers&ModifierKeys.Shift)!=0?-1:color);
   tab.MouseEnter+=(s,e)=>{if(pull==null)ExpandRail(color);};
   tab.MouseLeave+=(s,e)=>{if(pull==null&&rail.IsMouseOver)ExpandRail(-1);};
   rail.Children.Add(tab);
  }
  rail.MouseEnter+=(s,e)=>{if(pull==null)ExpandRail(-1);};
  rail.MouseLeave+=(s,e)=>{if(pull==null)ExpandRail(-2);};
 }
 // -2 is the resting rail, -1 exposes the sheets between hover targets.
 internal static void ExpandRail(int hot){
  if(!SlimRail||slimHit==null)return;
  bool open=hot!=-2||TeachingRail;
  slimHit.Width=open?39:10;
  var time=TimeSpan.FromMilliseconds(Motion?(open?155:185):0);
  for(int i=0;i<PaletteBook.Count;i++){
   var tab=Tabs[i];if(tab==null)continue;
   var t=(TranslateTransform)tab.RenderTransform;
   double target=!open?-48:hot==i?0:-19;
   var move=new DoubleAnimation(t.X,target,time){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
   t.BeginAnimation(TranslateTransform.XProperty,move);
   tab.Child.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(tab.Child.Opacity,open?1:0,time));
  }
 }
 internal static void Slide(Border tab,bool open){
  if(SlimRail){ExpandRail(open?Array.IndexOf(Tabs,tab):-2);return;}
  var t=(TranslateTransform)tab.RenderTransform;double target=open?0:-39;
  t.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(t.X,target,TimeSpan.FromMilliseconds(Motion?(open?145:185):0)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
 }
 internal sealed class PullState {
  internal int Color,StartEdge;
  internal Point Start;
  internal double Offset,Grab;
  internal Rect Area;
  internal Border Tab;
  internal PaperVisual Ghost;
  internal bool Moved,Detached;
 }
 internal static PullState pull;
 static Point ScreenPoint(MouseEventArgs e){
  var p=e.GetPosition(Dock);return new Point(Dock.Left+p.X,Dock.Top+p.Y);
 }
 static void ConnectPull(){
  Dock.PreviewMouseMove+=(s,e)=>{if(pull==null)return;if(e.LeftButton==MouseButtonState.Pressed)Track(ScreenPoint(e));else CancelPull();};
  Dock.PreviewMouseLeftButtonUp+=(s,e)=>{if(pull!=null){e.Handled=true;FinishPull(ScreenPoint(e));}};
  Dock.LostMouseCapture+=(s,e)=>{if(pull!=null&&!Dock.IsMouseCaptured)CancelPull();};
  Dock.Deactivated+=(s,e)=>{if(pull!=null)CancelPull();};
  Dock.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&pull!=null){e.Handled=true;CancelPull();}
   else if(TeachingRail&&e.Key==Key.Escape){e.Handled=true;Tour.End();}
   else if(TeachingRail&&e.Key==Key.Enter){e.Handled=true;Tour.KeyboardAction();}};
  Dock.PreviewMouseRightButtonDown+=(s,e)=>{if(pull!=null){CancelPull();e.Handled=true;}};
 }
 static void StartPull(MouseButtonEventArgs e,int c){
  if(e.ChangedButton!=MouseButton.Left||!IsRail(PanelMode))return;
  if(TeachingRail&&c<0){e.Handled=true;return;}
  e.Handled=true;CancelPull();Dock.Activate();Dock.Focus();
  var p=ScreenPoint(e);
  if(!Dock.CaptureMouse())return;
  BeginPull(p,c);
 }
 internal static void BeginPull(Point p,int c){
  if(TeachingRail)Tour.HideHint();
  var a=Display;
  pull=new PullState{Color=c,Start=p,StartEdge=Board.Edge,Offset=Board.EdgeOffset,Area=a,
   Grab=Board.Edge%2==0?p.Y-Dock.Top-23:p.X-Dock.Left-23,Tab=c<0?null:Tabs[c]};
  if(c>=0)Slide(Tabs[c],true);
 }
 static void MoveRail(Point p){
  var a=Work(p.X,p.Y,0,0);
  var d=new[]{Math.Abs(p.X-a.Left),Math.Abs(p.Y-a.Top),Math.Abs(p.X-a.Right),Math.Abs(p.Y-a.Bottom)};
  var edge=Array.IndexOf(d,d.Min());
  if(d[Board.Edge]<=d[edge]+16)edge=Board.Edge;
  bool vert=edge%2==0;
  double off=vert?p.Y-a.Top:p.X-a.Left;
  double grab=(edge%2==pull.StartEdge%2)?pull.Grab:Length/2;
  Board.Edge=edge;Board.EdgeOffset=Clamp((off-grab)/Math.Max(1,(vert?a.Height:a.Width)-Length),0,1);
  PositionRail(a);
 }
 static double Inward(Point p,PullState d){
  switch(d.StartEdge){case 0:return p.X-d.Start.X;case 1:return p.Y-d.Start.Y;case 2:return d.Start.X-p.X;default:return d.Start.Y-p.Y;}
 }
 internal static void Track(Point p){
  var d=pull;if(d==null)return;
  if(!d.Moved&&(p-d.Start).Length<5)return;
  d.Moved=true;
  if(d.Color<0){MoveRail(p);return;}
  double amount=Inward(p,d);
  if(!d.Detached&&amount>=48){
   d.Detached=true;Slide(d.Tab,false);PaperSound.Play();
  }
  if(!Motion)return;
  if(d.Ghost==null){
   d.Ghost=new PaperVisual(d.Color);
   d.Ghost.SetPosition(d.Start,p,d.StartEdge,amount,d.Detached);d.Ghost.Show();
  }else d.Ghost.SetPosition(d.Start,p,d.StartEdge,amount,d.Detached);
 }
 static void Release(PullState d){
  pull=null;
  if(Dock.IsMouseCaptured)Dock.ReleaseMouseCapture();
  d.Ghost?.Close();
  if(TeachingRail)Tour.ResumeHint();
  if(d.Tab!=null)Slide(d.Tab,false);
  else if(SlimRail)ExpandRail(-2);
 }
 internal static void CancelPull(){
  var d=pull;if(d==null)return;Release(d);
  if(d.Color<0){Board.Edge=d.StartEdge;Board.EdgeOffset=d.Offset;PositionRail(d.Area);}
 }
 internal static void FinishPull(Point p){
  Track(p);var d=pull;if(d==null)return;
  Release(d);
  if(d.Color<0){if(d.Moved){Changed();Flush();}else List();return;}
  if(Tour!=null&&Tour.WaitingForReturn){RestoreHub();return;}
  if(Tour!=null&&Tour.Step==0){
   if(!d.Moved){Tour.ClickSheet(d.Color);return;}
   if(d.Detached&&Inward(p,d)>=14){
    var area=Work(p.X,p.Y,0,0);
    if(area.Contains(p))Tour.Land(d.Color,Landing(p,area),true);
   }
   return;
  }
  if(!d.Moved){Board.Selected=d.Color;New(d.Color);return;}
  if(!d.Detached||Inward(p,d)<14)return;
  var a=Work(p.X,p.Y,0,0);
  if(!a.Contains(p))return;
  Board.Selected=d.Color;
  var landing=Landing(p,a);
  var model=new Card{Color=d.Color,X=landing.X,Y=landing.Y}.Line("");
  CreateNote(model,true);
 }
}
}


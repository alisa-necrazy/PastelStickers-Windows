using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Automation;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace Stickers {
public static class Ui {
 public static string[] Colors,Dots,Inks,Names;
 static readonly System.Collections.Generic.Dictionary<string,string> Night=new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"#252525","#E8EEF9"},{"#222C39","#F0F4FA"},{"#252A32","#EDF2FA"},{"#596778","#B6C5D8"},{"#606D80","#B9C9DB"},
  {"#185D9D","#9ACCFF"},{"#E6F0FF","#29476A"},{"#D6E8FF","#375C87"},{"#FCFDFF","#212936"},{"#FBFCFF","#212936"},
  {"#FCFAFBFF","#FA212936"},{"#F3F6FA","#1A212C"},{"#EEF2F8","#313E50"},{"#E1E6ED","#374456"},{"#E1E7EF","#374456"},
  {"#A73440","#FF9C9C"},{"#CEE9FF","#30567C"},{"#C6E5FF","#30567C"},{"#232F2600","#30FFFFFF"},{"#69766B","#B3C9B6"},
  {"#FFCF61","#74520B"},{"#A2293D31","#B9C7D5"},{"#160071A5","#385670"},{"#68FFFFFF","#374556"}
 };
 public static SolidColorBrush B(string s){
  if(SystemParameters.HighContrast){
   switch(s.ToUpperInvariant()){
    case "#252525":case "#222C39":case "#252A32":case "#596778":case "#606D80":case "#69766B":case "#185D9D":case "#A73440":return SystemColors.WindowTextBrush;
    case "#E1E7EF":case "#E1E6ED":case "#68FFFFFF":case "#232F2600":return SystemColors.WindowTextBrush;
    case "#FCFDFF":case "#FBFCFF":case "#EEF2F8":case "#F3F6FA":case "#E6F0FF":case "#C6E5FF":case "#CEE9FF":return SystemColors.WindowBrush;
   }
  }
  if(Host.Dark&&Night.TryGetValue(s,out var other))s=other;var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));b.Freeze();return b;}
 public static TextBlock Text(string s,double size=16,bool bold=false)=>new TextBlock{Text=s,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,FontSize=size,VerticalAlignment=VerticalAlignment.Center};
 public static StackPanel Row()=>new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
 public static Border Sep()=>new Border{Width=1,Height=22,Background=B("#2C3B372D"),Margin=new Thickness(6,0,6,0)};
 public static FrameworkElement Icon(string name,double size=20,bool fill=false){
  var canvas=new Canvas{Width=24,Height=24};
  var path=new Path{Data=Geometry.Parse(Paths.Data[name]),StrokeThickness=1.75,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
  path.SetBinding(Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(Control),1)});
  if(fill||name=="Ellipsis"||name=="GripHorizontal")path.SetBinding(Shape.FillProperty,new System.Windows.Data.Binding("Stroke"){Source=path});
  canvas.Children.Add(path);
  if(name=="Pin"){canvas.RenderTransformOrigin=new Point(.5,.5);canvas.RenderTransform=new RotateTransform(38);}
  return new Viewbox{Width=size,Height=size,Child=canvas};
 }
 static ControlTemplate template;
 public static Button Btn(object content,string hint,Action action,double width=32,double height=32){
  if(template==null){
   var f=new FrameworkElementFactory(typeof(Border));f.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
   f.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
   var p=new FrameworkElementFactory(typeof(ContentPresenter));
   p.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);p.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
   f.AppendChild(p);template=new ControlTemplate(typeof(Button)){VisualTree=f};
   var t=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};t.Setters.Add(new Setter(Control.BackgroundProperty,B("#15000000")));template.Triggers.Add(t);
  }
  var b=new Button{Content=content,Width=width,Height=height,Focusable=true,ToolTip=hint,Template=template,Cursor=Cursors.Hand};
  b.SetResourceReference(Control.ForegroundProperty,"Ink");
  var ring=new FrameworkElementFactory(typeof(Border));ring.SetValue(Border.BorderThicknessProperty,new Thickness(2));
  ring.SetValue(Border.BorderBrushProperty,B("#3784CC"));ring.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));
  b.FocusVisualStyle=new Style(typeof(Control)){Setters={new Setter(Control.TemplateProperty,new ControlTemplate(typeof(Control)){VisualTree=ring})}};
  var style=new Style(typeof(Button)){Setters={new Setter(Control.BackgroundProperty,Brushes.Transparent)}};
  var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Control.BackgroundProperty,B("#15000000")));style.Triggers.Add(hover);b.Style=style;
  AutomationProperties.SetName(b,hint);ToolTipService.SetInitialShowDelay(b,450);
  b.Click+=(s,e)=>{e.Handled=true;action();};return b;
 }
 public static Button Tool(string name,string hint,Action action,double size=20)=>Btn(Icon(name,size),hint,action);
 public static void At(Grid g,UIElement e,int row){Grid.SetRow(e,row);g.Children.Add(e);}
 public static Rect Work(double x,double y,double w,double h){
  var basis=SystemParameters.WorkArea;
  using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero)){
   double scale=g.DpiX/96.0;
   var screens=Forms.Screen.AllScreens.Select(s=>s.WorkingArea).Select(r=>new Rect(r.X/scale,r.Y/scale,r.Width/scale,r.Height/scale));
   foreach(var area in screens)if(area.Contains(new Point(x+w/2,y+h/2)))return area;
  }return basis;
 }
 public static double Clamp(double x,double min,double max)=>Math.Max(min,Math.Min(max,x));
}
public class Surface:Window {
 public const int Pad=23;
 public Border Sheet;
 public Grid Root;
 public Surface(){
  Switcher.Register(this);WindowStyle=WindowStyle.None;AllowsTransparency=true;ResizeMode=ResizeMode.NoResize;Background=Brushes.Transparent;
  ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.Manual;FontFamily=new FontFamily("Segoe UI");
  Resources["Ink"]=Ui.B("#252525");Foreground=Ui.B("#252525");
  UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  Root=new Grid();Sheet=new Border{CornerRadius=new CornerRadius(15),Margin=new Thickness(Pad),Background=Ui.B("#FBFCFF"),BorderThickness=new Thickness(1),BorderBrush=Ui.B("#68FFFFFF"),Child=Root,
   Effect=new DropShadowEffect{BlurRadius=21,ShadowDepth=6,Direction=270,Color=Color.FromRgb(28,42,66),Opacity=.22}};
  Content=Sheet;
 }
 public void Put(double x,double y,double w,double h){
  var area=Ui.Work(x,y,w,h);
  Width=Math.Min(area.Width,w)+Pad*2;Height=Math.Min(area.Height,h)+Pad*2;
  Left=Ui.Clamp(x,area.Left,area.Right-Width+Pad*2)-Pad;Top=Ui.Clamp(y,area.Top,area.Bottom-Height+Pad*2)-Pad;
 }
 public void MoveByMouse(object s,MouseButtonEventArgs e){
  if(e.LeftButton!=MouseButtonState.Pressed||e.Handled)return;
  var node=e.OriginalSource as DependencyObject;
  while(node!=null&&node!=s){
   if(node is ButtonBase||node is TextBoxBase)return;
   node=node is Visual?VisualTreeHelper.GetParent(node):LogicalTreeHelper.GetParent(node);
  }
  e.Handled=true;DragMove();Put(Left+Pad,Top+Pad,Width-2*Pad,Height-2*Pad);
 }
}
}

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 public static readonly string[] Families={"Segoe UI","Calibri","Trebuchet MS","Cambria","Segoe Print","Segoe Print"};
 public static readonly string[] FontLabels={"Segoe UI","Calibri","Trebuchet MS","Cambria","Segoe Print + Segoe UI","Segoe Print"};
 public static readonly string[] Styles={"Цветные листки","Плюс и список","Круглая кнопка","Узкие язычки","Отрывные листки"};
 public static double PanelWidth(int s)=>s==0?(PaletteBook.Single?112:244):s==1?104:48;
 internal static void ApplyComfort(Board b){
  if(b.ComfortUpdate)return;
  b.ComfortUpdate=true;
  b.RailTopmost=false;
  if(b.Typeface==0&&b.TextSize==15)b.TextSize=16;
  foreach(var n in b.Notes){
   if(n.Landscape&&n.Example&&n.W==266&&n.H==227&&n.Lines.Count<=2)n.H=160;
   n.Landscape=false;
  }
 }
 public static bool UpgradeLayout(Board b){
  if(b.CompactLayout)return false;
  b.CompactLayout=true;b.DockX+=(448-PanelWidth(b.DockStyle))/2;b.DockY+=8;
  foreach(var n in b.Notes){
   var w=n.W;var h=n.H;
   if(w==380&&h==280){n.W=300;n.H=192;}
   else if(w==322&&h==280){n.W=270;n.H=224;}
   else if(w==282&&h==187){n.W=242;n.H=146;}
   else if(w==334&&h==225){n.W=288;n.H=190;}
   else if(w==310&&h==277){n.W=266;n.H=227;}
   else if(w==466&&h==324){n.W=362;n.H=242;}
  }
  return true;
 }
 public static void SetType(int font,int size){
  Board.Typeface=font;Board.TextSize=size;
  foreach(var w in Cards)w.ApplyType();
  Changed();Flush();
 }
 static FrameworkElement Leaf(int c){
  var canvas=new Canvas{Width=24,Height=24};
  canvas.Children.Add(new Path{Fill=PaletteBook.Paint(Dots[c]),Stroke=B(Dark?"#60FFFFFF":"#30000000"),StrokeThickness=.8,Data=Geometry.Parse("M4 1H20Q23 1 23 4V16L16 23H4Q1 23 1 20V4Q1 1 4 1Z")});
  canvas.Children.Add(new Path{Fill=B("#66000000"),Opacity=.47,Data=Geometry.Parse("M16 23V19Q16 16 19 16H23Z")});
  return canvas;
 }
 public static void SwitchDock(int style){
  if(TeachingRail)Tour.End();
  CancelPull();
  double width=PanelWidth(style),x=Dock.Left+Dock.Width/2-width/2,y=Dock.Top+Surface.Pad;
  if(IsRail(Board.DockStyle)){x=Board.DockX;y=Board.DockY;}
  Board.DockStyle=style;
  foreach(var n in Cards)n.ApplyToolbar();
  if(!IsRail(style))Dock.Put(x,y,width,48);
  DrawDock();RememberDock();Changed();Flush();
 }
 public static void DrawDock(){
  Dock.Opacity=1;
  int mode=PanelMode;
  Dock.Root.Children.Clear();
  if(IsRail(mode)){DrawRail();return;}
  Dock.Topmost=false;
  Dock.Sheet.BorderThickness=new Thickness(1);
  Dock.Sheet.CornerRadius=new CornerRadius(mode==2?24:16);
  Dock.Sheet.Background=B("#FCFAFBFF");
  var row=Row();row.HorizontalAlignment=HorizontalAlignment.Center;Dock.Root.Children.Add(row);
  if(mode==0){
   var grip=Icon("GripHorizontal",15);grip.Opacity=.4;grip.RenderTransformOrigin=new Point(.5,.5);grip.RenderTransform=new RotateTransform(90);grip.Cursor=Cursors.SizeAll;grip.Margin=new Thickness(0,0,3,0);
   row.Children.Add(grip);
   for(int j=0;j<PaletteBook.Count;j++){
    int c=j;
    row.Children.Add(Btn(Leaf(c),"Создать • "+Names[c],()=>{Board.Selected=c;New(c);},33,34));
   }
  }else if(mode==1){
   row.Children.Add(Btn(Icon("Plus",22),"Создать заметку",()=>New(Board.Selected),36,34));
  }else{
   var plus=Btn(Icon("Plus",24),"Создать заметку • Правая кнопка открывает меню",()=>New(Board.Selected),32,32);
   plus.Foreground=PaletteBook.Paint(Inks[Board.Selected]);Dock.Sheet.Background=PaletteBook.Paint(Ui.Colors[Board.Selected]);row.Children.Add(plus);
  }
  if(mode!=2){
   row.Children.Add(Sep());
   row.Children.Add(Btn(Icon("PanelsTopLeft",18),"Все заметки и настройки",List,32,34));
  }
 }
}
}


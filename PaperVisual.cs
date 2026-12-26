using System;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
internal sealed class PaperVisual:Window {
 readonly Curl surface;
 readonly DispatcherTimer timer;
 readonly System.Diagnostics.Stopwatch time=new System.Diagnostics.Stopwatch();
 bool flying;
 Point start,cursor;
 double distance;
 int side;
 public PaperVisual(int color){
  Switcher.Register(this);Width=410;Height=308;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
  WindowStartupLocation=WindowStartupLocation.Manual;AllowsTransparency=true;Background=Brushes.Transparent;
  IsHitTestVisible=false;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Focusable=false;
  surface=new Curl(color);Content=surface;
  timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(15)};
  timer.Tick+=(s,e)=>Frame();Closed+=(s,e)=>timer.Stop();
 }
 readonly System.Diagnostics.Stopwatch samples=System.Diagnostics.Stopwatch.StartNew();
 double velocity;
 internal void SetPosition(Point anchor,Point point,int edge,double amount,bool detached){
  if(samples.ElapsedMilliseconds>0&&cursor!=default(Point)){
   velocity=.55*velocity+.45*Clamp((point-cursor).Length/Math.Max(5,samples.Elapsed.TotalMilliseconds),0,2.2);
  }
  samples.Restart();cursor=point;start=anchor;side=edge;distance=Math.Max(0,amount);
  if(!flying&&detached){flying=true;time.Start();timer.Start();}
  Frame();
 }
 void Frame(){
  double t=flying?Math.Min(1,time.Elapsed.TotalMilliseconds/195):0;
  if(t==1)timer.Stop();
  double progress=1-Math.Pow(1-t,3);
  double bend=Clamp(distance/48,0,1);
  double wide=37+Math.Min(48,distance);
  double cross=(Host.SlimRail?32:50)+20*bend;
  double w0=side%2==0?wide:cross,h0=side%2==0?cross:wide;
  double x0=side==0?cursor.X-w0+5:side==2?cursor.X-5:cursor.X-w0/2;
  double y0=side==1?cursor.Y-h0+5:side==3?cursor.Y-5:cursor.Y-h0/2;
  var area=Host.PullArea(cursor);
  var landing=Host.Landing(cursor,area);
  double left=landing.X,top=landing.Y;
  double w=w0+(300-w0)*progress,h=h0+(192-h0)*progress;
  Left=Math.Round(x0+(left-x0)*progress+w/2-205);
  Top=Math.Round(y0+(top-y0)*progress+h/2-154);
  surface.Width=w;surface.Height=h;
  double speed=velocity*Math.Exp(-samples.Elapsed.TotalMilliseconds/95.0);
  surface.bend=Clamp((.2+.70*bend+.18*speed)*(1-.77*progress),.1,1.15);
  double delta=side%2==0?cursor.Y-start.Y:cursor.X-start.X;
  surface.RenderTransform=new RotateTransform((side==2||side==3?-1:1)*(Clamp(delta*(.06+.018*speed),-5,5)+Math.Sin(t*Math.PI)*(3+speed)));
  surface.InvalidateVisual();
 }
 internal static void Stick(NoteWindow n){
  var scale=new ScaleTransform(1,1);var turn=new RotateTransform();
  n.Sheet.RenderTransformOrigin=new Point(.5,.12);
  n.Sheet.RenderTransform=new TransformGroup{Children={turn,scale}};
  var duration=TimeSpan.FromMilliseconds(190);
  var ease=new BackEase{Amplitude=.28,EasingMode=EasingMode.EaseOut};
  scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1.022,1,duration){EasingFunction=ease});
  scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1.03,1,duration){EasingFunction=ease});
  turn.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(-1.1,0,duration){EasingFunction=ease});
  var shadow=n.Sheet.Effect as DropShadowEffect;
  if(shadow!=null)shadow.BeginAnimation(DropShadowEffect.ShadowDepthProperty,new DoubleAnimation(14,6,duration){EasingFunction=ease});
 }
 internal sealed class Curl:FrameworkElement {
  internal double bend;
  readonly Color paper,shade;
  internal Curl(int color){
   paper=PaletteBook.Paint(Ui.Colors[color]).Color;shade=PaletteBook.Paint(Dots[color]).Color;
   RenderTransformOrigin=new Point(.5,.5);
   HorizontalAlignment=HorizontalAlignment.Center;VerticalAlignment=VerticalAlignment.Center;
   Effect=new DropShadowEffect{BlurRadius=20,Direction=275,ShadowDepth=12,Opacity=.28,Color=B("#233145").Color};
  }
  protected override void OnRender(DrawingContext dc){
   double w=ActualWidth,h=ActualHeight;
   if(w<2||h<2)return;
   double curl=Math.Min(w,h)*(.085+.21*bend),lift=bend*Math.Min(h*.20,20);
   double x=w-curl,y=h-curl;
   var outline=new StreamGeometry();
   using(var g=outline.Open()){
    g.BeginFigure(new Point(0,5),true,true);
    g.QuadraticBezierTo(new Point(0,0),new Point(5,0),true,true);
    g.BezierTo(new Point(w*.4,lift*.75),new Point(w*.72,-lift),new Point(w-5,0),true,true);
    g.QuadraticBezierTo(new Point(w,1),new Point(w,6),true,true);
    g.QuadraticBezierTo(new Point(w-lift*.45,h*.4),new Point(w,y),true,true);
    g.LineTo(new Point(x,h),true,true);
    g.BezierTo(new Point(x*.68,h-lift),new Point(x*.45,h+lift*.32),new Point(6,h),true,true);
    g.QuadraticBezierTo(new Point(0,h),new Point(0,h-6),true,true);
    g.QuadraticBezierTo(new Point(lift*.5,h*.4),new Point(0,5),true,true);
   }
   var brush=new LinearGradientBrush{StartPoint=new Point(.15,0),EndPoint=new Point(.79,1)};
   var ivory=Color.FromRgb((byte)(255-(255-paper.R)*.24),(byte)(255-(255-paper.G)*.24),(byte)(255-(255-paper.B)*.24));
   brush.GradientStops.Add(new GradientStop(paper,0));
   brush.GradientStops.Add(new GradientStop(paper,.24));
   brush.GradientStops.Add(new GradientStop(ivory,.65));
   brush.GradientStops.Add(new GradientStop(paper,1));
   dc.DrawGeometry(brush,new Pen(B("#88FFFFFF"),1),outline);
   dc.PushClip(outline);
   dc.DrawRectangle(new SolidColorBrush(paper),null,new Rect(0,-12,w,12+Math.Min(37,h*.24)));
   var gloss=new LinearGradientBrush();
   gloss.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(65*bend),255,255,255),.15));
   gloss.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(34*bend),65,48,20),.48));
   gloss.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(110*bend),255,255,255),.71));
   gloss.GradientStops.Add(new GradientStop(System.Windows.Media.Colors.Transparent,.95));
   dc.DrawRectangle(gloss,null,new Rect(-10,-12,w+20,h+24));
   var fold=new StreamGeometry();
   using(var g=fold.Open()){
    g.BeginFigure(new Point(x,h),true,true);
    g.BezierTo(new Point(x+curl*.25,y+curl*.24),new Point(x-curl*.24,y-curl*.09),new Point(w,y),true,true);
   }
   dc.DrawGeometry(new LinearGradientBrush(System.Windows.Media.Colors.White,shade,55),new Pen(B("#19000000"),.8),fold);
   dc.Pop();
  }
 }
}
internal static class PaperSound {
 // A soft filtered rustle. A tapered envelope avoids an impulse on either end.
 internal static byte[] Wave(){
  const int hz=44100,n=14994;
  var rng=new Random(4891);var samples=new double[n];
  double a=0,b=0,c=0,bass=0,loudest=.001;
  for(int i=0;i<n;i++){
   double t=(double)i/(n-1),x=rng.NextDouble()*2-1;
   a+=.29*(x-a);b+=.25*(a-b);c+=.23*(b-c);bass+=.065*(c-bass);
   double fade=Math.Pow(Math.Sin(Math.PI*t),2);
   double grain=.8+.12*Math.Sin(64*t)+.06*Math.Cos(105*t);
   double shape=.52+.44*Math.Exp(-Math.Pow((t-.58)*10,2))+.21*Math.Exp(-Math.Pow((t-.32)*12,2));
   samples[i]=(c-bass)*shape*grain*fade;
   loudest=Math.Max(loudest,Math.Abs(samples[i]));
  }
  using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
   w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746D66);w.Write(16);
   w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
   foreach(double x in samples)w.Write((short)(x/loudest*1040));return ms.ToArray();
  }
 }
 static readonly byte[] wav=Wave();
 internal static void Play(){
  if(!Host.Board.PaperSound)return;
#if !TEST
  System.Threading.ThreadPool.QueueUserWorkItem(_=>{
   try{using(var memory=new MemoryStream(wav))using(var player=new SoundPlayer(memory))player.PlaySync();}
   catch(Exception ex)when(ex is IOException||ex is InvalidOperationException||ex is TimeoutException||ex is System.ComponentModel.Win32Exception){}
  });
#endif
 }
}
}

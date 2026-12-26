#if TEST
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static Rect LiveBounds(FrameworkElement el){
  el.UpdateLayout();
  var transform=PresentationSource.FromVisual(el).CompositionTarget.TransformFromDevice;
  return new Rect(transform.Transform(el.PointToScreen(new Point())),transform.Transform(el.PointToScreen(new Point(el.ActualWidth,el.ActualHeight))));
 }
 static void CheckPlacement(){
  OpenGuide();
  var area=Ui.Work(Host.Dock.Left+23,Host.Dock.Top+23,1,1);
  Tour.Land(2,new Point(area.Left+54,area.Top+16),false);
  var n=Tour.Sample;
  Action<string> verify=tag=>{
   WaitForSlide();
   var tip=LiveBounds(Tour.Tip);var sheet=LiveBounds(n.Sheet);
   File.AppendAllText(Path.Combine(Dir,"placement.log"),tag+" note "+sheet+" tip "+tip+"\n");
   Assert(!tip.IntersectsWith(LiveBounds(n.Pin))&&!tip.IntersectsWith(LiveBounds(n.Bell))&&!tip.IntersectsWith(LiveBounds(n.CloseBtn)),tag+" controls accessible");
   Assert(Tour.Hint.IsOpen&&!tip.IntersectsWith(sheet)&&area.Contains(tip),tag+" outside sheet and inside work area");
  };
  n.Body.AppendText("Проверка");
  verify("pin near top");
  foreach(double x in new[]{area.Left,area.Right-300})
   foreach(double y in new[]{area.Top,area.Bottom-202}){
    n.Put(x,y,300,202);verify("pin at "+x+" "+y);
   }
  Click(n.Pin);verify("check at bottom");Pick(n,"Список задач");verify("alarm at bottom");
  n.Put(area.Left,area.Top,300,202);verify("alarm at top");
  Click(n.Bell);Assert(!Tour.Hint.IsOpen,"alarm unobstructed");Pick(n.TrainingAlarm,"Отмена");verify("cancel alarm");
  Click(n.Bell);Pick(n.TrainingAlarm,"Установить");verify("color near top");
  Click(n.More);Assert(!Tour.Hint.IsOpen,"palette unobstructed");Pick(CurrentMenu,Ui.Names[1]);verify("close near top");
  n.Put(area.Left,area.Top,342,270);verify("resized");
  Click(n.CloseBtn);Tour.ReturnSample();verify("finish");
  n.Put(area.Left+90,area.Bottom-280,300,260);verify("finish near bottom");
  Tour.End();
  foreach(var area2 in new[]{new Rect(-1280,-120,1280,720),new Rect(0,0,800,550),new Rect(1920,30,940,470)})
   foreach(bool top in new[]{true,false}){
    var size=new Size(282,125);var sheet=new Rect(area2.Left+8,area2.Top+(area2.Height-202)/2,300,202);
    var tip=new Rect(Host.Guide.TipPosition(area2,sheet,size,top),size);
    Assert(!sheet.IntersectsWith(tip)&&area2.Contains(tip),"secondary work area "+area2+" preferTop "+top);
   }
 }
}
}
#endif

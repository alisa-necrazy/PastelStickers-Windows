#if TEST
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static string RGB(Brush b)=>"#"+((SolidColorBrush)b).Color.ToString().Substring(3);
 static bool Painted()=>Cards.Where(w=>w.Body!=null).All(w=>RGB(w.Band.Background)==Ui.Colors[w.Model.Color]&&RGB(w.CloseBtn.Foreground)==Ui.Inks[w.Model.Color]);
 static void ColorTests(string stage){
  var b=Host.Board;
  if(stage=="v17"){
   Assert(File.Exists(Data.FileName+".before-1.12"),"snapshot before 1.9");
   Assert(b.Palette.Mode==0&&b.Palette.Set==0&&Painted()&&PaletteBook.Count==5,"old file defaults to classic");
   Assert(Cards.Count==8&&b.Dark&&Cards.Any(w=>w.Model.Category=="Работа")&&Cards.Any(w=>w.Model.Pinned),"1.7 categories, theme and pins");
   return;
  }
  if(stage=="colors"){
   Assert(PaletteBook.All.Length==24&&PaletteBook.Groups.SelectMany(a=>a).Distinct().Count()==24,"24 sets in four sections");
   var recent=Cards.Select(n=>n.Model.LastUsed).ToArray();
   var original=Cards.Select(w=>w.Model.Color).ToArray();
   Host.OpenPanel(true);var m=CurrentMenu;Pick(m,"Настройки");Snap(m,"settings18");Pick(m,"Оформление");Pick(m,"Цвет стикеров");Snap(m,"sets");
   foreach(int g in Enumerable.Range(0,4)){
    Pick(m,PaletteBook.Sections[g]);
    foreach(var k in PaletteBook.Groups[g]){
     var entry=PaletteBook.All[k];Pick(m,entry.Title);m.UpdateLayout();
     Assert(Ui.Colors.SequenceEqual(entry.Values)&&Painted()&&Tabs.All(t=>t!=null),"live set "+k);
     Assert(Ui.Colors.Select((h,i)=>{
      double a=PaletteBook.Lightness(h),v=PaletteBook.Lightness(Ui.Inks[i]);return (Math.Max(a,v)+.05)/(Math.Min(a,v)+.05)>=4.5;
     }).All(x=>x),"ink contrast "+k);
    }
   }
   Pick(m,"Все 24");Snap(m,"all");Pick(m,"Чёрное и белое");Snap(m,"mono");
   Snap(Cards[0],"gray-task");Snap(Cards[1],"black");Snap(Cards[4],"white");Snap(Host.Dock,"mono-rail");
   Assert(Cards.Select(n=>n.Model.LastUsed).SequenceEqual(recent)&&Cards[4].Body.Snapshot()[0].Any(p=>p.Style==16),"previews preserve edit history and highlight");
   Assert(b.Palette.Set==0&&Ui.Colors[4]=="#000000"&&Painted(),"preview not committed");
   Pick(m,"Отмена");Assert(Ui.Colors[0]=="#FFF1A7"&&Painted(),"cancel reverts all windows");
   Pick(m,"Цвет стикеров");Pick(m,"Мягкие");Pick(m,"Сирень");Pick(m,"Применить");
   Assert(b.Palette.Set==16&&Painted(),"apply preset");
   Pick(m,"Цвет стикеров");Pick(m,"Один цвет");Snap(m,"single");
   foreach(string hex in PaletteBook.Chips){
    Pick(m,hex);Assert(Ui.Colors.All(h=>h==hex)&&Painted()&&Tabs.Count(t=>t!=null)==1,"single swatch "+hex);
   }
   m.Hex.Text="#GHIJKL";Assert(!Buttons(m).First(t=>System.Windows.Automation.AutomationProperties.GetName(t)=="Применить").IsEnabled,"reject invalid hex");
   m.Hex.Text="a4c7dd";Assert(Ui.Colors.All(h=>h=="#A4C7DD")&&Painted(),"free form RGB");
   KeyPress(m,Key.Escape);Assert(Ui.Colors.SequenceEqual(PaletteBook.All[16].Values)&&PaletteBook.Count==5,"escape restores");
   Pick(m,"Цвет стикеров");Pick(m,"Один цвет");Pick(m,"#000000");m.Dismiss();
   Assert(Painted()&&PaletteBook.Count==5&&b.Palette.Set==16,"dismiss reverts");
   Cards[0].Options();m=CurrentMenu;Pick(m,"Оформление всех заметок");Snap(m,"design");Pick(m,"Цвет стикеров");Pick(m,"Один цвет");
   m.Hex.Text="#252A32";Pick(m,"Применить");Pick(m,"Назад");Snap(m,"single-note");m.Dismiss();
   Assert(Cards.Select(w=>w.Model.Color).SequenceEqual(original)&&Painted(),"no index changes");
   Assert(Host.Dock.Height==78&&Tabs[0]!=null&&Tabs[1]==null,"one compact tab");
   Host.List();Snap(CurrentMenu,"single-library");CurrentMenu.Dismiss();
  }else if(stage=="single"){
   Assert(b.Palette.Mode==1&&b.Palette.Set==16&&Ui.Colors.All(x=>x=="#252A32")&&Painted(),"single persists after restart");
   Host.List();var m=CurrentMenu;Pick(m,"Фильтры");Pick(m,"Один цвет");Pick(m,"Отмена");Pick(m,"Настройки");Pick(m,"Оформление");Pick(m,"Тёмная тема");
   Assert(Dark&&Painted()&&Ui.Colors[0]=="#252A32","theme does not override user hex");
   Pick(m,"Цвет стикеров");Snap(m,"night-one");m.Dismiss();
   for(int style=0;style<5;style++){
    SwitchDock(style);Host.Dock.UpdateLayout();Snap(Host.Dock,"one-dock"+style);
    if(IsRail(style)){
     for(int edge=0;edge<4;edge++){
      b.Edge=edge;DrawDock();Host.Dock.UpdateLayout();
      Assert(Tabs.Count(t=>t!=null)==1&&Tabs[0].IsVisible,"single rail "+style+"/"+edge);
     }
    }
   }
   b.Edge=0;SwitchDock(Rail);
   var p=new Point(Host.Dock.Left+27,Host.Dock.Top+35);BeginPull(p,0);FinishPull(p);
   var fresh=Cards.Last();Assert(Cards.Count==6&&Painted(),"created note uses one color");fresh.Conceal();
   Cards[1].Options();m=CurrentMenu;Pick(m,"Один цвет");Pick(m,"Палитры");
   Assert(Ui.Colors.SequenceEqual(PaletteBook.All[16].Values)&&Painted(),"prior palette restored");
   Pick(m,"Ч/Б");Pick(m,"Графит");Snap(m,"night");Pick(m,"Применить");m.Dismiss();
   Assert(b.Palette.Mode==0&&b.Palette.Set==10&&Tabs.All(t=>t!=null)&&Painted(),"five tabs restored");
  }else if(stage=="saved"){
   Assert(b.Palette.Set==10&&Dark&&Painted()&&Ui.Colors.SequenceEqual(PaletteBook.All[10].Values),"preset persists after restart");
   Assert(Cards.Select(n=>n.Model.Color).SequenceEqual(new[]{1,4,2,3,0}),"original five indexes intact");
   Host.List();var m=CurrentMenu;Pick(m,"Настройки");Pick(m,"Оформление");Pick(m,"Цвет стикеров");Pick(m,"Свои пять");Pick(m,"Взять цвета палитры");Snap(m,"custom");Pick(m,"Применить");m.Dismiss();
   Assert(b.Palette.Mode==2&&b.Palette.Custom.SequenceEqual(PaletteBook.All[10].Values),"custom copy");
  }else{
   Assert(b.Palette.Mode==2&&Painted()&&Ui.Colors.SequenceEqual(PaletteBook.All[10].Values),"custom persists");
   var bad=ColorChoice.Normalize(new ColorChoice{Mode=3,Set=-1,Custom=null,Single="#WXYZ12"});
   Assert(bad.Mode==0&&bad.Set==0&&bad.Custom.Length==5&&bad.Single=="#222222","invalid palette recovery");
  }
 }
}
}
#endif

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal static Guide Tour;
 internal static void OfferGuide(){if(!Board.TutorialSeen)OpenGuide();}
 internal static void OpenGuide(){
  if(Tour==null){Tour=new Guide();Tour.Show();}
  Tour.Activate();
 }
 internal sealed class Guide:Surface {
  internal int Step;
  readonly string[] titles={"Создайте первый стикер","Оставьте важное на виду","Составьте список дел","Верните скрытую заметку","Подберите свои цвета"};
  readonly string[] hints={
   IsRail(Board.DockStyle)?"Потяните цветной язычок от края экрана или нажмите на него. Просто начните печатать. Текст сохранится сам.":"Нажмите «+» на стикере или выберите цвет на панели создания. Записи сохраняются автоматически.",
   "Перетащите заметку за верхнюю полоску. Нажмите на булавку, чтобы оставить её поверх других окон.",
   "Нажмите Ctrl + Shift + L для галочек. Колокольчик внизу задаёт напоминание. Оно сработает, пока «Стикеры» запущены.",
   "Крестик скрывает заполненную заметку. Чтобы вернуть её, нажмите правой кнопкой на значок у часов и выберите «Все заметки».",
   "Нажмите на значок у часов правой кнопкой, затем на шестерёнку → «Цвет стикеров». Выберите палитру или один цвет для всех."};
  internal Guide(){
   Title="Знакомство со стикерами";ShowInTaskbar=true;
   var a=SystemParameters.WorkArea;Put(a.Left+(a.Width-410)/2,a.Top+(a.Height-378)/2,410,378);
   Sheet.MouseLeftButtonDown+=MoveByMouse;
   PreviewKeyDown+=(s,e)=>{
    if(e.Key==Key.Escape){e.Handled=true;Close();}
    else if(e.Key==Key.Left&&Step>0){e.Handled=true;Draw(Step-1);}
    else if(e.Key==Key.Right&&Step<titles.Length-1){e.Handled=true;Draw(Step+1);}
   };
   Closed+=(s,e)=>{Tour=null;if(!Quitting){Board.TutorialSeen=true;Board.HideTips=true;Changed();Flush();}};
   Draw(0);
  }
  static T Add<T>(Canvas c,T item,double x,double y) where T:FrameworkElement {
   Canvas.SetLeft(item,x);Canvas.SetTop(item,y);c.Children.Add(item);return item;
  }
  static Border Box(Canvas c,double x,double y,double w,double h,string color,int radius=6){
   return Add(c,new Border{Background=B(color),CornerRadius=new CornerRadius(radius),Width=w,Height=h},x,y);
  }
  static void LabelAt(Canvas c,string value,double x,double y,double size,bool bold=false,string color="#222C39"){
   var t=Text(value,size,bold);t.Foreground=B(color);Add(c,t,x,y);
  }
  static void Glyph(Canvas c,string key,double x,double y,bool focus=false){
   if(focus)Box(c,x-5,y-5,26,26,"#FFFFFF",13);
   Add(c,new ContentControl{Content=Icon(key,16),Foreground=B(focus?"#165CAC":"#263241")},x,y);
  }
  Canvas Picture(){
   var c=new Canvas{Width=362,Height=138,ClipToBounds=true,IsHitTestVisible=false};
   Box(c,0,0,362,138,"#EEF2F8",12);
   string[] dots={"#FFE38C","#AFE29B","#A8DBFF","#FFB3CE","#FFC397"};
   if(Step==0&&IsRail(Board.DockStyle)){
    for(int i=0;i<5;i++){Box(c,-8,8+25*i,i==0?53:27,21,dots[i]);}
    for(int i=0;i<5;i++)Box(c,51+7*i,17,3,3,"#8793A3",2);
    Glyph(c,"Chevron",78,10);
   }
   if(Step==3||Step==4){
    Box(c,70,17,222,109,"#13203652",12);
    Box(c,70,13,222,109,"#FCFDFF",12);
    if(Step==3){
     Glyph(c,"Search",84,28);LabelAt(c,"Все заметки",109,24,16,true);
     for(int i=0;i<2;i++){
      if(i==0)Box(c,78,52,206,30,"#E6F0FF");
      Box(c,89,62+31*i,10,10,dots[i],5);
      LabelAt(c,i==0?"Планы на выходные":"Список покупок",111,56+31*i,14);
     }
    }else{
     LabelAt(c,"Цвет стикеров",89,23,16,true);
     for(int i=0;i<5;i++)Box(c,89+39*i,54,27,27,dots[i],14);
     LabelAt(c,"24 палитры",89,89,13,true,"#185D9D");LabelAt(c,"Один цвет",202,89,13);
    }
    return c;
   }
   double x=Step==0?101:75;
   Box(c,x,17,212,111,"#18203652",11);
   Box(c,x,13,212,111,"#FCFDFF",11);
   Box(c,x,13,212,32,dots[Step],11).CornerRadius=new CornerRadius(11,11,0,0);
   Glyph(c,"Plus",x+10,21,Step==0);Glyph(c,"GripHorizontal",x+98,21);
   Glyph(c,"Pin",x+141,21,Step==1);Glyph(c,"Ellipsis",x+165,21);Glyph(c,"X",x+188,21);
   if(Step==2){
    for(int i=0;i<2;i++){
     var check=Box(c,x+15,55+i*23,14,14,i==0?"#32805E":"#FCFDFF",4);
     check.BorderBrush=B("#628673");check.BorderThickness=new Thickness(1);
     if(i==0)check.Child=new ContentControl{Foreground=Brushes.White,Content=Icon("Check",11)};
     LabelAt(c,i==0?"Купить билеты":"Собрать рюкзак",x+37,52+i*23,14);
    }
    Glyph(c,"Bell",x+183,98,true);LabelAt(c,"Завтра в 10:00",x+15,98,13,true,"#185D9D");
   }else{
    LabelAt(c,"Планы на выходные",x+15,54,16,true);
    LabelAt(c,Step==0?"Съездить к озеру":"Съездить к озеру в субботу",x+15,79,14);
    if(Step==0)Box(c,x+134,80,1,18,"#185D9D",0);
   }
   return c;
  }
  void Draw(int next){
   Step=next;Root.Children.Clear();
   var c=new Canvas{Width=362,Height=338};
   var fit=new Viewbox{Margin=new Thickness(14),StretchDirection=StretchDirection.DownOnly,Child=c};
   Root.Children.Add(fit);
   LabelAt(c,"СТИКЕРЫ",0,3,12,true,"#606D80");
   LabelAt(c,(Step+1)+" из "+titles.Length,316,2,13,false,"#606D80");
   Add(c,Picture(),0,32);LabelAt(c,titles[Step],0,184,22,true);
   var p=Text(hints[Step],15);p.TextWrapping=TextWrapping.Wrap;p.Width=360;p.LineHeight=21;Add(c,p,0,221);
   var skip=Btn(Text("Пропустить обучение",14),"Пропустить обучение",Close,155,36);
   skip.Foreground=B("#606D80");Add(c,skip,-7,301);
   if(Step>0)Add(c,Btn(Icon("Back",18),"Назад",()=>Draw(Step-1),38,36),206,301);
   bool end=Step==titles.Length-1;
   string caption=end?"Готово":"Далее";
   var go=Btn(Text(caption,15,true),caption,()=>{if(end)Close();else Draw(Step+1);},108,36);
   go.Foreground=Brushes.White;go.Background=B("#1968AC");go.IsDefault=true;
   go.MouseEnter+=(s,e)=>go.Background=B("#11528E");go.MouseLeave+=(s,e)=>go.Background=B("#1968AC");
   Add(c,go,254,301);
  }
 }
}
}

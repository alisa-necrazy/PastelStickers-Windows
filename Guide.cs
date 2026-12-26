using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal static Guide Tour;
 internal static void OfferGuide(){if(!Board.PracticeSeen)OpenGuide();}
 internal static void OpenGuide(){
  if(Tour==null){Tour=new Guide();Tour.Show();}
  Tour.Activate();
 }
 internal sealed class Guide:Surface {
  readonly string[] titles={"Оторвите стикер","Закрепите заметку","Отметьте дело","Добавьте напоминание","Смените цвет","Спрячьте и верните листок"};
  readonly string[] hints={
   "Перетащите цветной язычок слева в область с пунктиром. Ещё можно нажать на язычок или выбрать его клавишей Tab и нажать Enter.",
   "Нажмите на булавку в правом верхнем углу. Закреплённая заметка остаётся поверх других окон.",
   "Отметьте «Купить билет» галочкой. В своих заметках список дел можно создать через Ctrl + Shift + L.",
   "Нажмите на колокольчик внизу и выберите время. В этом примере настоящее уведомление не появится.",
   "Откройте меню «…» на стикере и выберите другой цвет. Общая палитра доступна в настройках.",
   "Нажмите крестик на стикере. Затем верните его из списка «Все заметки»."};
  readonly string[] success={"Готово! На рабочем столе текст и положение листка сохраняются автоматически.","Булавка включена. Нажмите на неё ещё раз, чтобы снять закрепление.","Готово! Галочка и зачёркивание показывают выполненное дело.","Время выбрано. Для настоящих напоминаний оставляйте «Стикеры» запущенными.","Цвет изменён. В настройках можно выбрать один цвет для всех заметок или свою палитру.","Получилось! Переключитесь на «Стикеры» через Alt + Tab, чтобы найти любую заметку в одном окне."};
  readonly string[] shades={"#FFE38C","#AFE29B","#A8DBFF","#FFB3CE","#FFC397"};
  readonly string[] names={"Жёлтый","Зелёный","Голубой","Розовый","Оранжевый"};
  internal int Step,Shade;
  internal bool Done,HiddenSample;
  bool menu,list,drag;
  string time="Завтра в 10:00";
  Point start;
  Canvas stage,ghost;
  Button next;
  internal Guide(){
   Title="Знакомство со стикерами";
   var r=SystemParameters.WorkArea;Put(r.Left+(r.Width-500)/2,r.Top+(r.Height-508)/2,500,508);
   PreviewKeyDown+=(s,e)=>{
    if(e.Key==Key.Escape){e.Handled=true;if(drag)Cancel();else if(menu||list){menu=list=false;Draw();}else Close();}
    if(e.Key==Key.Left&&Step>0){e.Handled=true;Go(Step-1);}
    if(e.Key==Key.Right&&Done){e.Handled=true;Advance();}
   };
   Closed+=(s,e)=>{Tour=null;if(!Quitting){Board.PracticeSeen=Board.TutorialSeen=Board.HideTips=true;Changed();Flush();}};
   Draw();
  }
  static T Add<T>(Canvas c,T item,double x,double y) where T:FrameworkElement {
   Canvas.SetLeft(item,x);Canvas.SetTop(item,y);c.Children.Add(item);return item;
  }
  static Border Box(Canvas c,double x,double y,double w,double h,string color,int radius=6){
   return Add(c,new Border{Background=B(color),CornerRadius=new CornerRadius(radius),Width=w,Height=h},x,y);
  }
  static TextBlock LabelAt(Canvas c,string value,double x,double y,double size,bool bold=false,string color="#222C39"){
   var t=Text(value,size,bold);t.Foreground=B(color);return Add(c,t,x,y);
  }
  static void ShadeBox(Border b){
   b.Effect=new DropShadowEffect{BlurRadius=16,ShadowDepth=4,Direction=270,Color=Color.FromRgb(32,46,74),Opacity=.19};
  }
  void Go(int s){Cancel();Step=s;Done=menu=list=HiddenSample=false;Draw();}
  void Advance(){if(!Done)return;if(Step==5)Close();else Go(Step+1);}
  void Success(){Done=true;menu=list=false;Draw();next.Focus();}
  internal void StartPull(int i,Point p){
   if(Step!=0||Done)return;
   Shade=i;start=p;drag=true;
   ghost=new Canvas{IsHitTestVisible=false};Add(stage,ghost,0,0);
   ShadeBox(Box(ghost,0,0,170,108,"#FCFDFF",9));
   Box(ghost,0,0,170,26,shades[i],9).CornerRadius=new CornerRadius(9,9,0,0);
   LabelAt(ghost,"Поездка к озеру",13,37,16,true);
   LabelAt(ghost,"Купить билет",13,67,14);
   MovePull(p);
  }
  internal void MovePull(Point p){
   if(!drag)return;
   double d=Clamp((p.X-start.X)/126,0,1);
   ghost.RenderTransform=new RotateTransform(-8+8*d,20,20);
   ghost.Opacity=.65+d*.35;Canvas.SetLeft(ghost,Clamp(p.X-65,-115,268));Canvas.SetTop(ghost,Clamp(p.Y-18,8,121));
  }
  void Cancel(){if(!drag)return;drag=false;stage.Children.Remove(ghost);ghost=null;stage.ReleaseMouseCapture();}
  internal void FinishPull(Point p){
   if(!drag)return;
   bool tap=(p-start).Length<6;
   Cancel();if(tap||new Rect(68,0,380,244).Contains(p))Success();
  }
  void Rail(){
   for(int i=0;i<5;i++){
    int k=i;
    var b=Btn(Icon("GripHorizontal",17),"Оторвать · "+names[i],()=>{Shade=k;Success();},54,36);
    b.Background=B(shades[i]);b.Foreground=B("#334157");
    b.RenderTransformOrigin=new Point(.5,.5);b.Cursor=Cursors.Hand;
    b.PreviewMouseLeftButtonDown+=(s,e)=>{
     e.Handled=true;var p=e.GetPosition(stage);
     if(stage.CaptureMouse())StartPull(k,p);
    };
    b.MouseEnter+=(s,e)=>{if(!drag)b.RenderTransform=new TranslateTransform(7,0);};
    b.MouseLeave+=(s,e)=>b.RenderTransform=Transform.Identity;
    Add(stage,b,-8,18+43*i);
   }
   stage.MouseMove+=(s,e)=>MovePull(e.GetPosition(stage));
   stage.MouseLeftButtonUp+=(s,e)=>{if(drag){e.Handled=true;FinishPull(e.GetPosition(stage));}};
   stage.LostMouseCapture+=(s,e)=>Cancel();
   var target=new Rectangle{Width=268,Height=171,RadiusX=12,RadiusY=12,Stroke=B("#8198B2"),StrokeDashArray=new DoubleCollection{4,4},StrokeThickness=1.5};
   Add(stage,target,112,36);
   var arrow=Icon("Back",25);arrow.RenderTransformOrigin=new Point(.5,.5);arrow.RenderTransform=new RotateTransform(180);
   Add(stage,new ContentControl{Content=arrow,Foreground=B("#185D9D")},63,109);
   LabelAt(stage,"Отпустите здесь",182,108,16,true,"#606D80");
  }
  Button Glyph(string icon,string title,double x,double y,bool active,Action action,bool fill=false){
   var b=Btn(Icon(icon,18,fill),title,action,30,30);b.Foreground=B(active?"#155699":"#283744");
   if(active){b.Background=B("#FFFFFF");b.Effect=new DropShadowEffect{BlurRadius=6,ShadowDepth=0,Color=Color.FromRgb(20,106,210),Opacity=.75};}
   b.IsEnabled=active;b.Focusable=active;
   if(!active)b.ToolTip=null;
   return Add(stage,b,x,y);
  }
  void Sample(){
   bool pinned=Step>1||Step==1&&Done,marked=Step>2||Step==2&&Done;
   ShadeBox(Box(stage,76,23,296,198,"#FCFDFF",12));
   Box(stage,76,23,296,36,shades[Shade],12).CornerRadius=new CornerRadius(12,12,0,0);
   Glyph("Plus","Создать",82,26,false,null);
   Glyph("GripHorizontal","Переместить",207,26,false,null);
   Glyph("Pin",pinned?"Открепить":"Закрепить",274,26,Step==1,()=>{if(Done)Go(1);else Success();},pinned);
   Glyph("Ellipsis","Другие действия",304,26,Step==4&&!Done,()=>{menu=!menu;Draw();});
   Glyph("X","Скрыть стикер",334,26,Step==5&&!Done,()=>{HiddenSample=true;Draw();});
   LabelAt(stage,"Поездка к озеру",93,71,19,true);
   var box=Box(stage,95,109,17,17,marked?"#397C45":"#FCFDFF",4);
   box.BorderThickness=new Thickness(1.5);box.BorderBrush=B(Step==2&&!Done?"#1968AC":"#77868A");
   if(marked)box.Child=new ContentControl{Content=Icon("Check",14),Foreground=Brushes.White};
   var task=LabelAt(stage,"Купить билет",121,106,15,false,marked?"#69766B":"#222C39");
   if(marked)task.TextDecorations=TextDecorations.Strikethrough;
   if(Step==2){
    var hit=Btn(null,"Отметить дело",()=>{if(Done)Go(2);else Success();},166,29);
    hit.Background=B("#01111111");Add(stage,hit,89,103);
   }
   LabelAt(stage,"Взять плед и термос",94,135,15);
   if(Step>3||Step==3&&Done)LabelAt(stage,time,94,181,14,true,"#185D9D");
   Glyph("Bell","Напоминание",327,175,Step==3&&!Done,()=>{menu=!menu;Draw();});
   if(!menu)return;
   if(Step==3){
    ShadeBox(Box(stage,155,83,199,88,"#FCFDFF",10));
    for(int j=0;j<2;j++){
     string choice=j==0?"Через 10 минут":"Завтра в 10:00";
     var b=Btn(Text(choice,14,true),choice,()=>{time=choice;Success();},183,34);
     b.Background=B("#E6F0FF");b.Foreground=B("#185D9D");Add(stage,b,163,91+38*j);
    }
   }else{
    ShadeBox(Box(stage,146,63,212,51,"#FCFDFF",10));
    for(int j=0;j<5;j++){
     int i=j;var dot=new Border{Background=B(shades[i]),CornerRadius=new CornerRadius(14),Width=28,Height=28};
     if(i==Shade)dot.Child=new ContentControl{Content=Icon("Check",16),Foreground=B("#243440")};
     var b=Btn(dot,names[i],()=>{Shade=i;Success();},38,36);b.IsEnabled=i!=Shade;
     Add(stage,b,157+j*39,70);
    }
   }
  }
  void RestoreSample(){
   var b=Btn(Text(list?"Поездка к озеру":"Все заметки",16,true),list?"Поездка к озеру":"Все заметки",()=>{
    if(list){HiddenSample=false;Success();}else{list=true;Draw();}
   },241,51);
   b.Background=B("#FCFDFF");Add(stage,b,103,97);
   if(list)Box(stage,112,107,6,31,shades[Shade],3);
   else Add(stage,new ContentControl{Content=Icon("PanelsTopLeft",18),Foreground=B("#185D9D")},135,114);
  }
  void Draw(){
   Topmost=Step==1&&Done;Root.Children.Clear();var c=new Canvas{Width=448,Height=462};
   Root.Children.Add(new Viewbox{Margin=new Thickness(12),StretchDirection=StretchDirection.DownOnly,Child=c});
   var header=Box(c,0,0,448,33,"#00000000");header.MouseLeftButtonDown+=MoveByMouse;
   LabelAt(c,"ПРАКТИКА",0,1,12,true,"#606D80").IsHitTestVisible=false;
   for(int i=0;i<6;i++)Box(c,260+25*i,9,20,4,i<Step||i==Step&&Done?"#318068":i==Step?"#2574B9":"#E1E7EF",2);
   LabelAt(c,(Step+1)+"/6",420,-2,14,true,"#606D80");
   LabelAt(c,titles[Step],0,32,24,true);
   string tip=Done?success[Step]:HiddenSample?(list?"Нажмите на название «Поездка к озеру», чтобы вернуть листок.":"Откройте «Все заметки». На рабочем столе список доступен через Alt + Tab и значок у часов."):hints[Step];
   var body=LabelAt(c,tip,0,73,15,false,Done?"#185D9D":"#222C39");body.Width=446;body.TextWrapping=TextWrapping.Wrap;body.LineHeight=20;
   AutomationProperties.SetLiveSetting(body,AutomationLiveSetting.Polite);
   stage=new Canvas{Width=448,Height=244,Background=B("#EEF2F8"),Clip=new RectangleGeometry(new Rect(0,0,448,244),13,13)};
   Add(c,stage,0,143);
   if(Step==0&&!Done)Rail();else if(HiddenSample)RestoreSample();else Sample();
   var skip=Btn(Text("Пропустить обучение",14),"Пропустить обучение",Close,158,36);skip.Foreground=B("#606D80");Add(c,skip,-9,410);
   if(Step>0)Add(c,Btn(Icon("Back",18),"Назад",()=>Go(Step-1),40,36),277,410);
   var caption=Step==5?"Готово":"Далее";
   next=Btn(Text(caption,15,true),caption,Advance,120,36);next.IsEnabled=Done;next.IsDefault=Done;
   next.Foreground=Done?Brushes.White:B("#606D80");next.Background=B(Done?"#1968AC":"#EEF2F8");
   next.ToolTip=Done?null:"Сначала попробуйте действие на листке";Add(c,next,328,410);
  }
 }
}
}

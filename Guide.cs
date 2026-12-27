using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal static Guide Tour;
 internal static bool RestoringPanel;
 internal static void OfferGuide(){if(!Board.LightPracticeSeen&&!Board.PrivateMode)StartShortGuide();}
 internal static void StartShortGuide()=>StartPractice(true);
 internal static void OpenGuide()=>StartPractice(false);
 static void StartPractice(bool quick){
  if(Quitting)return;
  if(Tour==null){CancelPull();Tour=new Guide{Quick=quick};Tour.Start();}
  else Tour.Activate();
 }
 // The sample is separate until Keep promotes it to a regular note.
 internal sealed class Guide {
  internal int Step;
  internal NoteWindow Sample;
  internal bool WaitingForReturn=>Step==6;
  internal bool NeedsRail=>Step==0||WaitingForReturn;
  internal event EventHandler Finished;
  internal readonly Popup Hint=new Popup{AllowsTransparency=true,StaysOpen=true,Focusable=false};
  internal Border Tip;
  bool written;
  bool exitRequested;
  bool ended,borrowed,wasVisible,wasTop,hadSingle;
  double left,top,width,height;
  int initial;
  bool pin,task,alarm,color;
  bool Single=>hadSingle||PaletteBook.Single;
  internal bool Quick;
  int Total=>Quick?3:Single?6:7;
  internal void Start(){
   BorrowRail();
  }
  void BorrowRail(){
   if(!borrowed){
    wasVisible=Dock.IsVisible;wasTop=Dock.Topmost;left=Dock.Left;top=Dock.Top;width=Dock.Width;height=Dock.Height;
    borrowed=true;
   }
   DrawDock();Dock.Topmost=true;Dock.Show();Dock.UpdateLayout();
   Dock.Activate();Dock.Focus();
   ResumeHint();
  }
  void RestoreRail(){
   HideHint();
   if(!borrowed)return;
   borrowed=false;
   RestoringPanel=true;
   try{
   if(!wasVisible)Dock.Hide();
   if(!IsRail(Board.DockStyle)){
    Dock.Width=width;Dock.Height=height;Dock.Left=left;Dock.Top=top;
   }
   DrawDock();Dock.Topmost=wasTop;
   if(wasVisible)LowerRail();
   }finally{RestoringPanel=false;}
  }
  internal void HideHint(){Hint.IsOpen=false;}
  internal void ResumeHint(){
   if(ended||!NeedsRail||pull!=null)return;
   HideHint();
   var p=new StackPanel{Margin=new Thickness(13,10,13,9)};
   var head=new DockPanel();
   string arrow=new[]{"←","↑","→","↓"}[Board.Edge];
   var heading=Text(WaitingForReturn?"Верните листок":arrow+"  Оторвите стикер",16,true);
   var counter=Text(WaitingForReturn?"Финиш":"1 / "+Total,12,true);counter.Foreground=B("#606D80");
   DockPanel.SetDock(counter,System.Windows.Controls.Dock.Right);head.Children.Add(counter);head.Children.Add(heading);p.Children.Add(head);
   var hint=Text(WaitingForReturn?"Откройте «Все заметки» и нажмите на «Пробный стикер». Можно через Alt + Tab.":"Потяните цветной язычок от края экрана и отпустите на рабочем столе.",14);
   hint.TextWrapping=TextWrapping.Wrap;hint.LineHeight=19;hint.Margin=new Thickness(0,5,0,9);p.Children.Add(hint);
   if(Quick&&!WaitingForReturn&&!Board.LightPracticeSeen){
    var launch=new CheckBox{Content=StartupLabel,IsChecked=Startup(),FontSize=13,
     Foreground=B("#27384B"),Margin=new Thickness(2,2,0,10),VerticalContentAlignment=VerticalAlignment.Center};
    launch.Click+=(s,e)=>{startupOffer?.Close();SetStartup(launch.IsChecked==true);launch.IsChecked=Startup();};
    p.Children.Add(launch);
   }
   var actions=Row();
   var skip=Btn(Text("Пропустить обучение",13),"Пропустить обучение",()=>End(),148,30);
   skip.Foreground=B("#606D80");actions.Children.Add(skip);
   string label=WaitingForReturn?"Все заметки":"Без мыши";
   var alt=Btn(Text(label,13,true),label,KeyboardAction,103,30);
   alt.Background=B("#E6F0FF");alt.Foreground=B("#185D9D");actions.Children.Add(alt);p.Children.Add(actions);
   Tip=new Border{Width=282,Background=B("#FCFDFF"),CornerRadius=new CornerRadius(13),BorderBrush=B("#E1E7EF"),BorderThickness=new Thickness(1),Child=p};
   Tip.Resources["Ink"]=B("#222C39");
   TextElement.SetForeground(Tip,B("#222C39"));TextElement.SetFontFamily(Tip,new FontFamily("Segoe UI"));
   Hint.PlacementTarget=Dock.Sheet;
   Hint.Placement=new[]{PlacementMode.Right,PlacementMode.Bottom,PlacementMode.Left,PlacementMode.Top}[Board.Edge];
   Hint.HorizontalOffset=new[]{8,0,-8,0}[Board.Edge];Hint.VerticalOffset=new[]{0,8,0,-8}[Board.Edge];
   Hint.Child=Tip;Hint.IsOpen=true;
  }
  internal void Activate(){
   if(NeedsRail){Dock.Activate();Dock.Focus();ResumeHint();}
   else if(Sample!=null){RaiseExplicitly(Sample);Sample.Activate();}
  }
  internal void KeyboardAction(){
   if(WaitingForReturn){RestoreHub();return;}
   if(Step==0)ClickSheet(PaletteBook.Single?0:Board.Selected);
  }
  internal void ClickSheet(int colorIndex){
   var r=Display;
   Land(colorIndex,new Point(r.Left+(r.Width-300)/2,r.Top+(r.Height-202)/2),false);
  }
  internal void Land(int index,Point pos,bool motion){
   if(ended||Step!=0)return;
   Step=1;initial=index;hadSingle=PaletteBook.Single;
   RestoreRail();
   var card=new Card{Title="Пробный стикер",X=pos.X,Y=pos.Y,W=300,H=202,Color=index}.Line("");
   var n=Sample=new NoteWindow(card,true);
   // Keep room for the tallest hint even when the practice sheet is resized.
   n.MaxHeight=Math.Max(n.MinHeight,Work(pos.X,pos.Y,300,202).Height-2*152+2*Surface.Pad);
   n.Heading.IsReadOnly=true;n.NewBtn.IsEnabled=false;n.NewBtn.Opacity=.35;n.Heading.Focusable=false;
   n.LocationChanged+=(s,e)=>Reposition();
   n.SizeChanged+=(s,e)=>Reposition();
   n.Show();n.Activate();n.Body.Focus();
   if(motion&&Motion)PaperVisual.Stick(n);
   Explain();
  }
  internal void Observe(NoteWindow n){
   if(ended||n!=Sample||WaitingForReturn||Step==7||exitRequested)return;
   written|=n.Model.Lines.Any(line=>line.Any(p=>!string.IsNullOrWhiteSpace(p.Text)));
   pin|=n.Model.Pinned;
   task|=n.Model.Lines.Any(line=>line.Any(x=>x.Marker=="checked"||x.Marker=="box"));
   alarm|=n.Model.Due>0;color|=n.Model.Color!=initial;
   int target=!written?1:!pin?2:Quick?7:!task?3:!alarm?4:(!color&&!Single)?8:5;
   if(Step!=target){Step=target;Explain();}
  }
  internal void PauseFor(Window window){
   HideHint();
   window.Closed+=(s,e)=>{
    if(!ended&&!NeedsRail&&Sample.IsVisible)Explain();
   };
  }
  void Explain(){
   if(ended||Sample==null)return;
   HideHint();
   var n=Sample;n.Paint();
   n.More.IsEnabled=!Single;n.More.Opacity=Single?.35:1;
   bool done=Step==7||exitRequested;
   int index=Step==8?6:Step==5?Total:Step+1;
   var p=new StackPanel{Margin=new Thickness(13,10,13,10)};
   var head=new DockPanel();var skip=Btn(Text("Пропустить обучение",12),"Пропустить обучение",()=>{if(written){exitRequested=true;Explain();}else End();},136,25);
   skip.Foreground=B("#606D80");
   if(!done){DockPanel.SetDock(skip,System.Windows.Controls.Dock.Right);head.Children.Add(skip);}
   var title=Text(exitRequested?"Закончить обучение?":done?"Всё получилось!":"Шаг "+index+" из "+Total,14,true);
   title.Foreground=B("#185D9D");head.Children.Add(title);p.Children.Add(head);
   string[] tips={"","Напишите на листке своё первое дело. В конце можно сохранить запись.",
    "Нажмите на булавку, чтобы листок оставался поверх окон.",
    "Нажмите на значок с галочкой внизу, чтобы создать список дел.",
    "Нажмите на колокольчик и выберите время. Это пробное напоминание.",
    "Скройте листок крестиком. Затем мы его вернём через Alt + Tab.","",
    "Сохранить запись без напоминания? Можно нажать Ctrl + Enter.",
    "Откройте «…» и выберите другой цвет листка."};
   if(Quick)tips[7]="Готово! Оставить запись на рабочем столе?";
   var msg=Text(exitRequested?"Оставить запись на рабочем столе или убрать пробный листок?":tips[Step],14);msg.TextWrapping=TextWrapping.Wrap;msg.LineHeight=19;msg.Margin=new Thickness(0,4,0,2);p.Children.Add(msg);
   if(done){
    var row=Row();row.Margin=new Thickness(0,8,0,0);
    var save=Btn(Text("Оставить стикер",14,true),"Оставить стикер",Keep,152,32);
    save.Background=B("#E6F0FF");save.Foreground=B("#185D9D");row.Children.Add(save);
    row.Children.Add(Btn(Text("Убрать",14),"Убрать",()=>End(!exitRequested),96));p.Children.Add(row);
   }
   Tip=new Border{Width=282,Background=B("#FCFDFF"),CornerRadius=new CornerRadius(13),BorderBrush=B("#E1E7EF"),BorderThickness=new Thickness(1),Child=p};
   AutomationProperties.SetLiveSetting(Tip,AutomationLiveSetting.Polite);
   Tip.Resources["Ink"]=B("#222C39");TextElement.SetForeground(Tip,B("#222C39"));TextElement.SetFontFamily(Tip,new FontFamily("Segoe UI"));
   var check=(Button)n.FormatBar.Children[n.FormatBar.Children.Count-1];
   foreach(var b in new[]{check,n.More,n.Bell,n.CloseBtn})b.Background=Brushes.Transparent;
   Button hot=Step==2?n.Pin:Step==3?check:Step==4?n.Bell:Step==8?n.More:Step==5?n.CloseBtn:null;
   if(hot!=null)hot.Background=B(Step==3||Step==4?"#C6E5FF":"#44000000");
   n.Refresh();
   Hint.PlacementTarget=n.Sheet;Hint.Placement=PlacementMode.Absolute;
   Hint.Child=Tip;
   Tip.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
   Tip.SizeChanged+=(s,e)=>{if(s==Tip)Reposition();};
   PositionTip(Tip.DesiredSize);
   Hint.IsOpen=n.TrainingAlarm==null&&CurrentMenu?.Owner!=n;
  }
  void Reposition(){
   if(ended||NeedsRail||!Hint.IsOpen||Sample==null||!Sample.IsVisible)return;
   PositionTip(Tip.ActualHeight>0?Tip.RenderSize:Tip.DesiredSize);
  }
  // Use the untransformed sheet, not the animated curl or the shadow.
  void PositionTip(Size size){
   var n=Sample;
   var sheet=new Rect(n.Left+Surface.Pad,n.Top+Surface.Pad,n.Width-2*Surface.Pad,n.Height-2*Surface.Pad);
   var area=Work(sheet.X,sheet.Y,sheet.Width,sheet.Height);
   var pos=TipPosition(area,sheet,size,Step==2||Step==8||Step==5);
   Hint.HorizontalOffset=pos.X;Hint.VerticalOffset=pos.Y;
  }
  internal static Point TipPosition(Rect area,Rect sheet,Size size,bool preferTop){
   const double gap=12,margin=5;
   double x=Clamp(sheet.X+(sheet.Width-size.Width)/2,area.Left+margin,area.Right-size.Width-margin);
   double y=Clamp(sheet.Y+(sheet.Height-size.Height)/2,area.Top+margin,area.Bottom-size.Height-margin);
   double above=sheet.Top-gap-size.Height,below=sheet.Bottom+gap;
   bool topFits=above>=area.Top+margin,bottomFits=below+size.Height<=area.Bottom-margin;
   if(topFits&&(preferTop||!bottomFits))return new Point(x,above);
   if(bottomFits)return new Point(x,below);
   if(sheet.Right+gap+size.Width<=area.Right-margin)return new Point(sheet.Right+gap,y);
   if(sheet.Left-gap-size.Width>=area.Left+margin)return new Point(sheet.Left-gap-size.Width,y);
   // A manually enlarged sheet may fill a small display. Keep both toolbars clear.
   return new Point(x,y);
  }
  internal void Keep(){
   if(ended||Sample==null)return;
   var c=Sample.Model;c.Title="";c.Hidden=false;c.Due=c.RepeatAnchor=0;c.Repeat=0;
   c.X=Sample.Left+23;c.Y=Sample.Top+23;c.W=Sample.Width-46;c.H=Sample.Height-46;
   End(Step==7);CreateNote(c,false);c.Draft=false;Changed();Flush();
  }
  internal void Conceal(){
   if(ended||Sample==null||WaitingForReturn)return;
   if(Step!=5){
    if(Step==7||exitRequested){Keep();return;}
    if(written){exitRequested=true;Explain();}else End(false);
    return;
   }
   Sample.TrainingAlarm?.Close();
   HideHint();Sample.Model.Hidden=true;Sample.Hide();Step=6;BorrowRail();
  }
  internal void ReturnSample(){
   if(!WaitingForReturn||ended)return;
   Step=7;RestoreRail();Sample.Reveal();Explain();
  }
  internal void SaveOnExit(){
   if(written&&Sample!=null&&!ended){
    var c=Sample.Model;if(Board.ActiveSpace!="")c.Space=Board.ActiveSpace;c.Title="";c.Hidden=true;c.Due=c.RepeatAnchor=0;c.Repeat=0;c.Created=DateTime.UtcNow.Ticks;
    Board.Notes.Add(c);Changed();written=false;
   }
  }
  internal void End(bool remember=true){
   if(ended)return;
   ended=true;
   if(NeedsRail)CancelPull();
   Tour=null;RestoreRail();Hint.Child=null;
   if(Sample!=null){
    if(CurrentMenu?.Owner==Sample)CurrentMenu.Dismiss();
    Sample.TrainingAlarm?.Close();
    Sample.AllowClose=true;Sample.Close();
    if(WaitingForReturn&&CurrentMenu!=null)CurrentMenu.Dismiss();
   }
   if(remember&&!Quitting){
    Board.LightPracticeSeen=Board.DesktopPracticeSeen=Board.PracticeSeen=Board.TutorialSeen=Board.HideTips=true;
    Changed();Flush();
   }
   Finished?.Invoke(this,EventArgs.Empty);
  }
 }
}
}

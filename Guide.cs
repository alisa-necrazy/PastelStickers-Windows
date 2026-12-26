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
 internal static void OfferGuide(){if(!Board.DesktopPracticeSeen)OpenGuide();}
 internal static void OpenGuide(){
  if(Quitting)return;
  if(Tour==null){CancelPull();Tour=new Guide();Tour.Start();}
  else Tour.Activate();
 }
 // The lesson borrows the active rail. Its card never enters Board, Cards or Trash.
 internal sealed class Guide {
  internal int Step;
  internal NoteWindow Sample;
  internal bool WaitingForReturn=>Step==6;
  internal bool NeedsRail=>Step==0||WaitingForReturn;
  internal event EventHandler Finished;
  internal readonly Popup Hint=new Popup{AllowsTransparency=true,StaysOpen=true,Focusable=false};
  internal Border Tip;
  Border strip;
  bool ended,borrowed,wasVisible,wasTop,hadSingle;
  double left,top,width,height;
  int initial;
  bool pin,task,alarm,color;
  bool Single=>hadSingle||PaletteBook.Single;
  int Total=>Single?5:6;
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
   var counter=Text((WaitingForReturn?Total:1)+" / "+Total,12,true);counter.Foreground=B("#606D80");
   DockPanel.SetDock(counter,System.Windows.Controls.Dock.Right);head.Children.Add(counter);head.Children.Add(heading);p.Children.Add(head);
   var hint=Text(WaitingForReturn?"Откройте «Все заметки» и нажмите на «Пробный стикер». Можно через Alt + Tab.":"Потяните цветной язычок от края экрана и отпустите на рабочем столе.",14);
   hint.TextWrapping=TextWrapping.Wrap;hint.LineHeight=19;hint.Margin=new Thickness(0,5,0,9);p.Children.Add(hint);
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
   Land(colorIndex,new Point(r.Left+(r.Width-348)/2,r.Top+(r.Height-306)/2),false);
  }
  internal void Land(int index,Point pos,bool motion){
   if(ended||Step!=0)return;
   Step=1;initial=index;hadSingle=PaletteBook.Single;
   RestoreRail();
   var card=new Card{Title="Пробный стикер",X=pos.X,Y=pos.Y,W=348,H=306,Color=index}
    .Line("Купить билет","box").Line("Взять плед и термос","box");
   var n=Sample=new NoteWindow(card,true);
   n.Heading.IsReadOnly=true;n.Body.IsReadOnly=true;n.Body.IsDocumentEnabled=true;
   n.NewBtn.IsEnabled=false;n.NewBtn.Opacity=.3;n.Grip.IsEnabled=false;n.FormatBar.IsEnabled=false;n.FormatBar.Opacity=.45;
   n.Heading.Focusable=false;
   var bar=n.Root.Children.Cast<UIElement>().First(v=>Grid.GetRow(v)==0);
   n.Root.Children.Remove(bar);
   var group=new StackPanel();group.Children.Add(bar);
   strip=new Border{Background=B("#E6F0FF"),Padding=new Thickness(12,7,10,7)};
   AutomationProperties.SetLiveSetting(strip,AutomationLiveSetting.Polite);
   group.Children.Add(strip);At(n.Root,group,0);
   n.Show();n.Activate();n.Pin.Focus();
   if(motion&&Motion)PaperVisual.Stick(n);
   Explain();
  }
  internal void Observe(NoteWindow n){
   if(ended||n!=Sample||WaitingForReturn||Step>=7)return;
   pin|=n.Model.Pinned;
   task|=n.Model.Lines.Any(line=>line.Any(x=>x.Marker=="checked"));
   alarm|=n.Model.Due>0;
   color|=n.Model.Color!=initial;
   int target=!pin?1:!task?2:!alarm?3:(!color&&!Single)?4:5;
   if(Step!=target){Step=target;Explain();}
  }
  void Explain(){
   if(ended||Sample==null)return;
   var n=Sample;
   n.Paint();
   n.More.IsEnabled=!Single;n.More.Opacity=Single?.3:1;
   bool done=Step==7;
   var p=new StackPanel();strip.Child=p;
   var head=new DockPanel();
   var label=done?"Готово":"Пропустить обучение";
   var skip=Btn(Text(label,13,done),label,()=>End(),done?82:145,26);
   skip.Foreground=B(done?"#185D9D":"#606D80");if(done)skip.Background=B("#D6E8FF");
   DockPanel.SetDock(skip,System.Windows.Controls.Dock.Right);head.Children.Add(skip);
   var title=Text(done?"Всё получилось!":"Шаг "+Math.Min(Step+1,Total)+" из "+Total,14,true);
   title.Foreground=B("#185D9D");head.Children.Add(title);p.Children.Add(head);
   string[] tips={"","Нажмите на булавку вверху, чтобы закрепить этот листок поверх окон.",
    "Поставьте галочку рядом с любым делом в списке ниже.",
    "Нажмите на колокольчик внизу и задайте время. Уведомления не будет.",
    "Нажмите «…» и выберите другой цвет для этого стикера.",
    "Нажмите крестик вверху. Листок скроется, а затем мы его вернём.","",
    "Листок вернулся. Нажмите «Готово», чтобы убрать пробную запись."};
   var msg=Text(tips[Step],14);msg.TextWrapping=TextWrapping.Wrap;msg.LineHeight=19;
   msg.Foreground=B("#222C39");msg.Margin=new Thickness(0,2,0,3);p.Children.Add(msg);
   foreach(var b in new[]{n.Pin,n.More,n.Bell,n.CloseBtn}){
    b.BorderThickness=new Thickness(0);
    if(b!=n.Pin)b.Background=Brushes.Transparent;
   }
   Button hot=Step==1?n.Pin:Step==3?n.Bell:Step==4?n.More:Step==5?n.CloseBtn:null;
   if(hot!=null)hot.Background=B(Step==3?"#C6E5FF":"#44000000");
   n.Refresh();
  }
  internal void Conceal(){
   if(ended||Sample==null||WaitingForReturn)return;
   if(Step==7){End();return;}
   if(Step<5){End();return;}
   Sample.TrainingAlarm?.Close();
   Sample.Model.Hidden=true;Sample.Hide();Step=6;BorrowRail();
  }
  internal void ReturnSample(){
   if(!WaitingForReturn||ended)return;
   Step=7;RestoreRail();Sample.Reveal();Explain();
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
    Board.DesktopPracticeSeen=Board.PracticeSeen=Board.TutorialSeen=Board.HideTips=true;
    Changed();Flush();
   }
   Finished?.Invoke(this,EventArgs.Empty);
  }
 }
}
}

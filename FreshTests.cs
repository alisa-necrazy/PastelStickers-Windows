#if TEST
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Automation;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static void StartupTests(string stage){
  Func<Surface> offer=()=>Application.Current.Windows.OfType<Surface>().SingleOrDefault(w=>w.Title==StartupQuestion);
  Action reset=()=>{Host.Board.StartupHandled=false;File.Delete(TestRunFile);};
  Action toggle=()=>{
   Host.List();var menu=CurrentMenu;
   Pick(menu,"Настройки");Pick(menu,"Общие");Pick(menu,StartupLabel);
   menu.Dismiss();
  };
  if(stage=="startup-new"){
   Assert(Startup()&&Host.Board.StartupHandled&&offer()==null,"fresh profile enables startup without an upgrade prompt");
   Assert(File.ReadAllText(TestRunFile)=="\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\"","quoted executable path");
   OfferGuide();WaitForSlide();
   var panel=(StackPanel)Tour.Tip.Child;
   var box=panel.Children.OfType<CheckBox>().Single();
   Assert(box.IsChecked==true&&box.ActualWidth>0,"visible first run opt-out");
   box.IsChecked=false;box.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
   Assert(!Startup()&&box.IsChecked==false,"first run opt-out");
   Tour.End();return;
  }
  if(stage=="startup-off"||stage=="startup-declined"){
   HandleStartup(false);
   Assert(Host.Board.StartupHandled&&offer()==null&&!Startup(),"no repeat after opt-out or decline");
   toggle();Assert(Startup(),"settings enable");toggle();Assert(!Startup(),"settings disable");return;
  }
  if(stage=="startup-on"){
   Assert(Startup(),"accepted setting persisted across restart");
   Host.Board.StartupHandled=false;HandleStartup(false);
   Assert(offer()==null&&Startup(),"already enabled users never asked");
   File.Delete(TestRunFile);HandleStartup(false);
   Assert(offer()==null&&!Startup(),"external removal respected");return;
  }
  reset();
  if(stage=="startup-failure"){
   DenyStartup=true;HandleStartup(true);
   Assert(!Startup()&&Host.Board.StartupHandled,"write failure does not block launch");
   Assert(Application.Current.Windows.OfType<Surface>().Any(w=>w.Title=="Автозапуск"),"failure has a visible explanation");
   DenyStartup=false;toggle();Assert(Startup(),"retry in settings");return;
  }
  if(stage=="startup-private"){
   Private(true);HandleStartup(false);
   Assert(offer()==null&&!Host.Board.StartupHandled,"defer until private mode ends");
   Private(false);
  }else HandleStartup(false);
  var prompt=offer();
  Assert(prompt!=null&&!Startup(),"upgrade asks before enabling");
  if(stage=="startup-prompt"){WaitForSlide();Snap(prompt,"startup-offer");}
  bool accept=stage=="startup-accept";
  Pick(prompt,accept?"Включить":stage=="startup-prompt"?"Нет, спасибо":"Закрыть");
  HandleStartup(false);
  Assert(offer()==null&&Startup()==accept,"prompt consumed once and choice respected");
 }
 static void Fresh(string stage){
  if(stage=="restored"){
   Assert(Host.Board.PrivateMode&&!Host.Dock.IsVisible&&Cards.All(n=>!n.IsVisible),"private startup hides even pinned notes");
   RestoreHub();WaitForSlide();Snap(Hub,"private");
   Assert(!Buttons(Hub).Any(b=>b.Tag is string),"private collection contains no note rows");
   Pick(Hub,"Вернуть заметки");WaitForSlide();
   Assert(!Host.Board.PrivateMode&&Host.Board.ActiveSpace=="Работа"&&Cards.Count(n=>n.IsVisible)==1,"resume correct workspace");
   Assert(Cards.Last().Model.Favorite&&Host.Board.FavoriteColors.Count==1,"favorites persisted");
   Assert(Host.Board.DefaultDelay==30&&Host.Board.DefaultRepeat==1,"reminder defaults persisted");
   Assert(Cards.Last().Body!=null&&Cards.Last().Model.Title=="План дня","template persisted");return;
  }
  Assert(Updates.Running.ToString(3)=="1.13.2","build version");
  var now=new DateTime(2026,12,31,13,30,0);
  Assert(NoteWindow.ParseTime("ЗАВТРА в 15:00",now)==new DateTime(2027,1,1,15,0,0),"Russian date year rollover");
  Assert(NoteWindow.ParseTime("позвонить послезавтра 09.30",now)==new DateTime(2027,1,2,9,30,0),"day after tomorrow");
  Assert(!NoteWindow.ParseTime("сегодня в 11:00",now).HasValue&&!NoteWindow.ParseTime("завтра 26:00",now).HasValue,"invalid dates ignored");
  OfferGuide();Assert(Tour.Quick&&Tour.Step==0,"3-step starter");
  Tour.KeyboardAction();var n=Tour.Sample;n.Body.AppendText("Звонок");Click(n.Pin);
  Assert(Tour.Step==7&&Tour.Hint.IsOpen,"short tour directly finishes on pin");Tour.Keep();Assert(Cards.Last().Model.Pinned,"kept pin");
  n=Cards.Last();n.Body.AppendText(" завтра в 15:00");n.Suggest();
  Assert(n.Suggested.HasValue&&n.Model.Due==0&&n.Alert.IsVisible,"time offered without scheduling");Snap(n,"suggest");
  n.Conceal();
  Pick(Application.Current.Windows.OfType<Surface>().First(w=>w.Title=="Заметка скрыта"),"Вернуть");
  Assert(n.IsVisible&&!n.Model.Hidden,"undo hide");
  Host.List();var menu=CurrentMenu;Pick(menu,"Настройки");Pick(menu,"Напоминания");Pick(menu,"Через");Pick(menu,"30 мин");Pick(menu,"Повтор");Pick(menu,"Каждый день");Snap(menu,"alarm-settings");
  Pick(menu,"Назад");Pick(menu,"Оформление");Pick(menu,"Цвет стикеров");Pick(menu,"Один цвет");Pick(menu,"Избранный цвет");Pick(menu,"Отмена");
  Assert(Host.Board.FavoriteColors.Contains("#222222")&&!PaletteBook.Single,"favorite chip saved independently");menu.Dismiss();
  WaitForSlide();n.Reveal();
  for(int tries=0;tries<4&&!n.SelectionBar.IsOpen;tries++){
   n.Activate();n.Body.Focus();n.Body.Selection.Select(n.Body.Document.ContentStart,n.Body.Document.ContentEnd);n.UpdateLayout();n.ShowSelection();WaitForSlide();
  }
  Assert(n.SelectionBar.IsOpen,"selection popup");Click(Buttons(n.SelectionBar.Child).First(b=>AutomationProperties.GetName(b)=="Список задач"));
  Assert(n.Model.Lines[0][0].Marker=="box","floating checklist action");
  var rich=new Editor(new Card().Line("раз","checked").Line("два").Line("три"));
  rich.SelectAll();rich.Toggle("box");var result=rich.Snapshot();
  Assert(result[0][0].Marker=="checked"&&result[1][0].Marker=="box"&&result[2][0].Marker=="box","mixed tasks keep checked state "+string.Join("/",result.Select(l=>l[0].Marker??"missing")));
  var original=Cards.Select(w=>w.Model.Hidden).ToArray();
  Host.List();menu=CurrentMenu;Pick(menu,"Рабочие пространства");Pick(menu,"Работа");Snap(menu,"workspace");
  Assert(Cards.All(w=>!w.IsVisible)&&original.SequenceEqual(Cards.Select(w=>w.Model.Hidden)),"workspaces do not rewrite hidden flags");
  Pick(menu,"Шаблоны");Pick(menu,"План дня");n=Cards.Last();
  Assert(n.Model.Space=="Работа"&&!n.Model.Pinned&&n.Model.Lines.Count==3,"template and current space");
  n.Options();Pick(CurrentMenu,"В избранное");CurrentMenu.Dismiss();
  Host.List();menu=CurrentMenu;Pick(menu,"Избранные");Assert(menu.Results.Children.Count==1&&!n.Model.Pinned,"favorite independent of pin");
  Pick(menu,"Фильтры");Pick(menu,"Зелёный");Pick(menu,"Фильтры");Snap(menu,"filtered");Pick(menu,"Сбросить фильтры");
  Assert(menu.Results.Children.Count==1&&menu.Results.Children[0] is Button,"filters can be reset while collapsed");
  menu.Dismiss();ChangeSpace("");Assert(Cards.All(w=>w.IsVisible),"all workspaces");
  n.Model.Due=DateTime.UtcNow.AddSeconds(-1).Ticks;ChangeSpace("Работа");
  Private(true);Tick();Assert(!Host.Dock.IsVisible&&!Cards.Any(w=>w.IsVisible)&&!Application.Current.Windows.OfType<Surface>().Any(w=>w.Title=="Напоминание"),"privacy suppresses notification text");
  Private(false);Assert(Application.Current.Windows.OfType<Surface>().Any(w=>w.Title=="Напоминание"),"delayed notification shown after privacy");
  Private(true);Flush();Assert(File.Exists(Data.FileName+".before-1.13"),"migration backup");
 }
}
}
#endif

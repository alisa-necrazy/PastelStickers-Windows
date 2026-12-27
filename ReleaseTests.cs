#if TEST
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static void RestartTests(string stage){
  const string title="Сохранено перед перезапуском";
  if(stage=="restart-child"){
   Assert(Host.Board.Notes.First().Title==title&&Host.Board.UpdatesOff,"new process restores notes and update preference");
   File.WriteAllText(Path.Combine(Dir,"restarted.txt"),"OK");Quit();return;
  }
  Host.Board.StartupHandled=true;
  UpdateError(new UnauthorizedAccessException());
  Assert(updateNotice!=null,"write failure offers manual download");
  Snap(updateNotice,"update-error");Pick(updateNotice,"Закрыть");
  Assert(updateNotice==null,"close update notice");
  UpdateResult(new Updates.Package(Updates.Running,new string('0',64)));
  Pick(updateNotice,RestartLabel);
  Assert(!Quitting&&File.Exists(Path.Combine(Dir,"warnings.txt")),"reject changed executable before restart");
  var path=typeof(Tests).Assembly.Location;
  string hash;
  using(var sha=System.Security.Cryptography.SHA256.Create())
   hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
  var package=new Updates.Package(Updates.Running,hash);
  UpdateResult(package);var notice=updateNotice;
  ShowUpdateNotice();Assert(updateNotice==notice,"one notice");
  for(int i=0;i<33;i++)WaitForSlide();
  Assert(notice.IsVisible,"restart notice lasts beyond eight seconds");
  Snap(notice,"update-ready");
  Private(true);Assert(updateNotice==null,"privacy hides notice");
  Private(false);Assert(updateNotice!=null,"restore notice after privacy");
  Pick(updateNotice,"Позже");ShowUpdateNotice();
  Assert(updateNotice==null,"later dismisses without repeating");
  OpenPanel(true);var m=CurrentMenu;Pick(m,"Настройки");Pick(m,"Данные и обновления");Pick(m,"Обновления");
  Pick(m,"Обновлять автоматически");Snap(m,"update-settings");
  var warning=Path.Combine(Dir,"warnings.txt");
  File.Delete(warning);
  using(var locked=File.Open(Data.FileName+".tmp",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
   Changed();Pick(m,RestartLabel);
   Assert(!Quitting&&File.Exists(warning),"failed save blocks restart");
  }
  Host.Board.Notes.First().Title=title;Changed();
  Pick(m,RestartLabel);Assert(Quitting,"restart requested via settings");
 }
 static void ReleaseTests(string stage){
  if(stage=="update"){
   var text=File.ReadAllText(Path.Combine(Dir,"update.txt"));
   var bytes=File.ReadAllBytes(Path.Combine(Dir,"PastelStickers.exe"));
   var path=Path.Combine(Dir,"previous.exe");
   var before=File.ReadAllBytes(path);
   var version=Updates.Verify(text,out var hash);
   Assert(version==Updates.Running&&hash.Length==64,"signed manifest matches current build");
   Assert(Updates.Allowed(new Uri(Updates.Releases))&&!Updates.Allowed(new Uri("http://github.com"))&&!Updates.Allowed(new Uri("https://github.com.example.com"))&&!Updates.Allowed(new Uri("https://x@github.com")),"restrict redirect destinations and protocol");
   foreach(string fake in new[]{text.Replace(Updates.Running.ToString(3),"9.9.0"),text.Replace(hash,new string('0',64)),text+"x","",text.Replace("Windows","Mac")}){
    bool rejected=false;try{Updates.Verify(fake,out _);}catch{rejected=true;}
    Assert(rejected,"reject invalid manifest");
   }
   var fakeBytes=(byte[])bytes.Clone();fakeBytes[100]^=1;
   bool invalid=false;try{Updates.Install(path,text,fakeBytes,CancellationToken.None);}catch(InvalidDataException){invalid=true;}
   Assert(invalid&&before.SequenceEqual(File.ReadAllBytes(path)),"altered download leaves old app intact");
   bool cancelled=false;try{Updates.Install(path,text,bytes,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
   Assert(cancelled&&before.SequenceEqual(File.ReadAllBytes(path))&&!Directory.GetFiles(Dir,"*.tmp").Any(),"cancel cleans up");
   Assert(Updates.Install(path,text,bytes,CancellationToken.None),"replace previous build");
   Assert(File.ReadAllBytes(path+".previous").SequenceEqual(before)&&File.ReadAllBytes(path).SequenceEqual(bytes),"both files match");
   Assert(!Updates.Install(path,text,bytes,CancellationToken.None),"no reinstall");
   var package=new Updates.Package(version,hash);package.Validate(path);
   bool rejectedOld=false;
   try{package.Validate(path+".previous");}catch(InvalidDataException){rejectedOld=true;}
   Assert(rejectedOld,"restart validation accepts the signed file and rejects the previous one");
   return;
  }
  if(stage=="tour2"){
   OfferGuide();Assert(Tour==null&&Host.Board.TutorialSeen,"skip persists across launch");
   Assert(Host.Board.UpdatesOff,"manual only survives restart");
   OpenPanel(true);var m=CurrentMenu;Pick(m,"Настройки");Pick(m,"Как пользоваться");
   Assert(Tour!=null&&Tour.Step==0,"can replay in settings");
   var beforeNotes=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Host.Board.Notes);
   Assert(TeachingRail&&Tour.Hint.IsOpen&&Host.Dock.IsVisible&&Host.Dock.Topmost,"actual rail exposed");
   var r=Ui.Work(Host.Dock.Left+23,Host.Dock.Top+23,1,1);
   var a=new Point(r.Left+5,r.Top+r.Height/2);var b=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
   var choice=Host.Board.Selected;
   BeginPull(a,1);Track(new Point(a.X+21,a.Y));Assert(!Tour.Hint.IsOpen,"hide hint during pull");CancelPull();
   Assert(Tour.Hint.IsOpen&&Tour.Sample==null,"cancel pull returns to hint");
   BeginPull(a,2);FinishPull(new Point(a.X+22,a.Y));Assert(Tour.Sample==null,"short pull stays on rail");
   BeginPull(a,3);Track(b);Assert(pull.Detached,"real detachment threshold");
   FinishPull(b);WaitForSlide();
   var n=Tour.Sample;
   Assert(Tour.Step==1&&n.Training&&n.Model.Color==3&&n.IsVisible&&!Host.Dock.Topmost,"drop produces native note");
   Assert((Switcher.Style(n)&0x40080)==0x80&&!Cards.Contains(n)&&Host.Board.Selected==choice,"sample isolated, no switcher item");
   Assert(Math.Abs(n.Left+23-(b.X-150))<2&&Math.Abs(n.Top+23-(b.Y-21))<2,"desktop landing");
   Snap(n,"landed");n.Body.AppendText("Купить билет");Assert(Tour.Step==2,"real input");Click(n.Pin);Assert(n.Topmost&&Tour.Step==3,"pin true topmost");Snap(n,"pin");
   Pick(n,"Список задач");n.UpdateLayout();
   var t=(Border)((System.Windows.Documents.InlineUIContainer)((System.Windows.Documents.Paragraph)n.Body.Document.Blocks.FirstBlock).Inlines.FirstInline).Child;
   Assert(t.IsEnabled&&t.Focusable,"checkbox usable");KeyPress(t,Key.Space);Assert(Tour.Step==4&&(string)t.Tag=="checked","real checklist");Snap(n,"checked");
   Click(n.Bell);Assert(n.TrainingAlarm!=null&&n.TrainingAlarm.IsVisible,"normal alarm dialog");Pick(n.TrainingAlarm,"Отмена");
   Assert(n.TrainingAlarm==null&&Tour.Step==4,"cancel alarm stays on step");
   Click(n.Bell);Pick(n.TrainingAlarm,"Установить");Assert(Tour.Step==8&&n.Model.Due>0,"alarm changed just the sample");
   Snap(n,"time");Click(n.More);Snap(CurrentMenu,"colors");Pick(CurrentMenu,Ui.Names[0]);
   Assert(Tour.Step==5&&n.Model.Color==0,"real color menu");
   Click(n.CloseBtn);Assert(Tour.WaitingForReturn&&n.Model.Hidden&&!n.IsVisible&&Tour.Hint.IsOpen,"real hide");
   RestoreHub();WaitForSlide();Assert(Host.Hub.Results.Children.Count==Cards.Count+1,"sample in real collection");
   Snap(Host.Hub,"return");Pick(Host.Hub,"Пробный стикер");
   Assert(Tour.Step==7&&n.IsVisible&&!n.Model.Hidden,"real restore");Snap(n,"end");
   Click(Buttons(Tour.Tip).First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="Убрать"));Assert(Tour==null&&!n.IsVisible,"finish and remove");Flush();
   Assert(beforeNotes==new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Host.Board.Notes),"no changes to notes");
   Assert(!File.ReadAllText(Data.FileName).Contains(n.Model.Id)&&!Host.Board.Trash.Any(q=>q.Id==n.Model.Id),"no residue in store or trash");
   Host.Board.Dark=true;OpenGuide();KeyPress(Host.Dock,Key.Escape);Assert(Tour==null,"escape before tear");
   Host.Board.DockHidden=true;Host.Dock.Hide();
   foreach(var style in new[]{0,1,2,3,4}){
    Host.Board.DockStyle=style;DrawDock();var orig=Host.Board.DockX;
    OpenGuide();Assert(TeachingRail&&Host.Dock.IsVisible&&Tabs[0]!=null,"force rail "+style);
    Tour.KeyboardAction();Assert(!Host.Dock.IsVisible&&Host.Board.DockStyle==style&&Host.Board.DockX==orig,"restore user panel "+style);
    var sample=Tour.Sample;Click(sample.Pin);Click(Buttons(Tour.Tip).First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="Пропустить обучение"));
    Assert(Tour==null&&!sample.IsVisible&&!Host.Board.Trash.Any(q=>q.Id==sample.Model.Id),"skip pinned temporary sample "+style);
   }
   Host.Board.DockHidden=false;Host.Board.DockStyle=Rail;Host.Dock.Show();
   PaletteBook.Load(new ColorChoice{Mode=1,Single="#222222"});
   for(int edge=0;edge<4;edge++){
    Host.Board.Edge=edge;DrawDock();OpenGuide();
    var start=new Point(Host.Dock.Left+Host.Dock.Width/2,Host.Dock.Top+Host.Dock.Height/2);
    BeginPull(start,0);Track(b);FinishPull(b);
    var page=Tour.Sample;
    Assert(page!=null&&page.IsVisible&&!page.More.IsEnabled,"single color drop from edge "+edge);
    page.Body.AppendText("Прогулка");Click(page.Pin);Pick(page,"Список задач");page.UpdateLayout();
    var check=(Border)((System.Windows.Documents.InlineUIContainer)((System.Windows.Documents.Paragraph)page.Body.Document.Blocks.FirstBlock).Inlines.FirstInline).Child;
    KeyPress(check,Key.Space);Click(page.Bell);Pick(page.TrainingAlarm,"Установить");
    Assert(Tour.Step==5,"single color skips recoloring "+edge);
    Click(page.CloseBtn);Assert(Tour.WaitingForReturn,"single color hidden "+edge);
    Tour.End();Assert(!TeachingRail&&!page.IsVisible,"skip while hidden "+edge);
   }
   PaletteBook.Load(Host.Board.Palette);Host.Board.Edge=0;DrawDock();
   ChangeUpdates();Assert(!Host.Board.UpdatesOff,"auto on again");return;
  }
  if(stage=="tour3"){OfferGuide();Assert(Tour==null&&!Host.Board.UpdatesOff,"completion and enabled updates persist");return;}
  Assert(Host.Hub.IsVisible&&Host.Hub.ShowInTaskbar&&Host.Hub.WindowState==WindowState.Minimized,"one minimized collection");
  Assert((Switcher.Style(Host.Hub)&0x40080)==0x40000,"collection appwindow");
  Assert(Cards.All(n=>(Switcher.Style(n)&0x40080)==0x80)&& (Switcher.Style(Host.Dock)&0x40080)==0x80,"real toolwindow styles on all notes and rail");
  var states=Cards.Select(n=>n.Model.Pinned).ToArray();
  Host.Hub.WindowState=WindowState.Normal;Host.Hub.Activate();WaitForSlide();
  Assert(Host.CurrentMenu==Host.Hub&&Host.Hub.Results.Children.Count==Cards.Count,"restore via task switcher");
  Snap(Host.Hub,"hub");Host.Hub.Search.Text="лепки";Assert(Host.Hub.Results.Children.Count==1,"hub search");
  Pick(Host.Hub,"Идеи для сайта");Assert(Host.Hub.WindowState==WindowState.Minimized&&Cards.Last().IsVisible,"select note and minimize collection");
  Host.Dock.Hide();RestoreHub();WaitForSlide();Assert(Host.Hub.Search.Text=="лепки"&&Host.Hub.Results.Children.Count==1,"preserve search");Host.Hub.Search.Clear();
  Pick(Host.Hub,"Миниатюры");Snap(Host.Hub,"hub-grid");Pick(Host.Hub,"Список");
  Host.Hub.Close();Assert(Host.Hub.IsVisible&&Host.Hub.WindowState==WindowState.Minimized,"close minimizes without losing task switcher");
  Assert(states.SequenceEqual(Cards.Select(n=>n.Model.Pinned)),"pins unaffected");Host.Dock.Show();
  Assert(!Host.Board.TutorialSeen&&!Host.Board.UpdatesOff,"first launch defaults");
  var ids=Cards.Select(n=>n.Model.Id).ToArray();
  OfferGuide();Assert(Tour!=null&&Tour.Step==0,"auto guide");var first=Tour;
  OfferGuide();Assert(first==Tour&&Tour.Hint.IsOpen,"only one desktop prompt");
  Assert(!Application.Current.Windows.OfType<Window>().Any(w=>w.Title=="Знакомство со стикерами"),"no separate practice window");
  Host.Dock.UpdateLayout();Snap(Host.Dock,"rail");
  var tip=Tour.Tip;tip.UpdateLayout();
  var img=new System.Windows.Media.Imaging.RenderTargetBitmap((int)tip.ActualWidth,(int)tip.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
  img.Render(tip);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(img));
  using(var f=File.Create(Path.Combine(Dir,"hint.png")))enc.Save(f);
  Click(Buttons(tip).First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="Пропустить обучение"));
  Assert(Tour==null&&Host.Board.DesktopPracticeSeen,"skip");
  Assert(ids.SequenceEqual(Cards.Select(n=>n.Model.Id)),"no sample notes added");
  OpenPanel(true);var menu=CurrentMenu;Pick(menu,"Настройки");Snap(menu,"menu19");Pick(menu,"Данные и обновления");Pick(menu,"Обновления");Snap(menu,"updates");
  Pick(menu,"Обновлять автоматически");Assert(Host.Board.UpdatesOff,"auto toggle");
  Pick(menu,"Назад");Pick(menu,"Как пользоваться");Assert(Tour!=null,"replay after skip");Tour.End();
 }
}
}
#endif

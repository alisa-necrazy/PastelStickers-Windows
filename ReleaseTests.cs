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
 static void ReleaseTests(string stage){
  if(stage=="update"){
   var text=File.ReadAllText(Path.Combine(Dir,"update.txt"));
   var bytes=File.ReadAllBytes(Path.Combine(Dir,"PastelStickers.exe"));
   var path=Path.Combine(Dir,"previous.exe");
   var before=File.ReadAllBytes(path);
   var version=Updates.Verify(text,out var hash);
   Assert(version==Updates.Running&&hash.Length==64,"signed manifest matches current build");
   Assert(Updates.Allowed(new Uri(Updates.Releases))&&!Updates.Allowed(new Uri("http://github.com"))&&!Updates.Allowed(new Uri("https://github.com.example.com"))&&!Updates.Allowed(new Uri("https://x@github.com")),"restrict redirect destinations and protocol");
   foreach(string fake in new[]{text.Replace("1.10.0","9.9.0"),text.Replace(hash,new string('0',64)),text+"x","",text.Replace("Windows","Mac")}){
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
   return;
  }
  if(stage=="tour2"){
   OfferGuide();Assert(Tour==null&&Host.Board.TutorialSeen,"skip persists across launch");
   Assert(Host.Board.UpdatesOff,"manual only survives restart");
   OpenPanel(true);var m=CurrentMenu;Pick(m,"Настройки");Pick(m,"Как пользоваться");
   Assert(Tour!=null&&Tour.Step==0,"can replay in settings");
   var beforeNotes=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Host.Board.Notes);
   Assert((Switcher.Style(Tour)&0x80)!=0,"no tour in Alt Tab");
   Tour.StartPull(3,new Point(9,145));Tour.MovePull(new Point(178,125));Snap(Tour,"drag");
   Tour.FinishPull(new Point(480,125));Assert(!Tour.Done,"outside release cancels");
   Tour.StartPull(1,new Point(9,60));Tour.MovePull(new Point(211,105));Tour.FinishPull(new Point(211,105));
   Assert(Tour.Done&&Tour.Shade==1,"drop the chosen color");Snap(Tour,"landed");
   Pick(Tour,"Далее");Snap(Tour,"guide1");Pick(Tour,"Закрепить");Assert(Tour.Topmost&&Tour.Done,"pin");
   Pick(Tour,"Открепить");Assert(!Tour.Topmost&&!Tour.Done,"unpin");Pick(Tour,"Закрепить");
   Pick(Tour,"Далее");Pick(Tour,"Отметить дело");Assert(Tour.Done,"task");Snap(Tour,"guide2");
   Pick(Tour,"Далее");Pick(Tour,"Напоминание");Snap(Tour,"guide3");Pick(Tour,"Через 10 минут");Assert(Tour.Done,"reminder");
   Pick(Tour,"Далее");Pick(Tour,"Другие действия");Snap(Tour,"guide4");Pick(Tour,"Розовый");Assert(Tour.Done&&Tour.Shade==3,"color");
   Pick(Tour,"Далее");Pick(Tour,"Скрыть стикер");Assert(Tour.HiddenSample&&!Tour.Done,"conceal sample");
   Pick(Tour,"Все заметки");Pick(Tour,"Поездка к озеру");Assert(!Tour.HiddenSample&&Tour.Done,"reveal sample");Snap(Tour,"guide5");
   Assert(beforeNotes==new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(Host.Board.Notes),"practice never edits notes");
   Pick(Tour,"Готово");Assert(Tour==null,"finish");
   Host.Board.Dark=true;OpenGuide();Snap(Tour,"guide-dark");KeyPress(Tour,Key.Escape);Assert(Tour==null,"escape");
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
  Host.Dock.Hide();RestoreHub();WaitForSlide();Assert(Host.Hub.Search.Text==""&&Host.Hub.Results.Children.Count==Cards.Count,"hidden rail and fresh search");
  Pick(Host.Hub,"Миниатюры");Snap(Host.Hub,"hub-grid");Pick(Host.Hub,"Список");
  Host.Hub.Close();Assert(Host.Hub.IsVisible&&Host.Hub.WindowState==WindowState.Minimized,"close minimizes without losing task switcher");
  Assert(states.SequenceEqual(Cards.Select(n=>n.Model.Pinned)),"pins unaffected");Host.Dock.Show();
  Assert(!Host.Board.TutorialSeen&&!Host.Board.UpdatesOff,"first launch defaults");
  var ids=Cards.Select(n=>n.Model.Id).ToArray();
  OfferGuide();Assert(Tour!=null&&Tour.Step==0,"auto guide");var first=Tour;
  OfferGuide();Assert(first==Tour,"only one tutorial");Snap(Tour,"guide0");
  KeyPress(Tour,Key.Right);Assert(Tour.Step==0,"cannot skip exercise by arrow");Pick(Tour,"Оторвать · Голубой");Pick(Tour,"Далее");Pick(Tour,"Назад");Assert(Tour.Step==0,"step back");
  Pick(Tour,"Оторвать · Жёлтый");KeyPress(Tour,Key.Right);Assert(Tour.Step==1,"keyboard next");
  Pick(Tour,"Пропустить обучение");Assert(Tour==null&&Host.Board.TutorialSeen,"skip");
  Assert(ids.SequenceEqual(Cards.Select(n=>n.Model.Id)),"no sample notes added");
  OpenPanel(true);var menu=CurrentMenu;Pick(menu,"Настройки");Snap(menu,"menu19");Pick(menu,"Обновления");Snap(menu,"updates");
  Pick(menu,"Обновлять автоматически");Assert(Host.Board.UpdatesOff,"auto toggle");
  Pick(menu,"Назад");Pick(menu,"Как пользоваться");Assert(Tour!=null,"replay after skip");Tour.Close();
 }
}
}
#endif

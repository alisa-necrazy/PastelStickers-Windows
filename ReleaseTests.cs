#if TEST
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Input;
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
   foreach(string fake in new[]{text.Replace("1.9.0","9.9.0"),text.Replace(hash,new string('0',64)),text+"x","",text.Replace("Windows","Mac")}){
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
   for(int i=1;i<=4;i++){Pick(Tour,"Далее");Assert(Tour.Step==i,"advance page "+i);Snap(Tour,"guide"+i);}
   Pick(Tour,"Готово");Assert(Tour==null,"finish");
   Host.Board.Dark=true;OpenGuide();Snap(Tour,"guide-dark");KeyPress(Tour,Key.Escape);Assert(Tour==null,"escape");
   ChangeUpdates();Assert(!Host.Board.UpdatesOff,"auto on again");return;
  }
  if(stage=="tour3"){OfferGuide();Assert(Tour==null&&!Host.Board.UpdatesOff,"completion and enabled updates persist");return;}
  Assert(!Host.Board.TutorialSeen&&!Host.Board.UpdatesOff,"first launch defaults");
  var ids=Cards.Select(n=>n.Model.Id).ToArray();
  OfferGuide();Assert(Tour!=null&&Tour.Step==0,"auto guide");var first=Tour;
  OfferGuide();Assert(first==Tour,"only one tutorial");Snap(Tour,"guide0");
  Pick(Tour,"Далее");Pick(Tour,"Назад");Assert(Tour.Step==0,"step back");
  KeyPress(Tour,Key.Right);Assert(Tour.Step==1,"keyboard next");
  Pick(Tour,"Пропустить обучение");Assert(Tour==null&&Host.Board.TutorialSeen,"skip");
  Assert(ids.SequenceEqual(Cards.Select(n=>n.Model.Id)),"no sample notes added");
  OpenPanel(true);var menu=CurrentMenu;Pick(menu,"Настройки");Snap(menu,"menu19");Pick(menu,"Обновления");Snap(menu,"updates");
  Pick(menu,"Обновлять автоматически");Assert(Host.Board.UpdatesOff,"auto toggle");
  Pick(menu,"Назад");Pick(menu,"Как пользоваться");Assert(Tour!=null,"replay after skip");Tour.Close();
 }
}
}
#endif

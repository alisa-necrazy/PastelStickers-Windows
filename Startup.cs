using System;
using System.IO;
using Microsoft.Win32;

namespace Stickers {
public static partial class Host {
 internal const string StartupLabel="Запуск при входе в Windows";
 internal const string StartupQuestion="Включить автозапуск?";
 static Surface startupOffer;
 static string StartupCommand=>"\""+exe+"\"";
#if TEST
 // Test runs must never register Test.exe with Windows.
 internal static string TestRunFile=>Path.Combine(Path.GetDirectoryName(exe),"test-autostart.txt");
 internal static bool DenyStartup;
 static string ReadStartup()=>File.Exists(TestRunFile)?File.ReadAllText(TestRunFile):null;
 static void WriteStartup(bool enabled){
  if(DenyStartup)throw new UnauthorizedAccessException();
  if(enabled)File.WriteAllText(TestRunFile,StartupCommand);else File.Delete(TestRunFile);
 }
#else
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string Entry="PastelStickers";
 static string ReadStartup(){
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey))return key?.GetValue(Entry) as string;
 }
 static void WriteStartup(bool enabled){
  using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(enabled)key.SetValue(Entry,StartupCommand,RegistryValueKind.String);
   else key.DeleteValue(Entry,false);
  }
 }
#endif
 internal static bool Startup(){
  try{return string.Equals(ReadStartup(),StartupCommand,StringComparison.OrdinalIgnoreCase);}
  catch(Exception){return false;}
 }
 static void SetStartup(bool enabled){
  try{
   if(Startup()!=enabled)WriteStartup(enabled);
   if(Startup()==enabled)return;
  }catch(Exception){ /* A Windows policy can block the per-user Run key. */ }
  Toast("Автозапуск","Не удалось изменить автозапуск. Проверьте разрешения Windows.","Понятно",null,null,null,10);
 }
 static void ToggleStartup(){
  startupOffer?.Close();
  SetStartup(!Startup());
 }
 internal static void HandleStartup(bool freshProfile){
  // The notes file only records that we handled the default or the offer.
  // Never recreate a registration removed in Windows or in the app.
  if(Board.StartupHandled||Board.PrivateMode||Quitting)return;
  if(freshProfile){
   try{if(string.IsNullOrEmpty(ReadStartup()))SetStartup(true);}
   catch(Exception){Toast("Автозапуск","Не удалось проверить автозапуск в Windows.","Понятно",null,null,null,10);}
  }else if(!Startup()){
   startupOffer=Toast(StartupQuestion,"Открывать «Стикеры» при входе в Windows? Выбор можно изменить в настройках.",
    "Включить",()=>SetStartup(true),"Нет, спасибо",null,0);
   startupOffer.Closed+=(s,e)=>startupOffer=null;
  }
  Board.StartupHandled=true;
  Changed();Flush();
 }
}
}

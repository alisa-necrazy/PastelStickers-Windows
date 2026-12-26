using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
internal static class Updates {
 internal const string Releases="https://github.com/alisa-necrazy/PastelStickers-Windows/releases/";
 const string Modulus="poigoDcnbmcpxdHItOLBYJ0Klta/UOMg3LK81rgAau+drOChKmuAVjqmHzVbjoA88Ff6faGtLFhTp1N06PLdzZ2f+LKNUGvSz5BHOPD29qHPz7kt16VF/sadDpp0AvShePv4m1nf45LHRko2gNJLW7EePIdlGuCXEmEhBbXucvqpG95vlgsR4KInRr3b7WXJ7iLKjVcIeud+5P7IEYexMPmAx7w2j1qAu+prWZPtHunEMmK5RWyBHGmGoUKQoJjHdJG//iGEUzyQ1WmBVuqUF2l3Iq0elTO7gXEZGp0y0Z1BZC3KV78IX8Dy+cE4s/Be+KaykylqmXUmeRszBfRGxHIYB6CYh0eagvafeN6HULBnA+UbKRFO0oaqe8x2V9Mxd10xGvit0eskvM4mpZMMb38R2ax5/TYrHs98v7/SM560qMpHIX3JLKSh0qzXI4BsB9dN/eIYj4vxnqe/E8pPpx+ngs0ayFpwzs8rcJ7QvyPR51tV2S8Zq5Mim5zshAp1";
 internal static readonly Version Running=typeof(Updates).Assembly.GetName().Version;
 internal const int Limit=16*1024*1024;
 internal static bool Allowed(Uri u){
  return u!=null&&u.IsAbsoluteUri&&u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo.Length==0&&
   (u.Host=="github.com"||u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com"||u.Host=="github-releases.githubusercontent.com");
 }
 static byte[] Get(string path,int limit,CancellationToken cancel){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  var u=new Uri(Releases+path);
  for(int hop=0;hop<5;hop++){
   cancel.ThrowIfCancellationRequested();
   if(!Allowed(u))throw new InvalidDataException();
   var request=(HttpWebRequest)WebRequest.Create(u);
   request.UserAgent="PastelStickers/"+Running.ToString(3);
   request.AllowAutoRedirect=false;request.Timeout=15000;request.ReadWriteTimeout=15000;
   using(cancel.Register(request.Abort))
   using(var response=(HttpWebResponse)request.GetResponse()){
    if((int)response.StatusCode>=300&&(int)response.StatusCode<400){
     u=new Uri(u,response.Headers["Location"]??"");continue;
    }
    if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException();
    using(var input=response.GetResponseStream())
    using(var data=new MemoryStream()){
     byte[] chunk=new byte[32768];int n;
     while((n=input.Read(chunk,0,chunk.Length))>0){
      if(data.Length+n>limit)throw new InvalidDataException();
      data.Write(chunk,0,n);
     }
     return data.ToArray();
    }
   }
  }
  throw new InvalidDataException();
 }
 internal static Version Verify(string manifest,out string digest){
  var lines=manifest.Split('\n');
  if(lines.Length!=4||lines[0]!="PastelStickers/Windows/v1"||
   !Version.TryParse(lines[1],out var v)||v.Build<0||v.Revision!=-1||v.ToString()!=lines[1]||
   !System.Text.RegularExpressions.Regex.IsMatch(lines[2],"^[0-9A-F]{64}$"))throw new InvalidDataException();
  using(var rsa=RSA.Create()){
   rsa.ImportParameters(new RSAParameters{Modulus=Convert.FromBase64String(Modulus),Exponent=new byte[]{1,0,1}});
   if(!rsa.VerifyData(Encoding.ASCII.GetBytes(string.Join("\n",lines,0,3)),Convert.FromBase64String(lines[3]),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))
    throw new InvalidDataException();
  }
  digest=lines[2];return new Version(v.Major,v.Minor,v.Build,0);
 }
 static string Hash(byte[] bytes){
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
 }
 internal static Version Installed(string path)=>new Version(FileVersionInfo.GetVersionInfo(path).FileVersion);
 internal static bool Install(string path,string manifest,byte[] bytes,CancellationToken cancel){
  var v=Verify(manifest,out var hash);
  if(bytes.Length>Limit||Hash(bytes)!=hash)throw new InvalidDataException();
  if(v<=Installed(path))return false;
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  bool created=false;
  try{
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    created=true;output.Write(bytes,0,bytes.Length);output.Flush(true);
   }
   if(Hash(File.ReadAllBytes(tmp))!=hash||Installed(tmp)!=v)throw new InvalidDataException();
   cancel.ThrowIfCancellationRequested();
   if(v<=Installed(path))return false;
   File.Replace(tmp,path,path+".previous",true);created=false;return true;
  }finally{if(created&&File.Exists(tmp))File.Delete(tmp);}
 }
 internal static Version Fetch(string path,CancellationToken cancel){
  string manifest=Encoding.UTF8.GetString(Get("latest/download/update.txt",4096,cancel));
  var next=Verify(manifest,out _);
  if(next>Running&&next>Installed(path)){
   var binary=Get("download/v"+next.ToString(3)+"/PastelStickers.exe",Limit,cancel);
   Install(path,manifest,binary,cancel);
  }
  return Installed(path);
 }
}
public static partial class Host {
 static DispatcherTimer updateTimer;
 static CancellationTokenSource checking;
 static string updateStatus="Первая проверка через 15 секунд после запуска.";
 static bool ready;
 static void StartUpdates(){
  if(Board.UpdatesOff)updateStatus="Автообновление отключено. Можно проверить вручную.";
  updateTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
  updateTimer.Tick+=(s,e)=>{updateTimer.Interval=TimeSpan.FromHours(24);if(!Board.UpdatesOff)CheckUpdates(false);};
  updateTimer.Start();
  app.Exit+=(s,e)=>{updateTimer.Stop();checking?.Cancel();};
 }
 internal static void ChangeUpdates(){
  Board.UpdatesOff=!Board.UpdatesOff;Changed();Flush();
  if(Board.UpdatesOff){checking?.Cancel();if(!ready)updateStatus="Автообновление отключено. Можно проверить вручную.";}
  else {
   updateStatus="Автообновление включено.";
#if !TEST
   CheckUpdates(false);
#endif
  }
 }
 static async void CheckUpdates(bool manual){
  if(checking!=null||Quitting||(!manual&&Board.UpdatesOff))return;
  var job=checking=new CancellationTokenSource(TimeSpan.FromMinutes(2));
  updateStatus="Проверяем выпуск на GitHub…";CurrentMenu?.RefreshUpdates();
  try{
   var installed=await Task.Run(()=>Updates.Fetch(exe,job.Token));
   ready=installed>Updates.Running;
   updateStatus=ready?"Версия "+installed.ToString(3)+" готова. Она откроется при следующем запуске.":"Установлена последняя версия.";
   if(ready&&!manual&&!Quitting)Toast("Обновление готово",updateStatus,"Понятно",null,null,null,8);
  }catch(Exception err){
   if(job.IsCancellationRequested&&Board.UpdatesOff&&!manual)return;
   if(err is WebException)updateStatus="Не удалось связаться с GitHub. Проверьте сеть или повторите позже.";
   else if(err is InvalidDataException||err is CryptographicException||err is FormatException)
    updateStatus="Выпуск не прошёл проверку. Обновление отменено.";
   else updateStatus="Не удалось обновить приложение. Проверьте доступ к папке программы.";
  }finally{
   checking=null;job.Dispose();if(!Quitting)CurrentMenu?.RefreshUpdates();
  }
 }
 internal sealed partial class NoteMenu {
  internal void RefreshUpdates(){if(!closing&&page==19)UpdatePage();}
  internal void UpdatePage(){
   var p=Screen(19,"Обновления",352);
   p.Children.Add(Place(Line("Стикеры  "+Updates.Running.ToString(3),16,true),20,3,14,9));
   p.Children.Add(ActionRow("Обновлять автоматически",()=>{ChangeUpdates();UpdatePage();},null,Switch(!Board.UpdatesOff)));
   var details=Text("При запуске и затем раз в сутки проверяем GitHub. Новая версия заработает после перезапуска. Заметки остаются на компьютере.",14);
   details.TextWrapping=TextWrapping.Wrap;details.Foreground=Muted;p.Children.Add(Place(details,20,5,20,7));
   p.Children.Add(Divider());
   var status=Text(updateStatus,14);status.TextWrapping=TextWrapping.Wrap;status.Foreground=Ink;
   p.Children.Add(Place(status,20,5,20,10));
   var check=ActionRow(checking==null?"Проверить сейчас":"Проверяем…",()=>CheckUpdates(true),null,null,-1,true);
   check.IsEnabled=checking==null;p.Children.Add(check);
  }
 }
}
}

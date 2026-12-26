using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
public partial class NoteWindow {
 long lastRevision;
 bool manualTools,growing;
 Grid titleArea;
 Button picture;
 internal Revision SnapshotRevision()=>new Revision{Time=DateTime.UtcNow.Ticks,Title=Model.Title,Lines=Model.Lines,Image=Model.Image};
 internal void BeforeEdit(bool force=false){
  if(Training||Model.Locked)return;
  var now=DateTime.UtcNow.Ticks;
  if(!force&&lastRevision>0&&now-lastRevision<TimeSpan.TicksPerSecond*25)return;
  if(!force&&Host.Empty(Model))return;
  Model.History.Insert(0,SnapshotRevision());lastRevision=now;
  if(Model.History.Count>12)Model.History.RemoveRange(12,Model.History.Count-12);
 }
 internal void RestoreRevision(Revision r){
  if(Model.Locked||!Model.History.Contains(r))return;
  int i=Host.Cards.IndexOf(this);if(i<0)return;
  BeforeEdit(true);Model.Title=r.Title;Model.Lines=r.Lines;Model.Image=r.Image;
  Model.Modified=DateTime.UtcNow.Ticks;Model.Hidden=false;Model.Folded=false;Model.Draft=false;
  Host.CancelReminder(Model);AllowClose=true;Close();
  var replacement=Host.Cards[i]=new NoteWindow(Model);
  replacement.Reveal();Host.Touch(replacement);Host.Flush();
 }
 internal void QueueGrow(){
  if(Training||Model.ManualHeight||Host.Board.DisableGrow||growing||Model.Folded)return;
  growing=true;
  Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
   growing=false;if(!IsVisible||Model.ManualHeight||Model.Folded||Host.Board.DisableGrow)return;
   UpdateLayout();var a=Work(Left+Pad,Top+Pad,Width-46,Height-46);
   double max=Math.Min(a.Height*.64+46,a.Bottom-Top+Pad);
   double extra=Body.ExtentHeight-Body.ViewportHeight;
   if(extra>1&&Height<max)Height=Math.Min(max,Height+Math.Ceiling(extra)+5);
  }));
 }
 internal void SetLock(){
  Heading.IsReadOnly=Body.IsReadOnly=Model.Locked;
  if(SelectionBar!=null){SelectionBar.IsOpen=false;Suggest();}
  Body.IsDocumentEnabled=true;FormatBar.IsEnabled=!Model.Locked;
  titleArea.Visibility=Model.NoTitle||Model.Folded?Visibility.Collapsed:Visibility.Visible;
  Body.ToolTip=Model.Locked?"Запись защищена. Для редактирования откройте «…».":null;
  More.Content=Icon(Model.Locked?"Lock":"Ellipsis",18);Refresh();
 }
 void InstallTools(Grid title){
  titleArea=title;
  var aa=Btn(Text("Aa",14,true),"Форматирование",()=>{manualTools=!manualTools;ShowTools();Body.Focus();},32,30);
  FormatBar.Children.Insert(0,aa);
  Body.SelectionChanged+=(s,e)=>ShowTools();
  Body.LostKeyboardFocus+=(s,e)=>{if(!foot.IsKeyboardFocusWithin){manualTools=false;ShowTools();}};
  Body.PreviewKeyDown+=(s,e)=>{
   if(Model.Locked&&e.Key==Key.V){e.Handled=true;return;}
   if(!Training&&!Model.Locked&&e.Key==Key.V&&Keyboard.Modifiers==ModifierKeys.Control){
    try{if(Clipboard.ContainsImage()&&!Clipboard.ContainsText()){e.Handled=true;PasteImage();}}catch(Exception ex){Host.Warn(ex.Message);}
   }
  };
  Body.PreviewMouseLeftButtonDown+=(s,e)=>{
   if(Keyboard.Modifiers!=ModifierKeys.Control)return;
   var pos=Body.GetPositionFromPoint(e.GetPosition(Body),false);
   if(pos?.Paragraph==null)return;
   string line=new TextRange(pos.Paragraph.ContentStart,pos.Paragraph.ContentEnd).Text;
   int offset=new TextRange(pos.Paragraph.ContentStart,pos).Text.Length;
   foreach(System.Text.RegularExpressions.Match link in Links(line)){
    if(offset<link.Index||offset>link.Index+link.Length)continue;
    e.Handled=true;OpenLink(link.Value);break;
   }
  };
  picture=Btn(null,"Открыть изображение",OpenImage,54,46);
  picture.VerticalAlignment=VerticalAlignment.Bottom;picture.HorizontalAlignment=HorizontalAlignment.Right;
  picture.Margin=new Thickness(0,0,24,8);At(Root,picture,2);
  RenderImage();SetLock();ShowTools();
 }
 internal static System.Text.RegularExpressions.MatchCollection Links(string s)=>System.Text.RegularExpressions.Regex.Matches(s,@"https?://[^\s<>""«»]+",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 internal static void OpenLink(string link){
  if(!Uri.TryCreate(link.TrimEnd('.',',',')','!',';',':'),UriKind.Absolute,out var uri)||!string.IsNullOrEmpty(uri.UserInfo)||(uri.Scheme!="https"&&uri.Scheme!="http"))return;
  try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}catch(Exception ex){Host.Warn(ex.Message);}
 }
 void ShowTools(){
  AdjustBell();bool expanded=manualTools;
  for(int i=1;i<=6;i++)FormatBar.Children[i].Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
  double factor=expanded?Clamp((Width-46-58)/214,.8,1):1;
  FormatBar.LayoutTransform=factor<1?new ScaleTransform(factor,factor):Transform.Identity;
  FormatBar.Children[0].Opacity=expanded?.6:1;
 }
 internal static BitmapImage Decode(string data){
  if(string.IsNullOrEmpty(data)||data.Length>1500000)return null;
  try{
   var raw=Convert.FromBase64String(data);
   if(raw.Length<33||raw[0]!=137||raw[1]!=80||raw[2]!=78||raw[3]!=71)return null;
   for(int i=16;i<=20;i+=4)if(raw[i]!=0||raw[i+1]!=0||raw[i+2]*256+raw[i+3]>480)return null;
   using(var stream=new MemoryStream(raw)){
    var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;img.EndInit();img.Freeze();return img;
   }
  }catch{return null;}
 }
 internal void PasteImage(){
  if(Model.Locked||Training)return;
  try{
   var img=Clipboard.GetImage();if(img==null){Host.Warn("Скопируйте изображение и нажмите Ctrl + V в тексте заметки.");return;}
   double ratio=Math.Min(1,480.0/Math.Max(img.PixelWidth,img.PixelHeight));
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(new TransformedBitmap(img,new ScaleTransform(ratio,ratio))));
   using(var buffer=new MemoryStream()){enc.Save(buffer);if(buffer.Length>1000000)throw new InvalidDataException("Выберите изображение поменьше.");ChangeImage(Convert.ToBase64String(buffer.ToArray()));}
  }catch(Exception ex){Host.Warn(ex.Message);}
 }
 internal void ChangeImage(string data){if(Model.Locked)return;BeforeEdit(true);Model.Image=data;RenderImage();Edit();Host.Flush();}
 void RenderImage(){
  var img=Decode(Model.Image);picture.Visibility=img==null||Model.Folded?Visibility.Collapsed:Visibility.Visible;
  picture.Content=img==null?null:new Image{Source=img,Stretch=Stretch.Uniform};
  Body.Margin=new Thickness(13,Model.NoTitle?9:0,img!=null?84:Model.Code?50:12,5);
 }
 void OpenImage(){
  var w=new Surface{Owner=this,Title="Изображение",Topmost=true};w.Put(Left+Pad,Top+Pad,510,510);
  w.Root.Children.Add(new Image{Source=Decode(Model.Image),Stretch=Stretch.Uniform,Margin=new Thickness(16)});
  var x=Tool("X","Закрыть",w.Close);x.VerticalAlignment=VerticalAlignment.Top;x.HorizontalAlignment=HorizontalAlignment.Right;x.Background=B("#FCFDFF");w.Root.Children.Add(x);
  w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)w.Close();};w.ShowDialog();
 }
 internal void ToggleTitle(){Model.NoTitle=!Model.NoTitle;SetLock();RenderImage();Host.Changed();Host.Flush();}
 internal void SyncFold(){
  if(titleArea==null)return;
  titleArea.Visibility=Model.Folded||Model.NoTitle?Visibility.Collapsed:Visibility.Visible;
  picture.Visibility=Model.Folded||picture.Content==null?Visibility.Collapsed:Visibility.Visible;
  int total=Model.Lines.Count(l=>l.Any(p=>p.Marker=="box"||p.Marker=="checked"));
  if(Model.Folded&&total>0)foldedTitle.Text=Model.Lines.Count(l=>l.Any(p=>p.Marker=="checked"))+"/"+total+"   "+foldedTitle.Text;
 }
}
}

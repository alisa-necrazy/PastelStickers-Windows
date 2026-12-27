using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Web.Script.Serialization;

namespace Stickers {
public class Piece {
 public string Text="";
 public int Style;
 public string Marker;
 public Piece(){}
 public Piece(string text,int style=0){Text=text;Style=style;}
}
public class Revision {
 public long Time;
 public string Title;
 public List<List<Piece>> Lines;
 public string Image;
}
public class Card {
 public List<Revision> History=new List<Revision>();
 public bool Favorite;
 public string Space="Личное";
 public bool Locked,NoTitle,ManualHeight;
 public long Created,Modified;
 public string Image;
 public string Id=Guid.NewGuid().ToString("N"), Title="";
 public int Color;
 public double X,Y,W=300,H=192;
 public bool Pinned,Hidden,Landscape,Code,Example;
 public long Due,LastUsed,RepeatAnchor;
 public int Repeat,Transparency;
 public string Category="";
 public bool Folded,Draft;
 public List<List<Piece>> Lines=new List<List<Piece>>();
 public Card Line(string s,string marker=null){
  var line=new List<Piece>();
  if(marker!=null)line.Add(new Piece{Marker=marker});
  line.Add(new Piece(s));Lines.Add(line);return this;
 }
}
public class Board {
 public bool StartupHandled;
 public string ActiveSpace="";
 public List<string> FavoriteColors=new List<string>();
 public bool PrivateMode,NoHints,NoSmartDates,NoSound=true;
 public int HintsSeen,DefaultDelay=60,DefaultRepeat;
 public bool LightPracticeSeen,FollowSystem,AutoHide,DisableSnap,DisableGrow;
 public int Sort;
 public double LibraryWidth=402,LibraryHeight=520;
 public bool DesktopPracticeSeen, PracticeSeen, TutorialSeen, UpdatesOff;
 public int Version=1, Selected;
 public ColorChoice Palette=new ColorChoice();
 public int DockStyle, Typeface, TextSize=16;
 public bool HasTearOff, PaperSound=true, RailTopmost, ComfortUpdate;
 public int Edge;
 public double EdgeOffset=.5,ScreenX,ScreenY;
 public bool CompactLayout,GridView;
 public double DockX,DockY;
 public bool DockHidden,Dark,ReduceMotion,HotkeyOff,HideTips,OpenOnReminder;
 public List<Card> Trash=new List<Card>();
 public List<Card> Notes=new List<Card>();
}
public class Store {
 public readonly string FileName;
 public string Backup=>FileName+".bak";
 static JavaScriptSerializer Json()=>new JavaScriptSerializer{MaxJsonLength=int.MaxValue,RecursionLimit=100};
 public Store(string dir){Directory.CreateDirectory(dir);FileName=Path.Combine(dir,"notes.json");}
 internal static Board Read(string file){
  var b=Json().Deserialize<Board>(File.ReadAllText(file,Encoding.UTF8));
  if(b==null || b.Version!=1 || b.Notes==null || b.Selected<0 || b.Selected>=5 || b.Trash==null || b.Notes.Concat(b.Trash).Any(n=>n==null || n.Title==null || n.Color<0 || n.Color>4 || n.Lines==null || n.Lines.Any(l=>l==null || l.Any(p=>p==null || p.Text==null)) || n.Due<0 || n.Due>DateTime.MaxValue.Ticks || !(n.W>=200&&n.W<50000&&n.H>=100&&n.H<50000)))throw new InvalidDataException("Неверный формат заметок.");
  foreach(var n in b.Notes.Concat(b.Trash)){
   n.Space=string.IsNullOrWhiteSpace(n.Space)?"Личное":n.Space.Trim();
   n.Category=n.Category??"";
   if(n.Id==null||!Guid.TryParse(n.Id,out _))n.Id=Guid.NewGuid().ToString("N");
   if(n.History==null)n.History=new List<Revision>();
   n.History=n.History.Where(r=>r!=null&&r.Time>0&&r.Time<DateTime.MaxValue.Ticks&&r.Title!=null&&r.Lines!=null&&r.Lines.All(l=>l!=null&&l.All(p=>p!=null&&p.Text!=null))).Take(12).ToList();
   if(n.Created<=0)n.Created=n.LastUsed;
   if(n.Modified<=0)n.Modified=n.LastUsed;
   if(n.Repeat<0||n.Repeat>3)n.Repeat=0;
   if(n.RepeatAnchor<0||n.RepeatAnchor>DateTime.MaxValue.Ticks)n.RepeatAnchor=0;
   if(n.Transparency<0||n.Transparency>40)n.Transparency=0;
  }
  b.ActiveSpace=b.ActiveSpace??"";
  b.FavoriteColors=(b.FavoriteColors??new List<string>()).Where(PaletteBook.Valid).Distinct().Take(8).ToList();
  if(!new[]{15,30,60,120}.Contains(b.DefaultDelay))b.DefaultDelay=60;
  if(b.DefaultRepeat<0||b.DefaultRepeat>3)b.DefaultRepeat=0;
  if(b.Sort<0||b.Sort>3)b.Sort=0;
  b.Palette=ColorChoice.Normalize(b.Palette);
  if(b.Typeface<0||b.Typeface>=Host.Families.Length)b.Typeface=0;
  if(b.TextSize<13||b.TextSize>18)b.TextSize=15;
  if(b.DockStyle<0||b.DockStyle>=Host.Styles.Length)b.DockStyle=0;
  if(b.Edge<0||b.Edge>3)b.Edge=0;
  if(!(b.EdgeOffset>=0&&b.EdgeOffset<=1))b.EdgeOffset=.5;
  return b;
 }
 public Board Load(out bool recovered){
  recovered=false;
  if(!File.Exists(FileName)&&!File.Exists(Backup))return null;
  try{return Read(FileName);}
  catch{
   if(!File.Exists(Backup))throw;
   var b=Read(Backup);
   if(File.Exists(FileName))File.Move(FileName,FileName+"."+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".bad");
   File.Copy(Backup,FileName);recovered=true;return b;
  }
 }
 public void Save(Board b){
  string tmp=FileName+".tmp";
  byte[] bytes=Encoding.UTF8.GetBytes(Json().Serialize(b));
  using(var f=new FileStream(tmp,FileMode.Create,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}
  if(File.Exists(FileName))File.Replace(tmp,FileName,Backup,true);
  else {File.Move(tmp,FileName);if(!File.Exists(Backup))File.Copy(FileName,Backup);}
 }
}
}

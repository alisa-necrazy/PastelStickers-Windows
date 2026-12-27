using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal static bool Here(Card c)=>Board.ActiveSpace==""||Board.ActiveSpace==c.Space;
 static readonly HashSet<string> privateDue=new HashSet<string>();
 internal static void HintOnce(int id,string title,string text){
  if(Board.PrivateMode||Tour!=null||Board.NoHints||(Board.HintsSeen&id)!=0||!Board.LightPracticeSeen)return;
  Board.HintsSeen|=id;Changed();
  Toast(title,text,"Понятно",null,"Без подсказок",()=>{Board.NoHints=true;Changed();},6);
 }
 internal static void HiddenNotice(NoteWindow w){
  if(Board.PrivateMode||Quitting)return;
  Toast("Заметка скрыта","Вернуть её можно в разделе «Скрытые».","Вернуть",()=>{
   if(Cards.Contains(w)&&!Board.PrivateMode){w.Reveal();Flush();}
  },null,null,5);
 }
 internal static void ChangeSpace(string name){
  EndFocus();Board.ActiveSpace=name;
  foreach(var w in Cards){
   if(Board.PrivateMode||!Here(w.Model)||w.Model.Hidden){if(w.IsVisible)w.Hide();continue;}
   if(w.IsVisible)continue;
   w.Build();w.ShowActivated=false;w.Show();if(!w.Model.Pinned)SendBehindWindows(w);w.ShowActivated=true;
  }
  Changed();Flush();
 }
 internal static void Private(bool enabled){
  if(enabled==Board.PrivateMode)return;
  if(enabled&&Tour!=null){Tour.SaveOnExit();Tour.End(false);}
  CancelPull();CurrentMenu?.Dismiss();EndFocus();
  Board.PrivateMode=enabled;
  if(enabled){
   Dock.Hide();
   foreach(var key in reminders.Keys)privateDue.Add(key);
   foreach(var msg in notices.ToArray())msg.Close();
  }else if(!Board.DockHidden){
   Dock.ShowActivated=false;Dock.Show();LowerRail();
  }
  ChangeSpace(Board.ActiveSpace);
  if(Hub!=null){Hub.ClearFilters();Hub.Library();}
  if(enabled)Toast("Режим приватности","Для возврата откройте «Стикеры» через Alt + Tab.","Вернуть",()=>Private(false),null,null,5);
  else{
   foreach(var w in Cards.Where(n=>privateDue.Contains(n.Model.Id)).ToList())NotifyDue(w);
   privateDue.Clear();Tick();RestoreHub();HandleStartup(false);ShowUpdateNotice();
  }
 }
 internal static void FromTemplate(int index){
  string[] names={"Покупки","План дня","Встреча","Идея"};
  string[][] lines={new[]{"Хлеб","Молоко","Фрукты"},new[]{"Главное дело","Написать","Проверить"},new[]{"Участники","Обсудить","Следующие шаги"},new[]{"Что хочу сделать","С чего начну"}};
  var r=Work(Dock.Left,Dock.Top,Dock.Width,Dock.Height);
  var c=new Card{Title=names[index],Color=new[]{1,0,2,3}[index],H=214,X=r.Left+(r.Width-300)/2,Y=r.Top+(r.Height-214)/2};
  foreach(string line in lines[index])c.Line(line,index<2?"box":"dot");
  CreateNote(c,false);c.Draft=false;var editor=Cards.Last().Body;
  var para=editor.Document.Blocks.FirstBlock as System.Windows.Documents.Paragraph;
  if(para?.Inlines.LastInline is System.Windows.Documents.Run run)editor.Selection.Select(run.ContentStart,run.ContentEnd);Changed();Flush();
 }
 internal sealed partial class NoteMenu {
  internal void ClearFilters(){query="";category=null;filter=0;color=-1;expanded=false;}
  void PrivacyScreen(){
   var p=Screen(40,"Режим приватности",230);
   p.Children.Add(Place(Wrapped("Стикеры и тексты уведомлений скрыты. После демонстрации верните рабочий стол."),20,4,20,12));
   p.Children.Add(ActionRow("Вернуть заметки",()=>Leave(()=>Private(false)),"Eye",null,-1,true));
   p.Children.Add(ActionRow("Выйти из приложения",()=>Leave(Quit),"Exit"));
  }
  void Spaces(bool move,bool settings=false){
   var groups=new[]{"Личное","Работа","Учёба",Board.ActiveSpace}.Concat(Board.Notes.Select(c=>c.Space)).Where(v=>v!="").Distinct().ToList();
   var p=Screen(move?42:settings?43:41,move?"Переместить в…":"Рабочие пространства",Math.Min(490,200+groups.Count*39));
   Action<string> select=val=>{
    if(move){note.Model.Space=val;note.Model.Draft=false;Changed();Dismiss();ChangeSpace(Board.ActiveSpace);}
    else{ChangeSpace(val);ClearFilters();Library();FocusSearch();}
   };
   var field=new TextBox{Width=200,Height=32,MaxLength=26,FontSize=14,Padding=new Thickness(7,4,0,0),Foreground=Ink,CaretBrush=Ink,Background=B("#EEF2F8"),BorderThickness=new Thickness(0)};
   System.Windows.Automation.AutomationProperties.SetName(field,"Новое пространство");
   var r=Row();r.Children.Add(field);
   var add=ButtonFor(Line(move?"Перенести":"Открыть",14,true,Blue),"Новое пространство",()=>{if(field.Text.Trim()!="")select(field.Text.Trim());},100,32);
   add.Background=Pale;add.IsDefault=true;r.Children.Add(Place(add,6));
   p.Children.Add(Place(Wrapped("Название нового пространства"),20,0,0,6));p.Children.Add(Place(r,20,0,0,7));
   if(!move)groups.Insert(0,"");
   foreach(var name in groups){
    string label=name==""?"Все пространства":name;bool active=(move?note.Model.Space:Board.ActiveSpace)==name;
    var b=ActionRow(label,()=>select(name),"Folder",active?Icon("Check",16):Line(Board.Notes.Count(c=>name==""||c.Space==name).ToString(),13,false,Muted));
    if(active)b.Background=Pale;p.Children.Add(b);
   }
  }
  void Templates(){
   var p=Screen(41,"Шаблоны",276);
   p.Children.Add(Place(Wrapped("Выберите заготовку и замените текст своим."),20,0,18,8));
   int i=0;
   foreach(string s in new[]{"Покупки","План дня","Встреча","Идея"}){
    int k=i++;p.Children.Add(ActionRow(s,()=>Leave(()=>FromTemplate(k)),k<2?"SquareCheckBig":"List",Arrow()));
   }
  }
  void Bulk(bool show){
   Leave(()=>{
    EndFocus();
    var batch=Cards.Where(n=>Here(n.Model)&&n.Model.Hidden==show&&(!show||!Empty(n.Model))).ToArray();
    foreach(var n in batch)if(show)n.Reveal();else{n.Model.Hidden=true;n.Hide();}
    Changed();Flush();
    if(batch.Length>0)Toast(show?"Заметки показаны":"Заметки скрыты","Изменено записей — "+batch.Length,"Отменить",()=>{
     foreach(var n in batch.Where(Cards.Contains))n.Model.Hidden=show;
     ChangeSpace(Board.ActiveSpace);
    },null,null,6);
   });
  }
 }
}
}

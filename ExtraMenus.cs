using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal sealed partial class NoteMenu {
  void ToggleTheme(){
   Board.Dark=!Board.Dark;PaletteBook.RefreshAccents();Changed();Flush();
   Foreground=Ink;Resources["Ink"]=Ink;Sheet.Background=B("#FCFDFF");Sheet.BorderBrush=B("#68FFFFFF");
   Dock.Resources["Ink"]=Ink;Dock.Foreground=Ink;DrawDock();
   foreach(var w in Cards){
    w.Foreground=Ink;w.Sheet.BorderBrush=B("#68FFFFFF");
    w.Paint();w.Body.Repaint();w.RefreshAlarm();w.Refresh();
   }
   Settings();
  }
  void Design(){
   var p=Screen(7,"Оформление всех заметок",194);
   p.Children.Add(PaletteEntry());
   p.Children.Add(ActionRow("Шрифт",()=>Choices(0,true),null,Line(FontLabels[Board.Typeface],13,false,Muted)));
   p.Children.Add(ActionRow("Размер текста",()=>Choices(1,true),null,Line(Board.TextSize.ToString(),13,false,Muted)));
  }
  void Categories(bool assigning){
   var groups=Cards.Select(n=>n.Model.Category).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x).ToList();
   var p=Screen(assigning?10:9,assigning?"Категория заметки":"Категории",Math.Min(450,154+39*groups.Count));
   Action<string> choose=s=>{
    if(assigning){
     note.Model.Category=s;note.Model.Example=false;note.Model.Draft=false;note.RefreshAlarm();note.Refresh();
     Touch(note);Flush();NoteOptions();
    }else{category=s;Library();}
   };
   if(assigning){
    var line=Row();
    var field=new TextBox{Width=212,Height=32,MaxLength=32,FontSize=14,Padding=new Thickness(6,4,0,0),Text=note.Model.Category,Background=B("#EEF2F8"),Foreground=Ink,CaretBrush=Ink,BorderThickness=new Thickness(0)};
    AutomationProperties.SetName(field,"Название категории");field.ToolTip="Введите название категории";
    var add=ButtonFor(Line("Сохранить",14,true,Blue),"Сохранить",()=>choose(field.Text.Trim()),91,32);
    add.IsDefault=true;add.Background=Pale;
    line.Children.Add(field);line.Children.Add(Place(add,6));p.Children.Add(Place(line,17,0,0,7));field.Focus();field.SelectAll();
   }else p.Children.Add(ActionRow("Все категории",()=>choose(null)));
   foreach(var g in new[]{""}.Concat(groups)){
    var check=string.Equals(assigning?note.Model.Category:category,g,StringComparison.OrdinalIgnoreCase);
    p.Children.Add(ActionRow(g==""?"Без категории":g,()=>choose(g),"Folder",check?Icon("Check",16):null));
   }
  }
  internal void TrashPage(){
   var p=Screen(8,"Корзина",Math.Min(490,122+Board.Trash.Count*44));
   p.Children.Add(Place(Line(Board.Trash.Count==0?"Корзина пуста":"Стрелка возвращает заметку на стол",14,false,Muted),19,0,0,9));
   foreach(var card in Board.Trash){
    var row=Row();var label=Label(card);
    var title=Line(label,14,true);title.Width=206;
    var restore=ButtonFor(title,"Восстановить "+label,()=>Leave(()=>Restore(card)),225,38);
    restore.ToolTip=label;
    row.Children.Add(restore);
    row.Children.Add(Symbol("Back","Восстановить",()=>Leave(()=>Restore(card))));
    var del=Symbol("Trash","Удалить навсегда",()=>{confirming=true;try{Purge(card,this);}finally{confirming=false;}if(IsVisible)TrashPage();});
    del.Foreground=B("#A73440");row.Children.Add(Place(del,8));
    p.Children.Add(Place(row,14,0,0,5));
   }
  }
 }
}
}

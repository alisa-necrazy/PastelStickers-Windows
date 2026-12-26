using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 static void RepaintPalette(ColorChoice choice){
  CancelPull();
  PaletteBook.Load(choice);
  if(Board.DockStyle==0)Dock.Width=PanelWidth(0)+2*Surface.Pad;
  DrawDock();
  foreach(var w in Cards)w.Paint();
 }
 internal sealed partial class NoteMenu {
  const int PalettePage=12,PaletteGrid=13;
  ColorChoice draft;
  int colorOrigin,section;
  internal TextBox Hex;
  Button applyColors;
  static Border Dot(string hex,int size)=>new Border{
   Background=PaletteBook.Paint(hex),CornerRadius=new CornerRadius(size/2d),Width=size,Height=size,
   BorderBrush=B(Dark?"#50FFFFFF":"#23000000"),BorderThickness=new Thickness(1)
  };
  static StackPanel Samples(string[] values,int size=17){
   var p=Row();
   foreach(var hex in values)p.Children.Add(Place(Dot(hex,size),4));
   return p;
  }
  Button PaletteEntry(){
   var tail=Samples(Board.Palette.Resolve().Take(PaletteBook.Count).ToArray(),15);
   if(PaletteBook.Single)tail.Children.Add(Place(Line("Один цвет",13,false,Muted),6));
   tail.Children.Add(Place(Arrow(),7));
   var b=ActionRow("Цвет стикеров",OpenColors,null,tail);b.ToolTip=Board.Palette.Label();return b;
  }
  Button SingleEntry(double w=226){
   var r=Row();r.Children.Add(Dot(Ui.Colors[0],19));r.Children.Add(Place(Line("Один цвет",14,true,Blue),8));r.Children.Add(Place(Arrow(),6));
   var b=ButtonFor(r,"Один цвет",OpenColors,w,32);b.ToolTip="Изменить цвет всех стикеров";return b;
  }
  void OpenColors(){
   colorOrigin=page;
   draft=Board.Palette.Copy();
   section=Array.FindIndex(PaletteBook.Groups,g=>g.Contains(draft.Set));
   PalettePanel();
  }
  void EndPreview(){
   if(draft==null)return;
   draft=null;Hex=null;
   if(!Quitting)RepaintPalette(Board.Palette);
  }
  void ExitPalette(){
   EndPreview();
   switch(colorOrigin){
    case NotePage:NoteOptions();break;
    case 7:Design();break;
    case 1:Library();break;
    default:Settings();break;
   }
  }
  void CommitPalette(){
   if(draft==null||!applyColors.IsEnabled)return;
   Board.Palette=draft;draft=null;Hex=null;
   if(PaletteBook.Single)color=-1;
   Changed();Flush();ExitPalette();
  }
  void Preview(){
   RepaintPalette(draft);
   PalettePanel();
  }
  Button PickTab(string label,int length,bool active,Action handler){
   var b=ButtonFor(Line(label,14,active,active?Blue:Muted),label,handler,length,31);
   if(active)b.Background=Pale;
   AutomationProperties.SetItemStatus(b,active?"Выбрано":"");
   return b;
  }
  static StackPanel CenterRow(){var r=Row();r.HorizontalAlignment=HorizontalAlignment.Center;return r;}
  Border PreviewSheet(int f,int size,string hex=null,int opacity=0){
   var color=hex??Ui.Colors[Board.Selected];var p=new StackPanel();
   p.Children.Add(new Border{Background=PaletteBook.Paint(color),Height=16,CornerRadius=new CornerRadius(10,10,0,0)});
   var h=Line("Планы на день",Math.Round(size*1.25),true);h.FontFamily=new FontFamily(Families[f]);
   var text=Line("Зайти за кофе по пути домой",size);text.FontFamily=new FontFamily(Families[f==4?0:f]);
   p.Children.Add(Place(h,13,5,8));p.Children.Add(Place(text,13,1,8,7));
   var tint=PaletteBook.Paint(color).Color;
   var paper=Dark?B("#212936"):new SolidColorBrush(Color.FromRgb((byte)(255-(255-tint.R)*.14),(byte)(255-(255-tint.G)*.14),(byte)(255-(255-tint.B)*.14)));
   return new Border{Child=p,Width=width-40,CornerRadius=new CornerRadius(11),BorderBrush=B("#E1E7EF"),BorderThickness=new Thickness(1),Background=SystemParameters.HighContrast?SystemColors.WindowBrush:paper,Opacity=1-opacity/100d,Margin=new Thickness(0,5,0,8)};
  }
  Border colorPreview;
  void PalettePanel(){
   Hex=null;
   var p=Screen(PalettePage,"Цвет стикеров",draft.Mode==0?576:draft.Mode==1?598:550);
   var head=(StackPanel)p.Children[0];
   head.Children.Add(Place(ButtonFor(Line("Все 24",14,true,Blue),"Все 24",Gallery,65,31),63));
   var modes=CenterRow();
   string[] labels={"Палитры","Один цвет","Свои пять"};
   for(int j=0;j<3;j++){
    int k=j;
    modes.Children.Add(PickTab(labels[k],105,k==draft.Mode,()=>{
     draft.Mode=k;section=Array.FindIndex(PaletteBook.Groups,g=>g.Contains(draft.Set));Preview();
    }));
   }
   p.Children.Add(modes);p.Children.Add(colorPreview=PreviewSheet(Board.Typeface,Board.TextSize));
   if(draft.Mode==0)Presets(p);
   else if(draft.Mode==1)OneColor(p);
   else Custom(p);
   p.Children.Add(Divider());
   var foot=CenterRow();
   var reset=ButtonFor(Line("Сбросить",14,false,Muted),"Сбросить",()=>{
    if(draft.Mode==0){draft.Set=0;section=0;}
    else if(draft.Mode==1)draft.Single="#222222";
    else draft.Custom=(string[])PaletteBook.All[0].Values.Clone();
    Preview();
   },94,34);
   reset.ToolTip="Вернуть исходные цвета этого режима";foot.Children.Add(reset);
   foot.Children.Add(ButtonFor(Line("Отмена",14,false,Blue),"Отмена",ExitPalette,94,34));
   applyColors=ButtonFor(Line("Применить",14,true,Brushes.White),"Применить",CommitPalette,122,34);
   applyColors.Background=PaletteBook.Paint("#1768AB");applyColors.IsDefault=true;
   foot.Children.Add(Place(applyColors,6));p.Children.Add(foot);
  }
  void SelectPalette(int id){
   draft.Mode=0;draft.Set=id;section=Array.FindIndex(PaletteBook.Groups,g=>g.Contains(id));Preview();
  }
  void Presets(StackPanel p){
   var tabs=CenterRow();
   for(int i=0;i<4;i++){
    int k=i;
    tabs.Children.Add(PickTab(PaletteBook.Sections[k],new[]{94,53,85,83}[k],k==section,()=>{section=k;PalettePanel();}));
   }
   p.Children.Add(Place(tabs,0,8,0,5));
   foreach(int id in PaletteBook.Groups[section]){
    var set=PaletteBook.All[id];bool on=draft.Set==id;
    var row=LineBox(300);
    Side(row,new Border{Width=22,Child=on?Icon("Check",16):null});
    Side(row,Samples(set.Values,20),System.Windows.Controls.Dock.Right);
    row.Children.Add(Line(set.Title,15,on,on?Blue:Ink));
    var b=ButtonFor(row,set.Title,()=>SelectPalette(id),322,42);
    if(on){b.Background=Pale;b.Foreground=Blue;}
    b.ToolTip=string.Join("  ",set.Values);
    AutomationProperties.SetItemStatus(b,on?"Выбрано":"");p.Children.Add(b);
   }
   p.Children.Add(Place(Line("Выбрано • "+draft.Label(),13,false,Muted),19,7,0,3));
  }
  void Gallery(){
   int columns=area.Width>=825?4:area.Width>=445?2:1;
   Layout(PaletteGrid,columns*196+24,columns==4?470:900);
   var p=new StackPanel{Margin=new Thickness(0,9,0,9)};
   var head=Row();head.Children.Add(Symbol("Back","Назад",Back));head.Children.Add(Place(Line("Все палитры",19,true),5));
   p.Children.Add(Place(head,10,0,0,8));
   for(int n=0;n<4;n+=columns){
    var line=CenterRow();
    for(int col=n;col<n+columns;col++){
     var column=new StackPanel{Width=196};
     column.Children.Add(Place(Line(PaletteBook.Sections[col],14,true,Muted),12,2,0,5));
     foreach(int id in PaletteBook.Groups[col]){
      var set=PaletteBook.All[id];var item=new StackPanel();
      bool on=draft.Set==id&&draft.Mode==0;
      item.Children.Add(Line((on?"✓  ":"")+set.Title,14,on,on?Blue:Ink));
      var strip=Row();
      for(int k=0;k<5;k++)strip.Children.Add(new Border{Width=34,Height=23,Background=PaletteBook.Paint(set.Values[k]),
       BorderThickness=new Thickness(.5),BorderBrush=B("#28888888"),CornerRadius=new CornerRadius(k==0?5:0,k==4?5:0,k==4?5:0,k==0?5:0)});
      item.Children.Add(Place(strip,0,4));
      var button=ButtonFor(item,set.Title,()=>SelectPalette(id),190,63);
      if(on)button.Background=Pale;button.ToolTip=string.Join("  ",set.Values);column.Children.Add(button);
     }
     line.Children.Add(column);
    }
    p.Children.Add(line);
   }
   Root.Children.Add(Scroll(p));
  }
  sealed class DialogOwner:Forms.IWin32Window {
   public IntPtr Handle{get;}
   internal DialogOwner(Window w){Handle=new WindowInteropHelper(w).Handle;}
  }
  void SelectColor(string start,Action<string> set){
   confirming=true;
   try{
    using(var dialog=new Forms.ColorDialog{FullOpen=true,AnyColor=true,Color=System.Drawing.ColorTranslator.FromHtml(start)}){
     if(dialog.ShowDialog(new DialogOwner(this))==Forms.DialogResult.OK){
      set("#"+(dialog.Color.ToArgb()&0xffffff).ToString("X6"));Preview();
     }
    }
   }finally{confirming=false;if(!closing)Activate();}
  }
  void OneColor(StackPanel p){
   var face=LineBox(276);
   var title=Line("Все заметки",17,true);var edit=Line("Изменить",14);
   Side(face,edit,System.Windows.Controls.Dock.Right);face.Children.Add(title);
   var box=new Border{Child=face,Width=310,Height=59,CornerRadius=new CornerRadius(10),BorderBrush=B("#40888888"),BorderThickness=new Thickness(1)};
   var selector=ButtonFor(box,"Выбрать цвет",()=>SelectColor(draft.Single,s=>draft.Single=s),312,61);
   p.Children.Add(Place(selector,0,13,0,10));
   var r=CenterRow();
   var caption=Line("Код цвета HEX",14);caption.Width=192;r.Children.Add(caption);
   var field=Hex=new TextBox{Text=draft.Single,FontFamily=new FontFamily("Consolas"),FontSize=16,Foreground=Ink,
    Background=B("#EEF2F8"),BorderThickness=new Thickness(0),CaretBrush=Ink,Width=118,Height=32,MaxLength=7,
    VerticalContentAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,CharacterCasing=CharacterCasing.Upper};
   AutomationProperties.SetName(field,"Код цвета HEX");field.ToolTip="Например, #A4C7DD";
   field.GotKeyboardFocus+=(s,e)=>field.SelectAll();r.Children.Add(field);p.Children.Add(r);
   var chips=new Button[PaletteBook.Chips.Length];
   for(int i=0;i<chips.Length;i+=8){
    var line=CenterRow();
    for(int j=i;j<i+8;j++){
     string hex=PaletteBook.Chips[j];
     var chip=chips[j]=ButtonFor(Dot(hex,29),hex,()=>{field.Text=hex;field.CaretIndex=hex.Length;},39,37);
     chip.ToolTip=hex;chip.Foreground=PaletteBook.Paint(PaletteBook.InkFor(hex));line.Children.Add(chip);
    }
    p.Children.Add(Place(line,0,i==0?10:1));
   }
   var favorites=CenterRow();
   var star=ButtonFor(null,"Избранный цвет",()=>{
    if(!Board.FavoriteColors.Remove(draft.Single)){
     Board.FavoriteColors.Insert(0,draft.Single);
     if(Board.FavoriteColors.Count>8)Board.FavoriteColors.RemoveAt(8);
    }
    Changed();Flush();PalettePanel();
   },33,32);
   favorites.Children.Add(star);
   if(Board.FavoriteColors.Count==0)favorites.Children.Add(Line("Сохранить оттенок в избранное",13,false,Muted));
   foreach(var saved in Board.FavoriteColors){
    var btn=ButtonFor(Dot(saved,23),"Избранный "+saved,()=>field.Text=saved,33,32);btn.ToolTip=saved;favorites.Children.Add(btn);
   }
   p.Children.Add(Place(favorites,0,6));
   const string info="Один язычок для всех заметок. Прежние цвета вернутся при выборе палитры.";
   var hint=Line(info,13,false,Muted);hint.Width=308;hint.Height=41;hint.TextWrapping=TextWrapping.Wrap;
   p.Children.Add(Place(hint,0,8,0,3));
   Action update=()=>{
    bool saved=Board.FavoriteColors.Contains(draft.Single);
    star.Content=Icon("Star",18,saved);star.ToolTip=saved?"Убрать из избранного":"Сохранить оттенок";star.Foreground=Blue;
    var hex=draft.Single;box.Background=PaletteBook.Paint(hex);
    title.Foreground=edit.Foreground=PaletteBook.Paint(PaletteBook.InkFor(hex));
    for(int k=0;k<chips.Length;k++)((Border)chips[k].Content).Child=PaletteBook.Chips[k]==hex?Icon("Check",16):null;
   };
   update();
   field.TextChanged+=(s,e)=>{
    var hex=PaletteBook.Parse(field.Text);bool ok=hex!=null;
    applyColors.IsEnabled=ok;applyColors.Opacity=ok?1:.45;
    hint.Text=ok?info:"Введите шесть знаков от 0 до 9 и от A до F. Например, #A4C7DD.";
    hint.Foreground=ok?Muted:B("#A73440");
    star.IsEnabled=ok;
    if(ok){draft.Single=hex;update();RepaintPalette(draft);
     int idx=p.Children.IndexOf(colorPreview);
     if(idx>=0){p.Children.RemoveAt(idx);p.Children.Insert(idx,colorPreview=PreviewSheet(Board.Typeface,Board.TextSize));}
    }
   };
  }
  void Custom(StackPanel p){
   p.Children.Add(Place(Line("Нажмите на оттенок, чтобы изменить его.",14,false,Muted),20,15,0,8));
   for(int i=0;i<5;i++){
    int k=i;string hex=draft.Custom[i];var r=CenterRow();
    r.Children.Add(new Border{Width=112,Height=28,Background=PaletteBook.Paint(hex),CornerRadius=new CornerRadius(6),
     BorderThickness=new Thickness(1),BorderBrush=B("#40888888")});
    var code=Line(hex,15);code.FontFamily=new FontFamily("Consolas");code.Width=91;
    r.Children.Add(Place(code,15));r.Children.Add(Line("Изменить",14,false,Blue));
    p.Children.Add(ButtonFor(r,"Цвет "+(k+1),()=>SelectColor(hex,value=>draft.Custom[k]=value),316,42));
   }
   var label="Взять цвета • "+PaletteBook.All[draft.Set].Title;
   p.Children.Add(Place(ButtonFor(Line(label,14,true,Blue),"Взять цвета палитры",()=>{
    draft.Custom=(string[])PaletteBook.All[draft.Set].Values.Clone();Preview();
   },316,34),0,5,0,4));
  }
 }
}
}

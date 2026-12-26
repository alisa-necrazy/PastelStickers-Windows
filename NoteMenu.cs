using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static Stickers.Ui;

namespace Stickers {
public static partial class Host {
 internal static NoteMenu CurrentMenu;
 public static void Touch(NoteWindow n){
  if(loading||Quitting||!Cards.Contains(n))return;
  n.Model.LastUsed=DateTime.UtcNow.Ticks;Changed();
 }
 public static void List()=>OpenPanel(false);
 internal static void OpenPanel(bool quick,NoteWindow note=null){
  if(Quitting)return;
  if(Board.PrivateMode){RestoreHub();return;}
  CurrentMenu?.Dismiss();
  var m=CurrentMenu=new NoteMenu(quick,note);
  if(note?.Training==true)Tour?.PauseFor(m);
  m.Show();m.Activate();
  if(!quick&&note==null)m.FocusSearch();
 }
 internal sealed partial class NoteMenu:Surface {
  readonly bool fromQuick;
  readonly NoteWindow note;
  const int NotePage=5,NoteChoices=6;
  Rect area;
  readonly Point origin;
  bool closing,confirming;
  int page,previous,filter;
  int color=-1;
  string category=null;
  double width;
  string query="";
  bool expanded,compactExtra;
  int limit=24;
  Button reset;
  TextBlock countLabel;

  static string Progress(Card c){
   int all=c.Lines.Count(l=>l.Any(i=>i.Marker=="box"||i.Marker=="checked"));
   return all==0?"":c.Lines.Count(l=>l.Any(i=>i.Marker=="checked"))+" из "+all;
  }
  bool Filtered=>filter!=0||category!=null||color>=0||query.Length>0;
  void ResizeList(){
   Board.LibraryWidth=Clamp(Width-46,392,Math.Max(392,area.Width-16));
   Board.LibraryHeight=Clamp(Height-46,395,Math.Max(395,area.Height-18));Changed();
  }
  internal TextBox Search;
  internal Panel Results;
  internal ScrollViewer Scroller;
  Brush MenuPaper(){
   bool translucent=!shell&&!SystemParameters.HighContrast&&SystemParameters.ClientAreaAnimation&&
    Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","EnableTransparency",0))=="1";
   return translucent?PaletteBook.Paint(Dark?"#F7212936":"#F7FCFDFF"):B("#FCFDFF");
  }
  static Brush Ink=>B("#222C39");
  static Brush Muted=>B("#606D80");
  static Brush Blue=>B("#185D9D");
  static Brush Pale=>SystemParameters.HighContrast?SystemColors.WindowBrush:Dark?NightPale:DayPale;
  static readonly Brush NightPale=B("#29476A"),DayPale=BrushesFromDay();
  static Brush BrushesFromDay()=>new SolidColorBrush(Color.FromRgb(230,240,255));
  internal NoteMenu(bool quick,NoteWindow source,bool isHub=false){
   shell=isHub;
   note=source;
   fromQuick=quick;Title="Меню стикеров";Topmost=true;Resources["Ink"]=Ink;
   Sheet.Background=MenuPaper();Sheet.CornerRadius=new CornerRadius(16);
   var p=System.Windows.Forms.Cursor.Position;
   using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero))origin=new Point(p.X*96d/g.DpiX,p.Y*96d/g.DpiY);
   if(note!=null){
    Owner=note;
    origin=new Point(note.Left+note.Width-Pad-51,note.Top+Pad+18);
   }
   area=Work(origin.X,origin.Y,0,0);
   if(shell)ConfigureHub();
   Closed+=(s,e)=>{EndPreview();closing=true;if(CurrentMenu==this)CurrentMenu=null;};
   Deactivated+=(s,e)=>{if(!closing&&!confirming)Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{if(!IsActive&&!confirming)Dismiss();}));};
   PreviewKeyDown+=(s,e)=>{
    if(Board.PrivateMode){if(e.Key==Key.Escape)Dismiss();e.Handled=true;return;}
    if(e.Key==Key.Escape){e.Handled=true;if(page==1&&Search.Text.Length>0)Search.Clear();else Back();}
    if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;if(page!=1)Library();FocusSearch();}
    if(e.Key==Key.Enter&&page==1&&Search.IsKeyboardFocused&&Results.Children.Count>0&&Results.Children[0] is Button item){
     e.Handled=true;item.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
   };
   if(note!=null)NoteOptions();else if(quick)Quick();else Library();
  }
  internal void Dismiss(){if(shell){MinimizeHub();return;}if(!closing&&!Quitting){closing=true;Close();}}
  void Leave(Action next){Dismiss();next();}
  void Back(){
   if(page==40){Dismiss();return;}
   if(page==41){Library();return;}
   if(page==45){NoteOptions();return;}
   if(page==42){NoteOptions();return;}
   if(page==43){Settings();return;}
   if(page==HistoryPage||page==MorePage){NoteOptions();return;}
   if(page==2&&sectionId!=0){sectionId=0;Settings();return;}
   if(page==PalettePage){ExitPalette();return;}
   if(page==PaletteGrid){PalettePanel();return;}
   if(page==7||page==10){NoteOptions();return;}
   if(page==8||page==9){Library();return;}
   if(page==NoteChoices){Design();return;}
   if(page==1&&note!=null){NoteOptions();return;}
   if(page==4||page==19){Settings();return;}
   if(page==11){Choices(2);return;}
   if(page==2||page==3){if(previous==1)Library();else Quick();return;}
   if(page==1&&fromQuick){Quick();return;}
   Dismiss();
  }
  void Layout(int id,double w,double h){
   if(id!=PalettePage&&id!=PaletteGrid)EndPreview();
   page=id;width=w;
   Sheet.CornerRadius=new CornerRadius(w<=272?12:16);
   Root.Children.Clear();Root.RowDefinitions.Clear();
   var height=Math.Min(h,Math.Max(160,area.Height-18));
   double x=origin.X+8,y=origin.Y+6;
   if(x+392>area.Right-5)x=origin.X-w-8;
   if(origin.Y>area.Bottom-155)y=origin.Y-height-5;
   if(note!=null){
    double right=note.Left+note.Width-Pad+6,left=note.Left+Pad-w-6;
    x=right+w<=area.Right-5?right:left>=area.Left+5?left:origin.X-w+16;
    y=x==right||x==left?origin.Y-18:origin.Y+19;
   }
   if(shell){x=area.Left+(area.Width-w)/2;y=area.Top+(area.Height-height)/2;}
   Put(Clamp(x,area.Left+5,area.Right-w-5),Clamp(y,area.Top+5,area.Bottom-height-5),w,height);
  }
  static Border Divider()=>new Border{Height=1,Background=B("#E1E7EF"),Margin=new Thickness(5,6,5,6)};
  static TextBlock Line(string s,double size=15,bool bold=false,Brush ink=null){
   var t=Text(s,size,bold);t.TextTrimming=TextTrimming.CharacterEllipsis;t.Foreground=ink??Ink;return t;
  }
  static T Place<T>(T el,double left,double top=0,double right=0,double bottom=0) where T:FrameworkElement{
   el.Margin=new Thickness(left,top,right,bottom);return el;
  }
  static Button ButtonFor(object content,string hint,Action run,double w,double h){
   var b=Btn(content,hint,run,w,h);b.Focusable=true;b.ToolTip=null;
   b.MouseEnter+=(s,e)=>{if(b.Background==Pale)b.Background=B("#D6E8FF");};
   b.MouseLeave+=(s,e)=>{if(b.Background is SolidColorBrush fill&&fill.Color==B("#D6E8FF").Color)b.Background=Pale;};
   return b;
  }
  static Button Symbol(string icon,string label,Action next){
   var b=ButtonFor(Icon(icon,18),label,next,33,33);b.ToolTip=label;return b;
  }
  static Button Primary(string label,Action next,double w=100){
   var r=Row();r.Children.Add(Icon("Plus",17));r.Children.Add(Place(Line(label,14,true,Blue),6));
   var b=ButtonFor(r,label,next,w,33);b.Background=Pale;b.Foreground=Blue;return b;
  }
  static void Side(DockPanel p,FrameworkElement child,Dock side=System.Windows.Controls.Dock.Left){
   DockPanel.SetDock(child,side);p.Children.Add(child);
  }
  static DockPanel LineBox(double w)=>new DockPanel{Width=w,VerticalAlignment=VerticalAlignment.Center,LastChildFill=true};
  Button ActionRow(string text,Action action,string icon=null,FrameworkElement tail=null,int dot=-1,bool primary=false,FontFamily sample=null){
   bool small=width<=272;
   double w=width-(small?16:22);var r=LineBox(w-(small?16:22));
   if(icon!=null)Side(r,Place(Icon(icon,small?16:18),0,0,small?9:12));
   if(dot>=0)Side(r,Place(Dot(Dots[dot],9),3,0,13));
   if(tail!=null)Side(r,Place(tail,6),System.Windows.Controls.Dock.Right);
   var label=Line(text,small?14:15,primary,primary?Blue:null);
   if(sample!=null)label.FontFamily=sample;
   r.Children.Add(label);
   var b=ButtonFor(r,text,action,w,small?32:39);
   if(dot>=0)b.ToolTip=text;
   if(icon=="Trash")b.Foreground=label.Foreground=B("#A73440");
   if(primary){b.Background=Pale;b.Foreground=Blue;}return b;
  }
  static FrameworkElement Arrow()=>Icon("Chevron",15);
  static ScrollViewer Scroll(FrameworkElement content){
   var viewer=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
   Action styleBar=()=>{
    viewer.ApplyTemplate();
    var bar=viewer.Template.FindName("PART_VerticalScrollBar",viewer) as ScrollBar;
    if(bar!=null){bar.MinWidth=0;bar.Width=10;bar.Template=Editor.Slim;}
   };
   viewer.Loaded+=(s,e)=>styleBar();
   styleBar();
   return viewer;
  }
  StackPanel Screen(int id,string title,double h){
   Layout(id,350,h);
   var stack=new StackPanel{Margin=new Thickness(0,9,0,9)};
   var head=Row();head.Children.Add(Symbol("Back","Назад",Back));head.Children.Add(Place(Line(title,20,true),6));
   stack.Children.Add(Place(head,10,0,0,7));Root.Children.Add(Scroll(stack));return stack;
  }
  internal static IEnumerable<NoteWindow> Ordered()=>Cards.AsEnumerable().Reverse().OrderByDescending(w=>w.Model.LastUsed);
  static string BodyText(Card c)=>string.Join("\n",c.Lines.Select(l=>string.Concat(l.Select(i=>i.Style==-1?" ":i.Text)).Trim()).Where(x=>x.Length>0));
  static string NameOf(Card c,string body){
   if(!string.IsNullOrWhiteSpace(c.Title))return c.Title.Trim();
   if(body.Length>0)return body.Split('\n')[0];
   return "Пустая заметка № "+(Board.Notes.IndexOf(c)+1);
  }
  void Go(NoteWindow n){
   if(n.Training){Leave(()=>Tour?.ReturnSample());return;}
   if(!Cards.Contains(n)){Library();return;}
   Leave(()=>{n.Reveal();if(n.Model.Folded)n.Fold();Touch(n);Flush();});
  }
  void NewNote()=>Leave(()=>New(Board.Selected));
  static Border ThinLine()=>new Border{Height=1,Background=B("#E1E7EF"),Margin=new Thickness(14,4,14,4)};
  void NoteOptions(){
   Layout(NotePage,268,note.Training?64:420);
   var p=new StackPanel{Margin=new Thickness(0,7,0,7)};
   var palette=Row();palette.HorizontalAlignment=HorizontalAlignment.Center;
   if(PaletteBook.Single&&!note.Training)palette.Children.Add(SingleEntry());
   else for(int i=0;i<5;i++){
    int c=i;
    var swatch=Dot(Dots[c],23);
    if(note.Model.Color==c)swatch.Child=Icon("Check",16);
    var button=ButtonFor(swatch,Names[c],()=>Leave(()=>note.Recolor(c)),44,36);
    button.Foreground=PaletteBook.Paint(Inks[c]);button.ToolTip=Names[c];palette.Children.Add(button);
   }
   p.Children.Add(palette);
   if(note.Training){Root.Children.Add(p);return;}
   p.Children.Add(ThinLine());
   p.Children.Add(ActionRow("Оформление всех заметок",Design,"Type",Arrow()));
   p.Children.Add(ActionRow(note.Model.Folded?"Развернуть":"Свернуть",()=>Leave(note.Fold),"PanelsTopLeft"));
   p.Children.Add(ActionRow(note.Model.Favorite?"Убрать из избранного":"В избранное",()=>{note.Model.Favorite=!note.Model.Favorite;Changed();Flush();NoteOptions();},"Star"));
   p.Children.Add(ActionRow("Пространство",()=>Spaces(true),"Folder",Line(note.Model.Space.Length>8?note.Model.Space.Substring(0,7)+"…":note.Model.Space,12,false,Muted)));
   p.Children.Add(ActionRow("Категория",()=>Categories(true),"Folder",Arrow()));
   p.Children.Add(ActionRow("Прозрачность",()=>{
    var v=Screen(45,"Прозрачность",248);
    var preview=new ContentControl{Content=PreviewSheet(Board.Typeface,Board.TextSize,Ui.Colors[note.Model.Color],note.Model.Transparency)};
    v.Children.Add(preview);var opts=CenterRow();v.Children.Add(opts);
    for(int t=0;t<=40;t+=10){
     int val=t;
     var choice=PickTab(val+"%",61,val==note.Model.Transparency,()=>{note.Model.Transparency=val;note.Model.Draft=false;note.Paint();Changed();Flush();NoteOptions();});
     choice.MouseEnter+=(s,e)=>preview.Content=PreviewSheet(Board.Typeface,Board.TextSize,Ui.Colors[note.Model.Color],val);opts.Children.Add(choice);
    }
    v.Children.Add(Place(Wrapped("При вводе текста листок всегда непрозрачный."),20,12,16));
   },"Eye",Line(note.Model.Transparency+"%",13,false,Muted)));
   p.Children.Add(ActionRow("Напоминание",()=>Leave(note.Alarm),"Bell"));
   p.Children.Add(ActionRow("Ещё",MorePageMenu,"Ellipsis",Arrow()));
   p.Children.Add(ActionRow("Все заметки",()=>{Library();FocusSearch();},"PanelsTopLeft",Arrow()));
    p.Children.Add(ActionRow("Скрыть заметку",()=>Leave(note.Conceal),"Hidden"));
   p.Children.Add(ActionRow("В корзину",()=>Leave(()=>Delete(note)),"Trash"));
   Root.Children.Add(Scroll(p));
  }
  internal void Quick(){
   var recent=Ordered().Where(n=>Here(n.Model)&&!Empty(n.Model)).Take(3).ToArray();
   Layout(0,272,152+32*recent.Length-(recent.Length==0?27:0));
   var content=new StackPanel{Margin=new Thickness(0,7,0,7)};
   var addRow=Row();var create=Primary("Создать заметку",NewNote,208);
   addRow.Children.Add(create);addRow.Children.Add(Place(Symbol("Copy","Из буфера обмена",()=>Leave(FromClipboard)),7));
   content.Children.Add(Place(addRow,10));
   if(recent.Length>0)content.Children.Add(Place(Line("Недавние",12,true,Muted),16,7,8,3));
   foreach(var n in recent){
    var c=n.Model;var label=NameOf(c,BodyText(c));
    content.Children.Add(ActionRow(label,()=>Go(n),null,c.Hidden?Icon("Hidden",15):null,c.Color));
   }
   var end=Row();end.Children.Add(Place(Line(Cards.Count.ToString(),13,false,Muted),0,0,7));end.Children.Add(Arrow());
   content.Children.Add(ActionRow("Все заметки",()=>{Library();FocusSearch();},"PanelsTopLeft",end));
   content.Children.Add(ThinLine());
   var footer=LineBox(width-16);
   Side(footer,Symbol("Exit","Выйти",()=>Leave(Quit)),System.Windows.Controls.Dock.Right);
   Side(footer,Place(Symbol("Settings","Настройки",Settings),0,0,5),System.Windows.Controls.Dock.Right);
   var vis=Row();vis.Children.Add(Icon("Layers",16));vis.Children.Add(Place(Line("На столе",14),9));
   Side(footer,ButtonFor(vis,"На столе",VisibilityPage,114,33));footer.Children.Add(new Border());
   content.Children.Add(footer);
   Root.Children.Add(Scroll(content));
  }
  internal void FocusSearch(){if(page!=1)return;Search?.Focus();Search?.SelectAll();}
  internal void Library(){
   if(Board.PrivateMode){PrivacyScreen();return;}
   bool summary=!expanded&&compactExtra&&(color>=0||category!=null||filter==3||filter==4||filter==6);
   Layout(1,shell?Clamp(Board.LibraryWidth,392,Math.Max(392,area.Width-16)):392,shell?Clamp(Board.LibraryHeight,395,Math.Max(395,area.Height-18)):515);
   Root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(expanded?204:summary?174:140)});
   Root.RowDefinitions.Add(new RowDefinition());
   Root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(49)});
   var top=new StackPanel();At(Root,top,0);
   var head=LineBox(width-32);head.Height=38;
   if(fromQuick||note!=null)Side(head,Place(Symbol("Back","Назад",Back),0,0,2));
   if(shell)head.MouseLeftButtonDown+=MoveByMouse;
   if(shell)Side(head,Place(Symbol("X","Свернуть коллекцию",Dismiss),4),System.Windows.Controls.Dock.Right);
   Side(head,Place(Symbol("SquareCheckBig","Шаблоны",Templates),3),System.Windows.Controls.Dock.Right);
   Side(head,Primary("Создать",NewNote,91),System.Windows.Controls.Dock.Right);
   Side(head,Place(Symbol("Settings","Настройки",Settings),0,0,6),System.Windows.Controls.Dock.Right);
   var heading=Row();heading.Children.Add(Line(shell?"Все заметки":"Заметки",17,true));
   countLabel=Line("",13,false,Muted);heading.Children.Add(Place(countLabel,6));
   head.Children.Add(heading);top.Children.Add(Place(head,0,10,0,7));
   var box=LineBox(width-112);Side(box,Place(Icon("Search",17),0,0,8));
   var clear=Symbol("X","Очистить поиск",()=>{Search.Clear();Search.Focus();});Side(box,clear,System.Windows.Controls.Dock.Right);
   var field=new Grid();
   var ph=Line("Поиск по тексту",14,false,Muted);ph.IsHitTestVisible=false;ph.Margin=new Thickness(2,0,0,0);
   Search=new TextBox{Foreground=Ink,CaretBrush=Ink,Text=query,BorderThickness=new Thickness(0),Padding=new Thickness(0),Background=Brushes.Transparent,VerticalContentAlignment=VerticalAlignment.Center,FontSize=14};
   AutomationProperties.SetName(Search,"Поиск по тексту");
   field.Children.Add(ph);field.Children.Add(Search);box.Children.Add(field);
   var searchBox=new Border{Child=box,CornerRadius=new CornerRadius(8),Background=B("#EEF2F8"),Height=35,Margin=new Thickness(15,0,15,7)};
   var searchRow=new DockPanel();
   var filters=Symbol("Filter","Фильтры",()=>{
    if(expanded&&(color>=0||category!=null||filter==3||filter==4||filter==6)){compactExtra=true;}else compactExtra=false;
    expanded=!expanded;Library();
   });
   filters.ToolTip=expanded?"Свернуть фильтры":"Цвет, категория, напоминания";
   filters.Background=expanded||filter!=0||category!=null||color>=0?Pale:B("#EEF2F8");
   filters.Foreground=Blue;
   Side(searchRow,Place(filters,0,0,15,7),System.Windows.Controls.Dock.Right);
   searchBox.Margin=new Thickness(15,0,8,7);searchRow.Children.Add(searchBox);top.Children.Add(searchRow);
   Action update=()=>{query=Search.Text;ph.Visibility=query.Length==0?Visibility.Visible:Visibility.Collapsed;clear.Visibility=query.Length>0?Visibility.Visible:Visibility.Collapsed;limit=24;if(reset!=null)reset.Visibility=Filtered?Visibility.Visible:Visibility.Hidden;Populate();};
   Search.TextChanged+=(s,e)=>update();
   var tabs=Row();var extra=Row();
   var labels=new[]{"Все","Закреплённые","Скрытые","Пустые","Сегодня","Избранные","С напоминанием"};var sizes=new[]{42,109,76,80,88,96,145};
   for(int j=0;j<labels.Length;j++){
    int k=j;
    var b=ButtonFor(Line((SystemParameters.HighContrast&&k==filter?"✓ ":"")+labels[k],13,true,k==filter?Blue:Muted),labels[k],()=>{if(k==0){color=-1;category=null;}filter=k;Library();},sizes[k],28);
    b.Margin=new Thickness(0,0,4,0);if(filter==k)b.Background=Pale;
    AutomationProperties.SetItemStatus(b,k==filter?"Выбрано":"");
    (k==3||k==4||k==6?extra:tabs).Children.Add(b);
   }
   top.Children.Add(Place(tabs,15));
   if(expanded)top.Children.Add(Place(extra,15,3));
   if(summary){
    var s=Row();
    var names=new List<string>();
    if(filter==3||filter==4||filter==6)names.Add(labels[filter]);
    if(color>=0)names.Add(Names[color]);
    if(category!=null)names.Add(category==""?"Без категории":category);
    var label=Line(string.Join(" · ",names),13,true,Blue);label.Width=244;s.Children.Add(label);
    s.Children.Add(ButtonFor(Line("Сбросить ×",13,true,Blue),"Сбросить фильтры",()=>{ClearFilters();Library();},98,30));
    top.Children.Add(Place(s,20,2));
   }
   var colors=Row();
   if(PaletteBook.Single){color=-1;colors.Children.Add(SingleEntry(145));}
   else for(int j=0;j<5;j++){
    int c=j;
    var dot=Dot(Dots[c],20);
    if(color==c)dot.Child=Icon("Check",16);
    var swatch=ButtonFor(dot,Names[c],()=>{color=color==c?-1:c;Library();},29,30);
    swatch.Foreground=PaletteBook.Paint(Inks[c]);swatch.ToolTip=Names[c];colors.Children.Add(swatch);
   }
   var cat=Line(category==null?"Категории":category==""?"Без категории":category,13,true,category==null?Muted:Blue);
   cat.MaxWidth=124;var categoryBtn=ButtonFor(cat,"Категории",()=>Categories(false),132,30);
   categoryBtn.Background=category==null?B("#EEF2F8"):Pale;colors.Children.Add(Place(categoryBtn,8));
   reset=ButtonFor(Line("Сбросить",13,false,Blue),"Сбросить",()=>{query="";category=null;filter=0;color=-1;Library();},75,30);
   colors.Children.Add(reset);if(expanded)top.Children.Add(Place(colors,13,3));
   var listBox=new Border{BorderThickness=new Thickness(0,1,0,1),BorderBrush=B("#E1E6ED")};At(Root,listBox,1);
   Results=Board.GridView?(Panel)new WrapPanel{ItemWidth=181,ItemHeight=117,Margin=new Thickness(9,5,0,5)}:new StackPanel{Margin=new Thickness(8,5,0,5)};
   Scroller=Scroll(Results);listBox.Child=Scroller;
   var bar=LineBox(width-32);
   var sort=Symbol("Sort","Сортировка",SortOptions);
   sort.ToolTip="Сортировка · "+new[]{"Недавние","Изменены","Созданы","Напоминания"}[Board.Sort];
   Side(bar,sort,System.Windows.Controls.Dock.Right);
   Side(bar,Place(Symbol(Board.GridView?"List":"Grid",Board.GridView?"Список":"Миниатюры",Swap),0,0,4),System.Windows.Controls.Dock.Right);
   bool any=Cards.Any(w=>Here(w.Model)&&!w.Model.Hidden);
   var vis=Row();vis.Children.Add(Icon(any?"Hidden":"Eye",16));string action=any?"Скрыть все":"Показать все";
   vis.Children.Add(Place(Line(action,13),6));
   Side(bar,ButtonFor(vis,action,()=>Bulk(!any),117,33));
   Side(bar,Symbol("Ellipsis","Действия на столе",VisibilityPage));
   Side(bar,Symbol("Trash","Корзина",TrashPage),System.Windows.Controls.Dock.Right);
   var folder=Row();folder.Children.Add(Icon("Folder",16));var space=Line(Board.ActiveSpace==""?"Все":Board.ActiveSpace,13);space.MaxWidth=65;folder.Children.Add(Place(space,5));
   var switcher=ButtonFor(folder,"Рабочие пространства",()=>Spaces(false),96,33);switcher.ToolTip="Рабочие пространства · "+(Board.ActiveSpace==""?"Все":Board.ActiveSpace);
   Side(bar,switcher);
   bar.Children.Add(new Border());
   At(Root,new Border{Background=B("#F3F6FA"),CornerRadius=new CornerRadius(0,0,15,15),Child=bar},2);
   if(shell){
    var grip=new Thumb{Width=17,Height=17,Cursor=Cursors.SizeNWSE,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Opacity=.01};
    var icon=Icon("Resize",15);icon.HorizontalAlignment=HorizontalAlignment.Right;icon.VerticalAlignment=VerticalAlignment.Bottom;icon.Margin=new Thickness(3);icon.Opacity=.45;
    At(Root,icon,2);At(Root,grip,2);
    grip.DragDelta+=(s,e)=>{Width=Clamp(Width+e.HorizontalChange,438,area.Right-Left+23);Height=Clamp(Height+e.VerticalChange,441,area.Bottom-Top+23);};
    grip.DragCompleted+=(s,e)=>{ResizeList();Library();};
   }
   update();
  }
  void SortOptions(){
   var p=Screen(9,"Сортировка",235);int i=0;
   foreach(string s in new[]{"Недавние","По дате изменения","По дате создания","Сначала с напоминанием"}){
    int k=i++;p.Children.Add(ActionRow(s,()=>{Board.Sort=k;Changed();Library();},null,k==Board.Sort?Icon("Check",16):null));
   }
  }
  internal void Swap(){Board.GridView=!Board.GridView;Changed();Library();}
  static string Normalize(string s)=>s.ToLowerInvariant().Replace('ё','е');
  internal void Populate(){
   Results.Children.Clear();
   var words=Normalize(query).Split(new[]{' ','\r','\n','\t'},StringSplitOptions.RemoveEmptyEntries);
   var ordered=Ordered().Where(n=>Here(n.Model));int total=0;
   if(Board.Sort==1)ordered=ordered.OrderByDescending(n=>n.Model.Modified);
   if(Board.Sort==2)ordered=ordered.OrderByDescending(n=>n.Model.Created);
   if(Board.Sort==3)ordered=ordered.OrderBy(n=>n.Model.Due==0?long.MaxValue:n.Model.Due);
   if(Tour!=null&&Tour.WaitingForReturn)ordered=new[]{Tour.Sample}.Concat(ordered);
   foreach(var n in ordered){
    var c=n.Model;
    if((filter==5&&!c.Favorite)||(filter==6&&c.Due==0))continue;
    if((filter==3&&!Empty(c))||(filter==4&&(c.Due==0||new DateTime(c.Due,DateTimeKind.Utc).ToLocalTime().Date!=DateTime.Today))||(category!=null&&!string.Equals(c.Category,category,StringComparison.OrdinalIgnoreCase)))continue;
    if((filter==1&&!c.Pinned)||(filter==2&&!c.Hidden)||(color>=0&&color!=c.Color))continue;
    var body=BodyText(c);var title=NameOf(c,body);
    string text=Normalize(title+" "+body+" "+c.Category);
    if(!words.All(t=>text.Contains(t)))continue;
    total++;if(total>limit+1)continue;
    if(Results.Children.Count>=limit){
     Results.Children.Add(ButtonFor(Line("Показать ещё",14,true,Blue),"Показать ещё",()=>{double y=Scroller.VerticalOffset;limit+=24;Populate();Scroller.ScrollToVerticalOffset(y);},166,48));continue;
    }
    var preview=body;
    if(string.IsNullOrWhiteSpace(c.Title)&&body.Length>0)preview=body.Length>title.Length?body.Substring(title.Length+1):"Без заголовка";
    preview=preview.Length==0?"Без текста":preview.Replace("\n"," · ");
    if(c.Category.Length>0)preview=c.Category+"  ·  "+preview;
    if(c.Due>0)preview=new DateTime(c.Due,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM HH:mm")+"  ·  "+preview;
    if(c.Image!=null)preview="Фото · "+preview;
    double lineWidth=Board.GridView?144:width-72;
    var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left,Width=lineWidth};
    var heading=LineBox(lineWidth);
    var done=Progress(c);
    if(done.Length>0)Side(heading,Place(Line(done,12,true,Muted),4),System.Windows.Controls.Dock.Right);
    if(c.Favorite)Side(heading,Place(Icon("Star",14,true),4),System.Windows.Controls.Dock.Right);
    if(c.Locked)Side(heading,Place(Icon("Lock",14),4),System.Windows.Controls.Dock.Right);
    if(c.Hidden)Side(heading,Place(Icon("Hidden",15),5),System.Windows.Controls.Dock.Right);
    if(c.Pinned)Side(heading,Place(Icon("Pin",15,true),5),System.Windows.Controls.Dock.Right);
    heading.Children.Add(Line(title,Board.GridView?14:15,true));stack.Children.Add(heading);
    var snippet=Place(Line(preview,13,false,Muted),0,4);
    stack.Children.Add(snippet);
    Button entry;
    if(Board.GridView){
     snippet.TextWrapping=TextWrapping.Wrap;snippet.Height=36;snippet.LineHeight=18;
     var tile=new Border{Width=168,Height=105,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),BorderBrush=B("#16000000"),Background=new LinearGradientBrush(B("#FCFDFF").Color,PaletteBook.Paint(Ui.Colors[c.Color]).Color,90){Opacity=Dark?.12:.32}};
     var top=new DockPanel();
     Side(top,new Border{Height=13,Background=PaletteBook.Paint(Ui.Colors[c.Color]),CornerRadius=new CornerRadius(9,9,0,0)},System.Windows.Controls.Dock.Top);
     top.Children.Add(Place(stack,11,0,11));tile.Child=top;
     entry=ButtonFor(tile,title,()=>Go(n),172,110);
    }else{
     var r=LineBox(width-52);
     Side(r,Place(new Border{Width=5,Height=35,CornerRadius=new CornerRadius(3),Background=PaletteBook.Paint(Dots[c.Color]),VerticalAlignment=VerticalAlignment.Center},0,0,12));
     r.Children.Add(stack);entry=ButtonFor(r,title,()=>Go(n),width-36,59);
    }
    if(n.Training){entry.Background=Pale;entry.ToolTip="Нажмите, чтобы вернуть учебный листок";}
    else entry.ToolTip=title;entry.Tag=c.Id;entry.HorizontalAlignment=Board.GridView?HorizontalAlignment.Center:HorizontalAlignment.Left;
    Results.Children.Add(entry);
   }
   countLabel.Text=total.ToString();
   if(total==0){
    var empty=new StackPanel{Margin=new Thickness(6,15,0,0),HorizontalAlignment=HorizontalAlignment.Center};
    var message=Line(Filtered?"Ничего не найдено":"Здесь пока пусто",14,false,Muted);
    message.HorizontalAlignment=HorizontalAlignment.Center;
    empty.Children.Add(Place(message,0,0,0,6));
    empty.Children.Add(Filtered?ButtonFor(Line("Сбросить всё",14,true,Blue),"Сбросить всё",()=>{ClearFilters();Library();FocusSearch();},150,34):Primary("Создать",NewNote,133));
    Results.Children.Add(empty);
   }
   Scroller.ScrollToTop();
  }
  internal void VisibilityPage(){
   previous=page;
   var examples=Cards.Any(n=>n.Model.Example&&!n.Model.Hidden);var p=Screen(3,"Рабочий стол",examples?354:315);
   Action<int> choose=mode=>Leave(()=>{
    EndFocus();foreach(var n in Cards.Where(w=>Here(w.Model))){
     if(mode==0){if(!Empty(n.Model))n.Reveal();}
     else if(mode==1||mode==2&&n.Model.Example||mode==3&&Empty(n.Model)){n.Hide();n.Model.Hidden=true;}
    }
    Changed();Flush();
   });
   p.Children.Add(ActionRow("Показать все",()=>Bulk(true),"Eye"));
   p.Children.Add(ActionRow("Скрыть все",()=>Bulk(false),"Hidden"));
   p.Children.Add(ActionRow("Режим приватности",()=>Leave(()=>Private(true)),"Lock"));
   if(examples)p.Children.Add(ActionRow("Скрыть примеры",()=>choose(2),"Layers"));
   p.Children.Add(ActionRow("Скрыть пустые",()=>choose(3),"PanelsTopLeft"));
   p.Children.Add(ActionRow("Выровнять заметки",()=>Leave(()=>AlignNotes()),"Grid"));
   p.Children.Add(Divider());
   p.Children.Add(ActionRow(Board.DockHidden?"Показать панель":"Скрыть панель в трей",()=>Leave(Board.DockHidden?(Action)ShowDock:HideDock),"PanelsTopLeft"));
  }
  static Border Switch(bool enabled){
   return new Border{Width=34,Height=19,Background=enabled?B("#2073B8"):B("#B8C2CE"),CornerRadius=new CornerRadius(10),Padding=new Thickness(3),
    Child=new Border{Background=Brushes.White,Width=13,Height=13,CornerRadius=new CornerRadius(7),HorizontalAlignment=enabled?HorizontalAlignment.Right:HorizontalAlignment.Left}};
  }
  internal void Settings(){
   if(page==0||page==1){previous=page;sectionId=0;}
   bool rail=IsRail(Board.DockStyle);
   SettingsContent(rail);
  }
  internal void Choices(int k,bool local=false){
   if(k==2){
    var menu=Screen(4,"Панель создания",204);
    foreach(var idx in new[]{Rail,ClassicRail}){
     int id=idx;var btn=ActionRow(Styles[id],()=>{SwitchDock(id);Settings();},null,id==Board.DockStyle?Icon("Check",16):null);
     if(id==Board.DockStyle)btn.Background=Pale;menu.Children.Add(btn);
    }
    menu.Children.Add(ThinLine());
    menu.Children.Add(ActionRow("Другие варианты",()=>{
     var other=Screen(11,"Другие варианты",187);
     for(int j=0;j<3;j++){int id=j;other.Children.Add(ActionRow(Styles[id],()=>{SwitchDock(id);Settings();},null,id==Board.DockStyle?Icon("Check",16):null));}
    },"Layers",Arrow()));
    return;
   }
   var labels=new[]{"Шрифт","Размер текста","Панель создания","Край экрана"};
   var items=new[]{FontLabels,new[]{"13","14","15 — компактный","16","17","18 — крупный"},Styles,Edges}[k];
   int current=new[]{Board.Typeface,Board.TextSize-13,Board.DockStyle,Board.Edge}[k];
   StackPanel p;
   if(local){
    Layout(NoteChoices,270,400);
    p=new StackPanel{Margin=new Thickness(0,7,0,7)};
    var head=Row();head.Children.Add(Symbol("Back","Назад",Back));head.Children.Add(Place(Line(labels[k],16,true),4));
    p.Children.Add(Place(head,7));p.Children.Add(Place(Line("Для всех заметок",12,false,Muted),16,0,0,5));
    Root.Children.Add(Scroll(p));
   }else p=Screen(4,labels[k],items.Length*39+(k<2?180:68));
   var sampleBox=new ContentControl();
   if(k<2){sampleBox.Content=PreviewSheet(Board.Typeface,Board.TextSize);p.Children.Add(sampleBox);}
   for(int j=0;j<items.Length;j++){
    int c=j;
    var b=ActionRow(items[c],()=>{
     if(k==0)SetType(c,Board.TextSize);
     if(k==1)SetType(Board.Typeface,c+13);
     if(k==2)SwitchDock(c);
     if(k==3){Board.Edge=c;Board.EdgeOffset=.5;DrawDock();Changed();Flush();}
     if(local)Design();else Settings();
    },null,c==current?Icon("Check",17):null,sample:k==0?new FontFamily(Families[c]):null);
    if(k<2){
     Action preview=()=>sampleBox.Content=PreviewSheet(k==0?c:Board.Typeface,k==1?c+13:Board.TextSize);
     b.MouseEnter+=(s,e)=>preview();b.GotKeyboardFocus+=(s,e)=>preview();
     b.MouseLeave+=(s,e)=>sampleBox.Content=PreviewSheet(Board.Typeface,Board.TextSize);
    }
    if(c==current)b.Background=Pale;
    p.Children.Add(b);
   }
  }
 }
}
}



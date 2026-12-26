using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
using static Stickers.Ui;

namespace Stickers {
public partial class NoteWindow:Surface {
 public bool AllowClose; public Card Model;
 public TextBox Heading;
 public Editor Body;
 public Button Pin,More,CloseBtn,NewBtn,Alert;
 public Thumb Grip;
 public StackPanel FormatBar;
 internal FrameworkElement Dots;
 Grid top;
 TextBlock foldedTitle;
 FrameworkElement resizeMark;
 bool sizing;
 internal Button Bell;
 internal Border Band;
 TextBlock ph;
 Border foot;
 bool editing;
 internal readonly bool Training;
 internal Surface TrainingAlarm;
 public NoteWindow(Card card,bool training=false){
  Training=training;
  Model=card;Title=card.Title.Length==0?"Стикер":card.Title;
  if(card.Hidden&&!training)return;
  Build();
 }
 internal void Build(){
  if(Body!=null)return;
  var card=Model;
  MinWidth=238+Pad*2;MinHeight=144+Pad*2;
  Put(card.X,card.Y,card.W,card.H);
  Topmost=card.Pinned;
  for(int i=0;i<5;i++)Root.RowDefinitions.Add(new RowDefinition{Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto});
  Sheet.CornerRadius=new CornerRadius(12);
  top=new Grid{Height=36,Background=Brushes.Transparent,Cursor=Cursors.SizeAll};
  Band=new Border{CornerRadius=new CornerRadius(11,11,0,0),IsHitTestVisible=false,Opacity=1};
  top.Children.Add(Band);
  foldedTitle=Text("",14,true);foldedTitle.Margin=new Thickness(42,0,106,0);
  foldedTitle.TextTrimming=TextTrimming.CharacterEllipsis;foldedTitle.Visibility=Visibility.Collapsed;
  top.Children.Add(foldedTitle);
  top.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource is DependencyObject obj){
   for(var el=obj;el!=null&&el!=top;el=el is Visual?VisualTreeHelper.GetParent(el):null)if(el is ButtonBase)return;
  }if(e.ClickCount==2){e.Handled=true;Fold();}else {var prev=new Point(Left,Top);MoveByMouse(s,e);if(!Training&&(Left!=prev.X||Top!=prev.Y))Host.SnapNote(this);}};At(Root,top,0);
  NewBtn=Btn(Icon("Plus",19),"Создать заметку",()=>Host.New(Model.Color),32,32);
  NewBtn.HorizontalAlignment=HorizontalAlignment.Left;NewBtn.Margin=new Thickness(6,0,0,0);top.Children.Add(NewBtn);
  Dots=Icon("GripHorizontal",17);Dots.Opacity=.48;Dots.HorizontalAlignment=HorizontalAlignment.Center;top.Children.Add(Dots);
  var actions=Row();actions.HorizontalAlignment=HorizontalAlignment.Right;top.Children.Add(actions);
  actions.Margin=new Thickness(0,0,6,0);
  Pin=Btn(null,"Поверх всех окон",TogglePin,32,32);actions.Children.Add(Pin);
  More=Btn(Icon("Ellipsis",18),"Другие действия",Options,32,32);actions.Children.Add(More);
  CloseBtn=Btn(Icon("X",16),"Скрыть заметку · Ctrl + W",Conceal,32,32);actions.Children.Add(CloseBtn);
  ApplyToolbar();
  Heading=new TextBox{Text=card.Title,BorderThickness=new Thickness(0),Background=Brushes.Transparent,FontWeight=FontWeights.SemiBold,FontSize=18,Padding=new Thickness(0),Margin=new Thickness(14,0,13,4),MaxLength=500,
   VerticalAlignment=VerticalAlignment.Top,TextWrapping=TextWrapping.Wrap,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  Heading.SetResourceReference(ForegroundProperty,"Ink");
  var titleGrid=new Grid{Margin=new Thickness(0,8,0,0)};
  ph=Text("Заголовок",18,true);ph.Margin=new Thickness(16,0,15,4);ph.IsHitTestVisible=false;
  ph.TextWrapping=TextWrapping.Wrap;ph.TextTrimming=TextTrimming.CharacterEllipsis;
  ph.VerticalAlignment=VerticalAlignment.Top;
  ph.SetBinding(MaxHeightProperty,new System.Windows.Data.Binding("ActualHeight"){Source=Heading});
  titleGrid.Children.Add(ph);titleGrid.Children.Add(Heading);At(Root,titleGrid,1);
  Heading.TextChanged+=(s,e)=>{BeforeEdit();Model.Title=Heading.Text;Title=Heading.Text.Length==0?"Стикер":Heading.Text;ShowTitle();Edit();};
  Heading.LostKeyboardFocus+=(s,e)=>{Heading.ScrollToHome();ShowTitle();};
  Heading.ToolTipOpening+=(s,e)=>{if(Heading.ExtentHeight<=Heading.ViewportHeight+0.5)e.Handled=true;};
  Body=new Editor(card){Margin=new Thickness(13,0,12,5)};
  var center=new Grid();At(Root,center,2);center.Children.Add(Body);
  if(card.Code){
   var copy=Tool("Copy","Скопировать код",()=>{
    try{Clipboard.SetText(new System.Windows.Documents.TextRange(Body.Document.ContentStart,Body.Document.ContentEnd).Text.Trim());}
    catch(Exception ex){Host.Warn(ex.Message);}
   });
   copy.HorizontalAlignment=HorizontalAlignment.Right;copy.VerticalAlignment=VerticalAlignment.Top;copy.Margin=new Thickness(0,4,22,0);center.Children.Add(copy);
   Body.Margin=new Thickness(13,0,50,4);
  }
  Body.Changed=()=>{BeforeEdit();Model.Lines=Body.Snapshot();Edit();QueueGrow();};
  Heading.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Enter||(e.Key==Key.Down&&Keyboard.Modifiers==ModifierKeys.None&&Heading.LineCount>0&&Heading.GetLineIndexFromCharacterIndex(Heading.CaretIndex)==Heading.LineCount-1)){
    e.Handled=true;Body.Focus();Body.CaretPosition=Body.Document.ContentStart.GetInsertionPosition(System.Windows.Documents.LogicalDirection.Forward);
   }
  };
  Alert=Btn(null,"Изменить напоминание",Alarm,double.NaN,28);
  Alert.Margin=new Thickness(16,2,12,11);Alert.HorizontalAlignment=HorizontalAlignment.Left;Alert.Background=B("#160071A5");
  At(Root,Alert,3);
  FormatBar=Row();
  foreach(var pair in new[]{("Ж",1,"Полужирный"),("К",2,"Курсив"),("Ч",4,"Подчёркнутый"),("А",8,"Зачёркнутый")}){
   var t=Text(pair.Item1,15);
   if(pair.Item2==1)t.FontWeight=FontWeights.Bold;if(pair.Item2==2)t.FontStyle=FontStyles.Italic;
   if(pair.Item2==4)t.TextDecorations=TextDecorations.Underline;if(pair.Item2==8)t.TextDecorations=TextDecorations.Strikethrough;
   FormatBar.Children.Add(Btn(t,pair.Item3,()=>Body.Format(pair.Item2),24));
  }
  FormatBar.Children.Add(Sep());
  FormatBar.Children.Add(Tool("Highlighter","Выделить цветом",()=>Body.Format(16),18));
  FormatBar.Children.Add(Tool("List","Маркированный список",()=>Body.Toggle("dot"),19));
  FormatBar.Children.Add(Tool("SquareCheckBig","Список задач",()=>Body.Toggle("box"),18));
  foreach(FrameworkElement el in FormatBar.Children)if(el is Button)el.Width=24;var bottom=new Grid();FormatBar.HorizontalAlignment=HorizontalAlignment.Left;bottom.Children.Add(FormatBar);
  var bell=Bell=Tool("Bell","Напоминание",Alarm,19);bell.Width=26;bell.Margin=new Thickness(0,0,13,0);bell.HorizontalAlignment=HorizontalAlignment.Right;bottom.Children.Add(bell);
  foot=new Border{Child=bottom,Margin=new Thickness(8,0,8,0),Height=37,BorderBrush=B("#232F2600"),BorderThickness=new Thickness(0,1,0,0)};
  At(Root,foot,4);
  Grip=new Thumb{Cursor=Cursors.SizeNWSE,Width=18,Height=18,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,Opacity=0.01};
  var resize=resizeMark=Icon("Resize",16);resize.Opacity=.34;resize.IsHitTestVisible=false;resize.HorizontalAlignment=HorizontalAlignment.Right;resize.VerticalAlignment=VerticalAlignment.Bottom;resize.Margin=new Thickness(3);
  At(Root,resize,0);Grid.SetRowSpan(resize,5);
  At(Root,Grip,0);Grid.SetRowSpan(Grip,5);
  Grip.DragDelta+=(s,e)=>{Model.ManualHeight=true;var r=Work(Left+Pad,Top+Pad,Width-2*Pad,Height-2*Pad);Width=Clamp(Width+e.HorizontalChange,MinWidth,r.Right-Left+Pad);Height=Clamp(Height+e.VerticalChange,MinHeight,r.Bottom-Top+Pad);};
  Deactivated+=(s,e)=>lastRevision=0;
  Activated+=(s,e)=>{if(Sheet.Effect is System.Windows.Media.Effects.DropShadowEffect shadow)shadow.Opacity=.29;Opacity=1;Refresh();};Deactivated+=(s,e)=>{if(Sheet.Effect is System.Windows.Media.Effects.DropShadowEffect shadow)shadow.Opacity=.16;Opacity=SystemParameters.HighContrast?1:1-Model.Transparency/100d;editing=false;Refresh();Host.Flush();};
  PreviewMouseDown+=(s,e)=>Host.Touch(this);
  Body.PreviewMouseDown+=(s,e)=>{editing=true;Refresh();};Heading.PreviewMouseDown+=(s,e)=>{if(Heading.IsKeyboardFocused){editing=true;Refresh();}};
  Heading.GotKeyboardFocus+=(s,e)=>{editing=true;Refresh();};Body.GotKeyboardFocus+=(s,e)=>{editing=true;Refresh();};
  LocationChanged+=(s,e)=>Remember();SizeChanged+=(s,e)=>{Remember();Refresh();if(titleArea!=null)ShowTools();};
  PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Escape&&SelectionBar?.IsOpen==true){SelectionBar.IsOpen=false;e.Handled=true;return;}
   if(Training&&e.Key==Key.Escape){e.Handled=true;Host.Tour?.Conceal();return;}
   if(Training&&Host.Tour?.Step==7&&e.Key==Key.Return&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;Host.Tour.Keep();return;}
   if(Training&&Keyboard.Modifiers.HasFlag(ModifierKeys.Control)&&(e.Key==Key.N||e.Key==Key.M||e.Key==Key.T||e.Key==Key.F)){e.Handled=true;return;}
   if(e.Key==Key.Escape){Host.EndFocus();manualTools=false;Keyboard.ClearFocus();editing=false;Refresh();e.Handled=true;}
   if(e.Key==Key.Tab&&Body.IsKeyboardFocused&&Keyboard.Modifiers==ModifierKeys.None){
    var mark=Body.CaretPosition.Paragraph?.Inlines.FirstInline as System.Windows.Documents.InlineUIContainer;
    if(mark?.Child is Border task&&task.Focusable){e.Handled=true;task.Focus();return;}
   }
   if(e.Key==Key.F6){e.Handled=true;if(top.IsKeyboardFocusWithin&&!Model.Folded)Body.Focus();else NewBtn.Focus();return;}
   if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){
    if(e.Key==Key.F){e.Handled=true;Host.List();}
    if(e.Key==Key.T){e.Handled=true;Host.UndoDelete();}
   }
   if(Keyboard.Modifiers!=ModifierKeys.Control)return;
   if(e.Key==Key.M){e.Handled=true;Fold();}
   if(e.Key==Key.R){e.Handled=true;Alarm();}
   if(e.Key==Key.N){e.Handled=true;Host.New(Model.Color);}
   if(e.Key==Key.S){e.Handled=true;Host.Flush();}
   if(e.Key==Key.W){e.Handled=true;Conceal();}
  };
  Closing+=(s,e)=>{if(!Host.Quitting&&!AllowClose){e.Cancel=true;if(Training||Model.Draft&&Host.Empty(Model))Dispatcher.BeginInvoke(new Action(Conceal));else Conceal();}};
  System.Windows.Automation.AutomationProperties.SetName(Heading,"Заголовок");
  System.Windows.Automation.AutomationProperties.SetName(Body,"Текст заметки");
  Body.LostKeyboardFocus+=(s,e)=>Dispatcher.BeginInvoke(new Action(Refresh));
#if !TEST
  Loaded+=(s,e)=>{if(Host.Motion)FadeIn();};
#endif
  Paint();ApplyType();RefreshAlarm();Refresh();SetFolded();InstallTools(titleGrid);InstallContext();
 }
 void FadeIn(){
  Sheet.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.35,1,TimeSpan.FromMilliseconds(135)));
 }
 internal void Fold(){
  if(Training)return;
  Build();Host.OnLeaving(this);if(!Model.Folded){Remember();Keyboard.ClearFocus();}
  Model.Folded=!Model.Folded;Model.Draft=false;SetFolded();Host.Changed();Host.Flush();
 }
 void SetFolded(){
  sizing=true;
  try{
   bool f=Model.Folded;Band.CornerRadius=f?new CornerRadius(11):new CornerRadius(11,11,0,0);
   foldedTitle.Text=string.IsNullOrWhiteSpace(Model.Title)?string.Join(" ",Model.Lines.SelectMany(l=>l).Select(p=>p.Text)).Trim():Model.Title;
   if(foldedTitle.Text=="")foldedTitle.Text="Стикер";
   foldedTitle.Visibility=f?Visibility.Visible:Visibility.Collapsed;
   foreach(UIElement el in Root.Children)if(Grid.GetRow(el)==1||Grid.GetRow(el)==2||el==Grip||el==resizeMark)
    el.Visibility=f?Visibility.Collapsed:Visibility.Visible;
   Dots.Visibility=f?Visibility.Collapsed:Visibility.Visible;
   if(f){
    Alert.Visibility=foot.Visibility=Visibility.Collapsed;
    MinHeight=2*Pad+top.Height+2;Height=MinHeight;
   }else{
    Height=Model.H+2*Pad;RefreshAlarm();Refresh();
    Put(Model.X,Model.Y,Model.W,Math.Max(Model.H,MinHeight-46));
   }
   SyncFold();
  }finally{sizing=false;}
  Refresh();
 }
 internal void ApplyToolbar(){
  if(top==null)return;
  top.Height=34;
  Dots.Visibility=Visibility.Visible;
  NewBtn.Content=Icon("Plus",18);
  if(foldedTitle!=null&&Body!=null){if(Model.Folded)SetFolded();else Refresh();}
  NewBtn.Opacity=More.Opacity=CloseBtn.Opacity=.92;
 }
 void Edit(){Model.Modified=DateTime.UtcNow.Ticks;if(Training){Host.Tour?.Observe(this);return;}if(!Host.Empty(Model))Model.Draft=false;if(Model.Example){Model.Example=false;RefreshAlarm();}Host.Touch(this);Host.Changed();}
 public void Remember(){
  if(Training||sizing||!IsLoaded||WindowState!=WindowState.Normal||!IsVisible)return;
  Model.X=Left+Pad;Model.Y=Top+Pad;Model.W=Width-2*Pad;if(!Model.Folded)Model.H=Height-2*Pad;
  Host.Changed();
 }
 public void Paint(){
  if(Body==null)return;
  var bg=PaletteBook.Paint(Ui.Colors[Model.Color]).Color;
  var tint=Color.FromRgb((byte)(255-(255-bg.R)*.17),(byte)(255-(255-bg.G)*.17),(byte)(255-(255-bg.B)*.17));
  Opacity=IsActive||SystemParameters.HighContrast?1:1-Model.Transparency/100d;
  Sheet.Background=SystemParameters.HighContrast?SystemColors.WindowBrush:Host.Dark?(Brush)new LinearGradientBrush(B("#222A36").Color,B("#2A3340").Color,52):new LinearGradientBrush(System.Windows.Media.Colors.White,tint,52);Resources["Ink"]=B("#252A32");top.Resources["Ink"]=PaletteBook.Paint(Inks[Model.Color]);
  foldedTitle.Foreground=PaletteBook.Paint(Inks[Model.Color]);
  Band.Background=PaletteBook.Paint(Ui.Colors[Model.Color]);
  Band.BorderBrush=B(Host.Dark?"#33FFFFFF":"#19000000");Band.BorderThickness=new Thickness(0,0,0,1);
  Pin.Background=Model.Pinned?B(Inks[Model.Color]=="#FFFFFF"?"#38FFFFFF":"#27000000"):Brushes.Transparent;
  if(foot!=null)foot.BorderBrush=B("#232F2600");
  Topmost=Model.Pinned;System.Windows.Automation.AutomationProperties.SetName(Pin,Model.Pinned?"Открепить":"Поверх всех окон");Pin.Content=Icon("Pin",16,Model.Pinned);Pin.ToolTip=Model.Pinned?"Открепить":"Поверх всех окон";
 }
 public void ApplyType(){
  if(Body==null)return;
  int f=Host.Board.Typeface, size=Host.Board.TextSize;
  Heading.FontFamily=ph.FontFamily=new FontFamily(Host.Families[f]);
  Heading.FontSize=ph.FontSize=Model.Code?size+2:Math.Round(size*23.0/18);
  Heading.FontWeight=ph.FontWeight=f==0?FontWeights.SemiBold:FontWeights.Bold;
  Body.FontFamily=Body.Document.FontFamily=new FontFamily(Host.Families[f==4||Model.Code?0:f]);
  Body.FontSize=Body.Document.FontSize=Model.Code?Math.Round(size*30.0/18):size;
  Body.Document.LineHeight=Model.Code?Body.FontSize+8:Math.Ceiling(size*(f==5?1.7:1.45));
  Refresh();
 }
 void ShowTitle(){
  bool empty=Heading.Text.Length==0;
  bool typing=Heading.IsKeyboardFocused&&IsActive&&editing;
  ph.Text=empty?"Заголовок":Heading.Text;
  if(empty)ph.Foreground=B("#596778");else ph.SetResourceReference(ForegroundProperty,"Ink");
  ph.Visibility=empty||!typing?Visibility.Visible:Visibility.Collapsed;
  Heading.Opacity=typing||empty?1:0;
  Heading.ToolTip=!typing&&!empty?Heading.Text:null;
 }
 public void Refresh(){
  if(Model.Folded||Body==null)return;
  AdjustBell();
  bool edit=Training||editing&&IsActive&&(Body.IsKeyboardFocusWithin||foot.IsKeyboardFocusWithin);
  MinHeight=Training?Pad*2+188:Pad*2+(Alert.Visibility==Visibility.Visible?187:144)+(Model.Code?16:0)+(Host.Board.TextSize>16?14:0);
  if(Height<MinHeight)Put(Left+Pad,Top+Pad,Width-2*Pad,MinHeight-2*Pad);
  foot.Visibility=edit&&!Model.Locked?Visibility.Visible:Visibility.Collapsed;
  // Reserve space for the first body line, the reminder and the formatting controls.
  double available=Height-2*Pad-19-top.Height-(edit?foot.Height:0)-(Alert.Visibility==Visibility.Visible?41:0)-Body.Document.LineHeight;
  double line=Math.Ceiling(Heading.FontFamily.LineSpacing*Heading.FontSize);
  Heading.MaxLines=(int)Clamp(Math.Floor(available/line),1,3);
  ShowTitle();
 }
 public void TogglePin(){Model.Pinned=!Model.Pinned;Paint();Edit();}
 public void Options()=>Host.OpenPanel(false,this);
 internal void Recolor(int color){
  if(Model.Color==color)return;
  Model.Color=color;Paint();Edit();Refresh();Host.Flush();
 }
 public void Conceal()=>Conceal(true);
 internal void Conceal(bool undo){Host.OnLeaving(this);if(Training){if(Host.Tour?.Sample==this)Host.Tour.Conceal();return;}if(Model.Draft&&Host.Empty(Model)){Host.RemoveWindow(this);return;}Model.Hidden=true;Host.Changed();Hide();Host.Flush();if(undo)Host.HiddenNotice(this);}
 public void Reveal(){
  Host.OnLeaving(this);
  if(Host.Board.PrivateMode)return;
  if(!Training&&!Host.Here(Model))Host.ChangeSpace(Model.Space);
  Build();Model.Hidden=false;
  if(!IsVisible)Show();
  WindowState=WindowState.Normal;Host.RaiseExplicitly(this);Activate();Host.Changed();
 }
 public void RefreshAlarm(){
  if(Body==null)return;
  if(Model.Folded){Alert.Visibility=Visibility.Collapsed;return;}
  Alert.ToolTip="Изменить напоминание";
  System.Windows.Automation.AutomationProperties.SetName(Alert,"Изменить напоминание");
  Alert.Visibility=Model.Due==0?Visibility.Collapsed:Visibility.Visible;
  if(Model.Due==0){
   if(Suggested.HasValue){ShowSuggestion();return;}
   if(Model.Example&&Model.Color==2){Alert.Visibility=Visibility.Visible;var stub=Row();stub.Margin=new Thickness(10,0,10,0);stub.Children.Add(Icon("Bell",16));stub.Children.Add(Text("  Напомнить",13,true));Alert.Content=stub;}
   return;
  }
  var when=new DateTime(Model.Due,DateTimeKind.Utc).ToLocalTime();
  string label=WhenLabel(when);
  if(Model.Repeat>0)label+=" ↻";
  var panel=Row();panel.Margin=new Thickness(11,0,11,0);panel.Children.Add(Icon("Bell",16));panel.Children.Add(Text("  "+label,13,true));Alert.Content=panel;
 }
 public void Alarm(){
  if(TrainingAlarm!=null){TrainingAlarm.Activate();return;}
  var win=new Surface{Owner=this,Title="Напоминание",Topmost=true};
  win.Put(Left+Pad,Top+Pad,354,378);
  var p=new StackPanel{Margin=new Thickness(19,14,19,12)};
  win.Root.Children.Add(p);var title=Text("Напоминание",20,true);title.Cursor=Cursors.SizeAll;title.MouseLeftButtonDown+=win.MoveByMouse;p.Children.Add(title);
  if(Model.Due==0&&Suggested<DateTime.Now)Suggest();
  var dt=Model.Due>0?new DateTime(Model.Due,DateTimeKind.Utc).ToLocalTime():Suggested??DateTime.Now.AddMinutes(Host.Board.DefaultDelay);
  var row=Row();row.Margin=new Thickness(0,17,0,10);p.Children.Add(row);
  Func<string,string,double,TextBox> field=(value,name,width)=>{
   var t=new TextBox{Text=value,FontSize=16,Width=width,Padding=new Thickness(4),Foreground=B("#252A32"),CaretBrush=B("#252A32"),BorderThickness=new Thickness(0),Background=Brushes.Transparent};
   System.Windows.Automation.AutomationProperties.SetName(t,name);return t;
  };
  var date=field(dt.ToString("dd.MM.yyyy"),"Дата",117);
  var time=field(dt.ToString("HH:mm"),"Время",91);
  var calendar=new System.Windows.Controls.Calendar{SelectedDate=dt.Date,DisplayDate=dt.Date,Language=System.Windows.Markup.XmlLanguage.GetLanguage("ru-RU")};
  var pop=new Popup{PlacementTarget=date,Placement=PlacementMode.Bottom,StaysOpen=false,Child=calendar};
  calendar.SelectedDatesChanged+=(s,e)=>{if(calendar.SelectedDate.HasValue){date.Text=calendar.SelectedDate.Value.ToString("dd.MM.yyyy");pop.IsOpen=false;}};
  var dates=Row();dates.Children.Add(date);
  dates.Children.Add(Btn(Icon("Calendar",17),"Календарь",()=>{pop.IsOpen=true;calendar.Focus();},33,32));
  row.Children.Add(new Border{Background=B("#EEF2F8"),CornerRadius=new CornerRadius(7),Padding=new Thickness(5,2,5,2),Child=dates});
  row.Children.Add(new Border{Margin=new Thickness(10,0,0,0),Background=B("#EEF2F8"),CornerRadius=new CornerRadius(7),Padding=new Thickness(8,3,8,3),Child=time});
  var quick=new WrapPanel{Width=312,Margin=new Thickness(0,0,0,8)};
  foreach(var name in new[]{"+15 мин","+1 час","Вечером","Завтра"}){
   var label=name=="+15 мин"?"Через 15 минут":name=="+1 час"?"Через час":name=="Вечером"?"Сегодня в 19:00":"Завтра в 09:00";
   var b=Btn(Text(label,14,true),name,()=>{
    var now=DateTime.Now;
    var at=name=="+15 мин"?now.AddMinutes(15):name=="+1 час"?now.AddHours(1):name=="Вечером"?now.Date.AddHours(19):now.Date.AddDays(1).AddHours(9);
    date.Text=at.ToString("dd.MM.yyyy");time.Text=at.ToString("HH:mm");calendar.DisplayDate=at.Date;
   },151,32);
   b.Margin=new Thickness(0,0,5,5);b.Background=B("#E6F0FF");b.Foreground=B("#185D9D");
   if(name=="Вечером"){b.IsEnabled=DateTime.Now.Hour<19;b.ToolTip="Сегодня в 19:00";if(!b.IsEnabled)b.Opacity=.45;}
   if(name=="Завтра")b.ToolTip="Завтра в 09:00";
   quick.Children.Add(b);
  }
  p.Children.Add(quick);
  p.Children.Add(Text("Повтор",13,true));
  var repeat=Model.Due>0?Model.Repeat:Host.Board.DefaultRepeat;
  var info=Text("",14,true);info.TextWrapping=TextWrapping.Wrap;info.Height=39;
  var choices=Row();choices.Margin=new Thickness(0,5,0,10);p.Children.Add(choices);
  string[] periods={"Нет","День","Неделя","Месяц"};
  Action refresh=()=>{
   DateTime value;
   bool valid=DateTime.TryParseExact(date.Text.Trim()+" "+time.Text.Trim(),new[]{"dd.MM.yyyy H:mm","dd.MM.yyyy HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out value);
   string error=!valid?"Проверьте дату и время":TimeZoneInfo.Local.IsInvalidTime(value)?"Такого времени в этот день нет":value<=DateTime.Now?"Выберите время в будущем":null;
   info.Text=error??(WhenLabel(value)+" · "+new[]{"один раз","каждый день","каждую неделю","каждый месяц"}[repeat]);
   info.Foreground=B(error==null?"#185D9D":"#A73440");
   for(int j=0;j<4;j++)((Button)choices.Children[j]).Background=j==repeat?B("#CEE9FF"):Brushes.Transparent;};
  for(int j=0;j<4;j++){
   int k=j;choices.Children.Add(Btn(Text(periods[k],14),periods[k],()=>{repeat=k;refresh();},73,30));
  }
  refresh();
  date.TextChanged+=(s,e)=>refresh();time.TextChanged+=(s,e)=>refresh();p.Children.Add(info);
  var buttons=Row();buttons.Margin=new Thickness(0,4,0,0);p.Children.Add(buttons);
  Action<long> save=v=>{Host.CancelReminder(Model);Model.Repeat=v==0?0:repeat;Model.RepeatAnchor=v;Model.Due=v;Suggested=null;Edit();RefreshAlarm();Refresh();Host.Flush();win.Close();};
  var ok=Btn(Text(Training?"Попробовать":"Напомнить",15,true),"Установить",()=>{
   DateTime tod,day;
   if(!DateTime.TryParseExact(date.Text.Trim(),"dd.MM.yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out day)||!DateTime.TryParseExact(time.Text.Trim(),new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out tod)){info.Text="Проверьте дату и время";return;}
   var local=day.Date+tod.TimeOfDay;
   if(TimeZoneInfo.Local.IsInvalidTime(local)){info.Text="Такого времени в этот день нет";return;}
   if(local<=DateTime.Now){info.Text="Выберите время в будущем";return;}
   save(local.ToUniversalTime().Ticks);
  },118,34);ok.IsDefault=true;ok.Background=B("#1768AB");ok.Foreground=Brushes.White;buttons.Children.Add(ok);
  buttons.Children.Add(Btn(Text("Отмена",15),"Отмена",win.Close,90));
  if(Model.Due>0)buttons.Children.Add(Btn(Text("Убрать",15),"Снять напоминание",()=>save(0),88));
  win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)win.Close();};
  win.Loaded+=(s,e)=>{time.Focus();time.SelectAll();};win.Closed+=(s,e)=>{pop.IsOpen=false;TrainingAlarm=null;};
  if(Training){TrainingAlarm=win;Host.Tour?.PauseFor(win);win.Show();}else win.ShowDialog();
 }
}
}

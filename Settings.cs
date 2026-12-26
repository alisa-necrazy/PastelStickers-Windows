using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using static Stickers.Ui;
namespace Stickers {
public static partial class Host {
 internal sealed partial class NoteMenu {
  const int HistoryPage=30,MorePage=31;
  int sectionId;
  static readonly string[] titles={"Настройки","Оформление","Рабочий стол","Напоминания","Общие","Данные и обновления"};
  void SettingsContent(bool rail){
   int id=sectionId;
   var p=Screen(2,titles[id],new[]{323,426,rail?412:286,335,rail?344:308,358}[id]);
   Action<string,Action,string> row=(label,action,icon)=>p.Children.Add(ActionRow(label,action,icon));
   Action<string,Action,bool> toggle=(label,action,value)=>{
    var b=ActionRow(label,()=>{action();Changed();Flush();Settings();},null,Switch(value));
    System.Windows.Automation.AutomationProperties.SetHelpText(b,value?"Включено":"Выключено");p.Children.Add(b);
   };
   Action<string,string,int> choice=(name,value,k)=>{
    var tail=Row();var t=Line(value,13,false,Muted);t.MaxWidth=159;tail.Children.Add(t);tail.Children.Add(Place(Arrow(),6));
    p.Children.Add(ActionRow(name,()=>Choices(k),null,tail));
   };
   if(id==0){
    var icons=new[]{"","Type","PanelsTopLeft","Bell","Settings","Folder"};
    for(int i=1;i<=5;i++){int j=i;p.Children.Add(ActionRow(titles[j],()=>{sectionId=j;Settings();},icons[i],Arrow()));}
    p.Children.Add(Divider());row("Как пользоваться",()=>Leave(OpenGuide),"SquareCheckBig");
   }else if(id==1){
    p.Children.Add(PreviewSheet(Board.Typeface,Board.TextSize));
    p.Children.Add(ActionRow("Готовые темы",Themes,"Layers",Arrow()));
    p.Children.Add(PaletteEntry());choice("Шрифт",FontLabels[Board.Typeface],0);choice("Размер текста",Board.TextSize.ToString(),1);
    p.Children.Add(Divider());
    toggle("Тёмная тема",ToggleTheme,Dark);
    toggle("Как в Windows",()=>{Board.FollowSystem=!Board.FollowSystem;if(Board.FollowSystem)ApplyTheme(SystemDark());},Board.FollowSystem);
   }else if(id==2){
    p.Children.Add(ActionRow("Рабочие пространства",()=>Spaces(false,true),"Folder",Arrow()));
    choice("Панель создания",Styles[Board.DockStyle],2);
    if(rail){
     choice("Край экрана",Edges[Board.Edge],3);
     if(SlimRail)toggle("Автоскрытие язычков",()=>{Board.AutoHide=!Board.AutoHide;DrawDock();LowerRail();},Board.AutoHide);
     toggle("Колонка поверх окон",()=>{Dock.Topmost=Board.RailTopmost=!Board.RailTopmost;LowerRail();},Board.RailTopmost);
    }
    p.Children.Add(Divider());
    toggle("Привязка стикеров",()=>Board.DisableSnap=!Board.DisableSnap,!Board.DisableSnap);
    toggle("Увеличивать высоту при вводе",()=>Board.DisableGrow=!Board.DisableGrow,!Board.DisableGrow);
    row("Выровнять заметки",()=>Leave(()=>AlignNotes()),"Grid");
   }else if(id==3){
    toggle("Открывать при напоминании",()=>Board.OpenOnReminder=!Board.OpenOnReminder,Board.OpenOnReminder);
    toggle("Звук напоминания",()=>Board.NoSound=!Board.NoSound,!Board.NoSound);
    toggle("Предлагать время из текста",()=>{Board.NoSmartDates=!Board.NoSmartDates;foreach(var n in Cards)n.Suggest();},!Board.NoSmartDates);
    p.Children.Add(ActionRow("Через",()=>Defaults(false),null,Line(Board.DefaultDelay+" мин",14,true,Blue)));
    p.Children.Add(ActionRow("Повтор",()=>Defaults(true),null,Line(Repeats[Board.DefaultRepeat],14,true,Blue)));
    p.Children.Add(Place(Wrapped("Напишите «завтра в 15:00» и подтвердите время. Уведомления работают, пока приложение запущено."),20,6,16));
   }else if(id==4){
    if(rail)toggle("Звук отрыва",()=>Board.PaperSound=!Board.PaperSound,Board.PaperSound);
    if(SystemParameters.ClientAreaAnimation&&!SystemParameters.HighContrast)toggle("Анимация",()=>Board.ReduceMotion=!Board.ReduceMotion,Motion);
    else p.Children.Add(Place(Wrapped("Анимацию отключили в Windows."),20,6,16));
    toggle("Подсказки",()=>{Board.NoHints=!Board.NoHints;Board.HintsSeen=0;},!Board.NoHints);
    row("Быстрый старт · 3 шага",()=>Leave(StartShortGuide),"SquareCheckBig");
    toggle("Создать по Ctrl + Alt + N",()=>{Board.HotkeyOff=!Board.HotkeyOff;SetupHotkey();},!Board.HotkeyOff);
    toggle("Запуск при входе в Windows",ToggleStartup,Startup());
    p.Children.Add(Place(Wrapped("Ctrl + Shift + F открывает поиск из заметки."),20,8,16));
   }else{
    row("Экспорт заметок",()=>Transfer(true),"Copy");row("Импорт заметок",()=>Transfer(false),"Folder");
    row("Папка с заметками",()=>Leave(OpenFolder),"Folder");
    p.Children.Add(Divider());row("Обновления",UpdatePage,"Layers");row("Как пользоваться",()=>Leave(OpenGuide),"SquareCheckBig");
    p.Children.Add(Place(Wrapped("Стикеры "+Updates.Running.ToString(3)+"  ·  Простота\nКопия включает историю и корзину. Файл хранится без шифрования."),20,8,16));
   }
  }
  static readonly string[] Repeats={"Один раз","Каждый день","Каждую неделю","Каждый месяц"};
  void Defaults(bool repeat){
   var p=Screen(43,repeat?"Повтор":"Время по умолчанию",228);
   int[] delays={15,30,60,120};
   for(int i=0;i<4;i++){
    int j=i;bool chosen=repeat?Board.DefaultRepeat==i:Board.DefaultDelay==delays[i];
    p.Children.Add(ActionRow(repeat?Repeats[i]:delays[i]+" мин",()=>{if(repeat)Board.DefaultRepeat=j;else Board.DefaultDelay=delays[j];Changed();Flush();Settings();},null,chosen?Icon("Check",16):null));
   }
  }
  void Themes(){
   var p=Screen(4,"Готовые темы",346);
   p.Children.Add(Place(Wrapped("Меняют палитру и светлый или тёмный режим всех стикеров. Ваши пять цветов сохранятся."),18,2,18,8));
   foreach(int index in new[]{3,14,16,5,10}){
    bool dark=index==5||index==10;
    var palette=PaletteBook.All[index];
    var samples=Samples(palette.Values,15);
    p.Children.Add(ActionRow(palette.Title+(dark?" · ночь":" · день"),()=>{
     Board.FollowSystem=false;Board.Palette.Mode=0;Board.Palette.Set=index;RepaintPalette(Board.Palette);ApplyTheme(dark);Settings();
    },null,samples));
   }
  }
  static TextBlock Wrapped(string s){var t=Text(s,13);t.Foreground=Muted;t.TextWrapping=TextWrapping.Wrap;t.LineHeight=18;return t;}
  void Transfer(bool export){
   confirming=true;
   try{
    FileDialog dlg=export?(FileDialog)new SaveFileDialog{FileName="Стикеры "+DateTime.Now.ToString("yyyy-MM-dd HH-mm"),OverwritePrompt=true}:new OpenFileDialog();
    dlg.Filter="Заметки (*.json)|*.json";dlg.DefaultExt=".json";dlg.Title=export?"Экспорт заметок":"Импорт заметок";
    if(dlg.ShowDialog(this)!=true)return;
    if(export){ExportTo(dlg.FileName);Toast("Копия сохранена","Скопированы заметки, история и корзина.","Понятно",null,null,null,5);}
    else if(MessageBox.Show(this,"Добавить новые записи в «Скрытые» и перенести корзину? Существующие записи и настройки сохранятся.","Импорт",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK){
     int n=ImportFrom(dlg.FileName);Toast("Импорт завершён","Добавлено записей — "+n+". Совпадающие записи пропущены.","Понятно",null,null,null,6);
    }
   }catch(Exception e){MessageBox.Show(this,e.Message,"Не удалось перенести заметки",MessageBoxButton.OK,MessageBoxImage.Warning);}
   finally{confirming=false;}
  }
  void MorePageMenu(){
   var c=note.Model;
   var p=Screen(MorePage,"Действия",412);
   Action<string,Action,string> row=(t,f,ic)=>p.Children.Add(ActionRow(t,()=>Leave(f),ic));
   row(c.Locked?"Разрешить правки":"Заблокировать текст",()=>{c.Locked=!c.Locked;note.SetLock();Changed();Flush();},"Lock");
   if(!c.Locked){
    row(c.NoTitle?"Показать заголовок":"Скрыть заголовок",note.ToggleTitle,"Type");
    p.Children.Add(ActionRow("История изменений",History,"Layers",Line(c.History.Count.ToString(),13,false,Muted)));
    row(c.Image==null?"Фото из буфера":"Заменить фото из буфера",note.PasteImage,"Copy");
    if(c.Image!=null)row("Убрать фото",()=>note.ChangeImage(null),"X");
    if(c.ManualHeight)row("Вернуть автовысоту",()=>{c.ManualHeight=false;Board.DisableGrow=false;note.QueueGrow();Changed();},"Size");
   }
   p.Children.Add(Divider());
   row(focus==note?"Вернуть все":"Фокус на заметке",()=>FocusOnly(note),"Eye");
   if(focus==note&&stack!=null)row("Следующий в стопке",NextInStack,"Layers");
   else if(focus!=note&&c.Category!=""&&Cards.Any(w=>w.IsVisible&&w!=note&&w.Model.Category==c.Category))row("Собрать категорию в стопку",()=>FocusOnly(note,true),"Layers");
   foreach(System.Text.RegularExpressions.Match link in NoteWindow.Links(BodyText(c)).Cast<System.Text.RegularExpressions.Match>().Take(5)){
    string url=link.Value;row(url,()=>NoteWindow.OpenLink(url),"Chevron");
   }
   p.Children.Add(Place(Wrapped("Ctrl + щелчок открывает ссылку. Для стопки задайте нескольким листкам одну категорию."),18,6,16));
   Height=Math.Min(area.Height-18,140+(p.Children.Count-3)*39)+46;
  }
  void History(){
   var list=note.Model.History;
   var p=Screen(HistoryPage,"История изменений",Math.Min(490,146+list.Count*60));
   p.Children.Add(Place(Wrapped(list.Count==0?"Здесь появятся предыдущие версии текста.":"До 12 версий. Нажмите на запись для просмотра."),18,0,16,8));
   foreach(var r in list){
    var v=new StackPanel{Width=281};var stamp=new DateTime(r.Time,DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy   HH:mm:ss");
    string txt=r.Title+"\n"+string.Join("\n",r.Lines.Select(l=>string.Concat(l.Select(i=>i.Text))));
    v.Children.Add(Line(stamp,13,true,Blue));v.Children.Add(Line(txt.Trim().Replace("\n"," · "),14));
    p.Children.Add(Place(ButtonFor(v,stamp,()=>{
     var box=Screen(HistoryPage,"Версия от "+stamp.Substring(0,5),380);
     box.Children.Add(Place(Wrapped(stamp),18,0,16,8));
     var restore=Primary("Восстановить",()=>Leave(()=>note.RestoreRevision(r)),155);
     box.Children.Add(Place(restore,18,0,0,12));
     if(r.Image!=null)box.Children.Add(new Image{Source=NoteWindow.Decode(r.Image),Height=90});
     box.Children.Add(Place(Wrapped(txt.Trim()),18,0,16));
    },314,58),12));
   }
  }
 }
}
}

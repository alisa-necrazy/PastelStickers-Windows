#if TEST
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Controls;
using System.Windows.Input;
using static Stickers.Host;
namespace Stickers {
public static partial class Tests {
 static void LightTests(string stage){
  if(stage=="again"){
   Assert(Cards.Count(w=>w.Body==null)>=250,"deferred editors after restart");
   var a=Cards.First(w=>w.Model.Title=="Сохранено");
   Assert(a.Model.History.Any()&&a.Model.Locked&&a.Model.NoTitle,"revision lock and title preferences persist");
   var imported=Cards.First(w=>w.Model.Title=="Импорт");
   Assert(imported.Body==null&&imported.Model.Hidden,"imports stay hidden");
   imported.Reveal();Assert(imported.Body!=null&&imported.IsVisible,"deferred editor works");
   return;
  }
  var c=new Card{Title="Тест"}.Line("Подчеркнутый пункт","box").Line("Обычный пункт","box");c.Lines[0][1].Style=4;
  Host.Board.Notes.Add(c);var n=new NoteWindow(c);Cards.Add(n);n.Reveal();n.UpdateLayout();
  var p=(Paragraph)n.Body.Document.Blocks.FirstBlock;
  var box=(Border)((InlineUIContainer)p.Inlines.FirstInline).Child;
  var run=(Run)p.Inlines.LastInline;
  KeyPress(box,Key.Space);n.UpdateLayout();
  Assert(run.TextDecorations.Count==2&&n.Body.Snapshot()[0].Last().Style==4,"task strike and underline coexist without permanent strike");
  Snap(n,"strike");KeyPress(box,Key.Space);Assert(run.TextDecorations.Count==1&&run.TextDecorations[0].Location==TextDecorationLocation.Underline,"uncheck restores original underline");
  n.Body.Focus();n.Body.Selection.Select(run.ContentStart,run.ContentEnd);Snap(n,"context");
  n.ShowSelection();Assert(n.SelectionBar.IsOpen,"floating selection formatting");
  n.ToggleTitle();Assert(!n.Heading.IsVisible,"hide title without deleting it");n.ToggleTitle();
  n.Heading.Text="Сохранено";n.BeforeEdit(true);var snapshot=c.History.First();n.Heading.Text="Изменено";
  n.Options();Pick(CurrentMenu,"Ещё");Snap(CurrentMenu,"more");Pick(CurrentMenu,"История изменений");Snap(CurrentMenu,"history");CurrentMenu.Dismiss();
  n.RestoreRevision(snapshot);n=Cards.First(w=>w.Model==c);
  Assert(c.Title=="Сохранено"&&c.History.First().Title=="Изменено","reversible history");
  n.ToggleTitle();c.Locked=true;n.SetLock();Assert(n.Body.IsReadOnly&&n.Heading.IsReadOnly,"lock protects both fields");
  n.Options();Pick(CurrentMenu,"Ещё");Pick(CurrentMenu,"Фокус на заметке");Assert(Cards.Count(w=>w.IsVisible)==1&&Cards.All(w=>!w.Model.Hidden),"focus leaves saved visibility alone");
  Pick(n,"Вернуть все");Assert(Cards.All(w=>w.IsVisible),"focus restores");
  var other=Cards.First();other.Model.Category=c.Category="Проект";FocusOnly(n,true);Assert(!other.IsVisible,"group tucked");NextInStack();
  Assert(other.IsVisible&&!n.IsVisible,"cycle stack");EndFocus();Assert(n.IsVisible&&other.IsVisible,"restore stack");
  n.Left=other.Left+other.Width-30;n.Top=other.Top+4;SnapNote(n);
  Assert(Math.Abs(n.Top-other.Top)<1,"snap to adjacent note");
  var dateCard=Cards.Last();dateCard.Model.Due=DateTime.Now.Date.AddHours(20).ToUniversalTime().Ticks;
  Host.List();var menu=CurrentMenu;Pick(menu,"Фильтры");Pick(menu,"Сегодня");Snap(menu,"today");
  Assert(menu.Results.Children.OfType<Button>().Any(b=>(string)b.Tag==c.Id),"today reminders");
  Pick(menu,"Сбросить");Pick(menu,"Сортировка");Pick(menu,"Сначала с напоминанием");Assert(Host.Board.Sort==3,"sort changes");
  dateCard.Model.Due=0;menu.Dismiss();
  Host.List();menu=CurrentMenu;Pick(menu,"Настройки");Pick(menu,"Оформление");Pick(menu,"Готовые темы");Snap(menu,"themes");
  Pick(menu,"Графит · ночь");Assert(Host.Dark&&Host.Board.Palette.Set==10,"theme preset pairs night mode and graphite");
  Pick(menu,"Готовые темы");Pick(menu,"Шалфей · день");Assert(!Host.Dark&&Host.Board.Palette.Set==14,"day theme");
  Pick(menu,"Назад");Pick(menu,"Рабочий стол");Snap(menu,"desktop");Pick(menu,"Автоскрытие язычков");Assert(Host.Board.AutoHide,"toggle auto hide");
  Pick(menu,"Автоскрытие язычков");Pick(menu,"Назад");Pick(menu,"Данные и обновления");Snap(menu,"data");menu.Dismiss();
  New(0);var grow=Cards.Last();double h=grow.Height;
  grow.Body.AppendText(string.Join("\n",Enumerable.Repeat("Задача",12)));WaitForSlide();
  Assert(grow.Height>h,"auto grow on overflow");
  grow.Body.AppendText(" https://example.com");
  Assert(NoteWindow.Links(grow.Model.Lines.Last().Last().Text).Count==1,"recognize URL");
  var png=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Dir,"strike.png")));grow.ChangeImage(png);
  Assert(NoteWindow.Decode(grow.Model.Image)!=null,"picture from stored data");Snap(grow,"photo");
  grow.ChangeImage(null);
  var blank=new Card{Hidden=true}.Line("");var empty=new NoteWindow(blank);Host.Board.Notes.Add(blank);Cards.Add(empty);
  RestoreHub();WaitForSlide();int all=Hub.Results.Children.Count;Hub.MinimizeHub();OpenPanel(true);Pick(CurrentMenu,"Все заметки");
  Assert(CurrentMenu.Results.Children.Count==all&&all==Cards.Count,"same number including blanks");CurrentMenu.Dismiss();
  Host.Board.LightPracticeSeen=false;OpenGuide();Tour.KeyboardAction();Click(Tour.Sample.CloseBtn);Assert(Tour==null&&!Host.Board.LightPracticeSeen,"early X is not completion");
  OpenGuide();Tour.KeyboardAction();Tour.Sample.Body.AppendText("Черновик");Click(Tour.Sample.CloseBtn);
  Assert(Tour!=null&&!Host.Board.LightPracticeSeen,"early X offers to keep typed text");
  Click(Buttons(Tour.Tip).First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="Убрать"));
  Assert(Tour==null&&!Host.Board.LightPracticeSeen,"discarding interrupted practice does not mark completion");
  OpenGuide();Tour.KeyboardAction();var page=Tour.Sample;page.Body.AppendText("Собрать рюкзак");Click(page.Pin);Pick(page,"Список задач");
  Click(page.Bell);Pick(page.TrainingAlarm,"Завтра");Pick(page.TrainingAlarm,"Установить");
  Assert(new DateTime(page.Model.Due,DateTimeKind.Utc).ToLocalTime()==DateTime.Today.AddDays(1).AddHours(9),"tomorrow preset");
  page.Recolor((page.Model.Color+1)%5);Click(page.CloseBtn);Tour.ReturnSample();
  Click(Buttons(Tour.Tip).First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="Оставить стикер"));
  Assert(Tour==null&&Cards.Last().Model.Lines.SelectMany(l=>l).Any(t=>t.Text=="Собрать рюкзак")&&Cards.Last().Model.Due==0,"keep sample without notification");
  var file=Path.Combine(Dir,"copy.json");ExportTo(file);
  Assert(ImportFrom(file)==0,"import ignores duplicate IDs");
  var b=Store.Read(file);b.Notes.Add(new Card{Title="Импорт"}.Line("текст"));
  var scratch=new Store(Path.Combine(Dir,"import"));scratch.Save(b);int before=Cards.Count;
  Assert(ImportFrom(scratch.FileName)==1&&Cards.Count==before+1,"merge import");
  File.WriteAllText(file,"{!");bool failed=false;try{ImportFrom(file);}catch{failed=true;}
  Assert(failed&&Cards.Count==before+1,"reject invalid import");
  var sw=System.Diagnostics.Stopwatch.StartNew();
  for(int j=0;j<250;j++){var item=new Card{Title="Покупки "+j,Hidden=true}.Line("Список покупок на выходные").Line("Хлеб","box").Line("Чай","box");Host.Board.Notes.Add(item);Cards.Add(new NoteWindow(item));}
  Action<string> perf=x=>File.AppendAllText(Path.Combine(Dir,"timing.txt"),x+"\n");
  perf("250 hidden ms "+sw.ElapsedMilliseconds);RestoreHub();WaitForSlide();
  foreach(string q in new[]{"П","По","Пок","Поку","Покуп","Покупк","Покупки","Покупки 2"}){sw.Restart();Hub.Search.Text=q;Hub.UpdateLayout();perf(q+" "+sw.ElapsedMilliseconds);}
  Assert(Hub.Results.Children.Count==25,"limit rendered results");Pick(Hub,"Показать ещё");Assert(Hub.Results.Children.Count==49,"next page");
  Hub.Search.Text="Покупки 249";Assert(Hub.Results.Children.Count==1,"full text beyond visible list");Hub.MinimizeHub();
  Changed();Flush();
 }
}
}
#endif

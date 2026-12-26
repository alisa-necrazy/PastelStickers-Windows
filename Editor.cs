using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Input;
using static Stickers.Ui;

namespace Stickers {
public class Editor:RichTextBox {
 internal static readonly ControlTemplate Slim=LoadScroll();
 internal ScrollBar Scroll;
 static ControlTemplate LoadScroll(){
  using(var s=typeof(Editor).Assembly.GetManifestResourceStream("SlimScroll.xaml"))
   return (ControlTemplate)System.Windows.Markup.XamlReader.Load(s);
 }
 public override void OnApplyTemplate(){
  base.OnApplyTemplate();
  var host=GetTemplateChild("PART_ContentHost") as ScrollViewer;
  if(host==null)return;
  host.ApplyTemplate();
  Scroll=host.Template.FindName("PART_VerticalScrollBar",host) as ScrollBar;
  if(Scroll==null)return;
  Scroll.Width=10;Scroll.MinWidth=0;Scroll.Focusable=false;
  Scroll.Template=Slim;
 }
 static readonly TextDecorationCollection TaskLine=TextDecorations.Strikethrough.Clone();
 static readonly TextDecorationCollection UnderDone=Decor(12);
 static readonly Style TaskText=new Style(typeof(Run)){Setters={new Setter(Inline.TextDecorationsProperty,TaskLine)}};
 public Action Changed=()=>{};
 public Editor(Card card){
  AllowDrop=false;IsDocumentEnabled=true;AcceptsTab=false;FontFamily=new FontFamily("Segoe UI");
  FontSize=card.Code?24:15;FontWeight=card.Code?FontWeights.SemiBold:FontWeights.Normal;
  Background=Brushes.Transparent;BorderThickness=new Thickness(0);Padding=new Thickness(0);
  IsInactiveSelectionHighlightEnabled=true;VerticalScrollBarVisibility=ScrollBarVisibility.Auto;HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
  SetResourceReference(ForegroundProperty,"Ink");
  var doc=new FlowDocument{PagePadding=new Thickness(0),LineHeight=card.Code?31:21,FontFamily=FontFamily,FontSize=FontSize,FontWeight=FontWeight};
  doc.SetResourceReference(FlowDocument.ForegroundProperty,"Ink");
  var style=new Style(typeof(Paragraph));style.Setters.Add(new Setter(Block.MarginProperty,new Thickness(0,0,0,5)));
  doc.Resources.Add(typeof(Paragraph),style);
  foreach(var line in card.Lines){
   var p=new Paragraph();doc.Blocks.Add(p);
   foreach(var piece in line){
    if(piece.Marker!=null){p.Inlines.Add(Marker(piece.Marker));continue;}
    if(piece.Style==-1){p.Inlines.Add(new LineBreak());continue;}
    var r=new Run(piece.Text);
    if((piece.Style&1)>0)r.FontWeight=FontWeights.Bold;
    if((piece.Style&2)>0)r.FontStyle=FontStyles.Italic;
    if((piece.Style&4)>0||(piece.Style&8)>0)r.TextDecorations=Decor(piece.Style);
    if((piece.Style&16)>0)r.Background=PaletteBook.Marker;
    p.Inlines.Add(r);
   }
   DoneStyle(p);
  }
  if(doc.Blocks.Count==0)doc.Blocks.Add(new Paragraph());
  Document=doc;
  DataObject.AddPastingHandler(this,(s,e)=>{
   if(!e.DataObject.GetDataPresent(DataFormats.UnicodeText)){e.CancelCommand();return;}
   e.DataObject=new DataObject(DataFormats.UnicodeText,e.DataObject.GetData(DataFormats.UnicodeText));e.FormatToApply=DataFormats.UnicodeText;
  });
  TextChanged+=(s,e)=>Changed();
  PreviewKeyDown+=(s,e)=>{
   if(IsReadOnly)return;
   var p=CaretPosition.Paragraph;
   if(p==null)return;
   var k=Kind(p.Inlines.FirstInline);
   if(e.Key==Key.Enter && Keyboard.Modifiers==ModifierKeys.None && k!=null && Selection.IsEmpty){
    e.Handled=true;
    if(String.IsNullOrWhiteSpace(new TextRange(p.ContentStart,p.ContentEnd).Text.Replace("\uFFFC","").Replace("\u0000",""))){Toggle(k=="dot"?"dot":"box");return;}
    BeginChange();
    try{
     var pos=CaretPosition.InsertParagraphBreak();
     var next=pos.Paragraph;
     if(next!=null){
      var m=Marker(k=="dot"?"dot":"box");next.Inlines.InsertBeforeOrAdd(m);
      DoneStyle(next);CaretPosition=m.ElementEnd.GetInsertionPosition(LogicalDirection.Forward);
     }
    }finally{EndChange();}
   }
   if(e.Key==Key.B && Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){e.Handled=true;Toggle("dot");}
   if(e.Key==Key.L && Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)){e.Handled=true;Toggle("box");}
  };
 }
 static TextDecorationCollection Decor(int f){
  var d=new TextDecorationCollection();if((f&4)!=0)d.Add(TextDecorations.Underline[0]);if((f&8)!=0)d.Add(TextDecorations.Strikethrough[0]);return d;
 }
 static string Kind(Inline item)=>((item as InlineUIContainer)?.Child as FrameworkElement)?.Tag as string;
 static void DoneStyle(Paragraph p){
  if(p==null)return;
  bool done=p.Inlines.Any(i=>Kind(i)=="checked");
  // Keep the manual underline when the task state changes.
  foreach(var r in p.Inlines.OfType<Run>()){
   if(r.TextDecorations==UnderDone){if(!done)r.TextDecorations=Decor(4);}
   else if(done&&r.TextDecorations!=null&&r.TextDecorations.Count==1&&r.TextDecorations[0].Location==TextDecorationLocation.Underline)r.TextDecorations=UnderDone;
  }
  if(done){
   p.Resources[typeof(Run)]=TaskText;
   p.Foreground=B("#69766B");
  }else{
   p.Resources.Remove(typeof(Run));p.ClearValue(TextElement.ForegroundProperty);
  }
 }
 public InlineUIContainer Marker(string kind){
  if(kind=="dot"){
   var dot=Text("•",16);dot.Tag=kind;dot.Width=17;dot.SetResourceReference(TextBlock.ForegroundProperty,"Ink");
   return new InlineUIContainer(dot){BaselineAlignment=BaselineAlignment.Center};
  }
  var a=new Border{CornerRadius=new CornerRadius(4),Height=16,Width=16,BorderThickness=new Thickness(1.4)};
  var wrap=new Border{Background=Brushes.Transparent,Child=a,Padding=new Thickness(0,1,8,1),Tag=kind,Cursor=Cursors.Hand,ToolTip="Отметить выполнение"};
  var m=new InlineUIContainer(wrap){BaselineAlignment=BaselineAlignment.Center};
  Action redraw=()=>{
   bool done=(string)wrap.Tag=="checked";
   System.Windows.Automation.AutomationProperties.SetName(wrap,done?"Выполнено, снять отметку":"Отметить выполнение");
   a.Background=done?PaletteBook.Check:Brushes.Transparent;a.BorderBrush=done?PaletteBook.Check:B("#A2293D31");
   a.Child=done?new System.Windows.Shapes.Path{Data=Geometry.Parse("M1 5L4 8 11 1"),Stroke=Brushes.White,StrokeThickness=2,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round,StrokeStartLineCap=PenLineCap.Round,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}:null;
  };
  redraw();
  wrap.Focusable=true;
  Action flip=()=>{
   if(IsReadOnly)return;
    wrap.Tag=(string)wrap.Tag=="checked"?"box":"checked";redraw();DoneStyle(m.Parent as Paragraph);Changed();
  };
  wrap.PreviewMouseLeftButtonDown+=(s,e)=>{e.Handled=true;flip();};
  wrap.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Space){e.Handled=true;flip();}};
  return m;
 }
 public void Repaint(){
  foreach(var p in Document.Blocks.OfType<Paragraph>()){
   DoneStyle(p);
   foreach(var run in p.Inlines.OfType<Run>())if(run.Background is SolidColorBrush bg&&bg.Color.A>0)run.Background=PaletteBook.Marker;
   foreach(var child in p.Inlines.OfType<InlineUIContainer>())if(child.Child is Border wrap&&wrap.Child is Border a)
    a.BorderBrush=(string)wrap.Tag=="checked"?PaletteBook.Check:B("#A2293D31");
  }
 }
 public void Toggle(string k){
  Focus();
  if(IsReadOnly)return;
  bool single=Selection.IsEmpty;
  var paragraphs=Document.Blocks.OfType<Paragraph>().Where(p=>single
    ?p==(CaretPosition.Paragraph??Document.Blocks.FirstBlock as Paragraph)
    :Selection.Start.CompareTo(p.ElementEnd)<0&&Selection.End.CompareTo(p.ContentStart.GetInsertionPosition(LogicalDirection.Forward)??p.ContentStart)>0).ToArray();
  if(paragraphs.Length==0)return;
  BeginChange();
  try{
   Func<Paragraph,bool> matches=line=>Kind(line.Inlines.FirstInline)==k||(k=="box"&&Kind(line.Inlines.FirstInline)=="checked");
   bool remove=paragraphs.All(matches);
   foreach(var p in paragraphs){
    if(!remove&&matches(p))continue;
    if(Kind(p.Inlines.FirstInline)!=null)p.Inlines.Remove(p.Inlines.FirstInline);
    if(!remove){
     var m=Marker(k);p.Inlines.InsertBeforeOrAdd(m);
     if(single)CaretPosition=m.ElementEnd.GetInsertionPosition(LogicalDirection.Forward);
    }
    DoneStyle(p);
   }
  }finally{EndChange();}
  Changed();
 }
 public void Format(int f){
  Focus();var sel=Selection;
  if(f==1)EditingCommands.ToggleBold.Execute(null,this);
  if(f==2)EditingCommands.ToggleItalic.Execute(null,this);
  if(f==4||f==8){
   var old=sel.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
   int style=0;if(old==UnderDone)style=4;else if(old!=null&&old!=TaskLine)foreach(var d in old){if(d.Location==TextDecorationLocation.Underline)style|=4;if(d.Location==TextDecorationLocation.Strikethrough)style|=8;}
   sel.ApplyPropertyValue(Inline.TextDecorationsProperty,Decor(style^f));
  }
  if(f==4||f==8)foreach(var p in Document.Blocks.OfType<Paragraph>())DoneStyle(p);
  if(f==16)sel.ApplyPropertyValue(TextElement.BackgroundProperty,(sel.GetPropertyValue(TextElement.BackgroundProperty) as SolidColorBrush)?.Color==PaletteBook.Marker.Color?Brushes.Transparent:PaletteBook.Marker);
  Changed();
 }
 static void Collect(InlineCollection items,List<Piece> line){
  foreach(Inline i in items){
   if(i is Span span){Collect(span.Inlines,line);continue;}
   if(i is LineBreak){line.Add(new Piece("",-1));continue;}
   if(i is InlineUIContainer){line.Add(new Piece{Marker=Kind(i)});continue;}
   if(!(i is Run r)||r.Text.Length==0)continue;
   int f=0;
   if(r.FontWeight.ToOpenTypeWeight()>=700)f|=1;
   if(r.FontStyle==FontStyles.Italic)f|=2;
   if(r.TextDecorations==UnderDone)f|=4;else if(r.TextDecorations!=null&&r.TextDecorations!=TaskLine)foreach(var d in r.TextDecorations){if(d.Location==TextDecorationLocation.Underline)f|=4;if(d.Location==TextDecorationLocation.Strikethrough)f|=8;}
   if(r.Background is SolidColorBrush b&&b.Color.A>0)f|=16;
   line.Add(new Piece(r.Text,f));
  }
 }
 public List<List<Piece>> Snapshot(){
  var result=new List<List<Piece>>();
  foreach(var block in Document.Blocks){
   var line=new List<Piece>();result.Add(line);
   if(block is Paragraph p)Collect(p.Inlines,line);
   else line.Add(new Piece(new TextRange(block.ContentStart,block.ContentEnd).Text));
  }return result;
 }
}
static class InlineTools {
 public static void InsertBeforeOrAdd(this InlineCollection items,Inline i){
  if(items.Count==0)items.Add(i);else items.InsertBefore(items.FirstInline,i);
 }
}
}



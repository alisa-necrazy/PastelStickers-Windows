using System;
using System.Linq;
using System.Windows.Media;

namespace Stickers {
// IDs follow the original palette catalog. The five stored note indexes never change.
public sealed class ColorChoice {
 public int Mode, Set;
 public string Single="#222222";
 public string[] Custom=(string[])PaletteBook.All[2].Values.Clone();
 internal ColorChoice Copy()=>new ColorChoice{Mode=Mode,Set=Set,Single=Single,Custom=(string[])Custom.Clone()};
 internal static ColorChoice Normalize(ColorChoice x){
  if(x==null)return new ColorChoice();
  if(x.Set<0||x.Set>=PaletteBook.All.Length)x.Set=0;
  if(x.Mode<0||x.Mode>2)x.Mode=0;
  if(!PaletteBook.Valid(x.Single))x.Single="#222222";
  if(x.Custom==null||x.Custom.Length!=5||!x.Custom.All(PaletteBook.Valid))x.Custom=(string[])PaletteBook.All[0].Values.Clone();
  return x;
 }
 internal string[] Resolve()=>Mode==1?Enumerable.Repeat(Single,5).ToArray():Mode==2?Custom:PaletteBook.All[Set].Values;
 internal string Label()=>Mode==1?"Один цвет":Mode==2?"Свои пять":PaletteBook.All[Set].Title;
}
internal static class PaletteBook {
 internal sealed class Set {
  internal readonly string Title;
  internal readonly string[] Values;
  internal Set(string name,string colors){Title=name;Values=colors.Split(' ').Select(h=>"#"+h).ToArray();}
 }
 internal static readonly Set[] All={
  new Set("Классика","FFF1A7 CBF1BD C1E6FF FFCFE1 FFDAB0"),
  new Set("Зефир","FFE3AE AAF0D9 BCCAFF E1B9F7 FFBCCA"),
  new Set("Ботаника","E8C983 ACC596 84BDB3 D7A6A1 EFA97E"),
  new Set("Лён","E8DAC1 C5CBBE B8C6D1 D2BFCB D9B7A1"),
  new Set("Лагуна","A4E8DE 56CCBE 75C4FA 91A6EB C3A6EB"),
  new Set("Сумерки","73562E 315F53 345581 594783 893E5B"),
  new Set("Маркеры","FFE030 B5ED51 4FCCFF F779B2 FF9342"),
  new Set("Контраст","F8D54E 007663 193368 D5A9E9 BF491E"),
  new Set("Чёрное и белое","FFFFFF CCCCCC 858585 404040 000000"),
  new Set("Калька","FFFFFF F3F3F3 E5E5E5 D7D7D7 C5C5C5"),
  new Set("Графит","777777 5B5B5B 414141 282828 141414"),
  new Set("Серебро","F4F7FA D5DCE4 A8B3C1 657487 2D3746"),
  new Set("Фотоплёнка","F8F5EF DAD5CB B0ABA3 706B63 292825"),
  new Set("Тушь","111111 FFFFFF 333333 E4E4E4 727272"),
  new Set("Шалфей","E5ECD8 C4D5B3 9EB998 73977D 385D51"),
  new Set("Капучино","FFF2DA EBD2AE D4AC87 9C6D51 553932"),
  new Set("Сирень","F1E5FF DCC6F6 B9A5E8 9474C4 604290"),
  new Set("Сакура","FFEAE9 FFC9D2 F39BB4 CD648A 91375D"),
  new Set("Морской бриз","204C71 4295AE 90DAD4 F1E6C7 FFAB87"),
  new Set("Деним","DDEDFD ACCDEF 76A5DC 3D6DA2 18375B"),
  new Set("Закат","FFD166 FF9958 F25E60 B33F72 54316F"),
  new Set("Ретро","E8B94A D45B38 F7E5BC 32938A 244C5C"),
  new Set("Неон","C3FF38 32F2D1 36BEFF AB7BFF FF4B9D"),
  new Set("Синтвейв","36165D 7638CE EB55AE FFAD98 60DEFA"),
 };
 internal static readonly string[] Sections={"Основные","Ч/Б","Мягкие","Яркие"};
 internal static readonly int[][] Groups={
  new[]{0,1,2,3,4,5},new[]{8,9,10,11,12,13},new[]{14,15,16,17,18,19},new[]{6,7,20,21,22,23}
 };
 internal static readonly string[] Chips=("FFFFFF E2E2E2 BABABA 999999 666666 444444 222222 000000 "+
  "FFF1A7 FFDAB0 FFCFE1 E1B9F7 C1E6FF AAF0D9 CBF1BD 9EB998 "+
  "F2B84A DF7151 B33F72 594783 345581 197973 385D51 553932").Split(' ').Select(s=>"#"+s).ToArray();
 internal static bool Valid(string s)=>s!=null&&s.Length==7&&s[0]=='#'&&s.Skip(1).All(Uri.IsHexDigit);
 internal static string Parse(string s){
  var h=s.Trim().ToUpperInvariant();if(!h.StartsWith("#"))h="#"+h;
  return Valid(h)?h:null;
 }
 internal static SolidColorBrush Paint(string hex){
  var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
 }
 static double Linear(double b)=>b<=.04045?b/12.92:Math.Pow((b+.055)/1.055,2.4);
 internal static double Lightness(string hex){
  var c=Paint(hex).Color;
  return .2126*Linear(c.R/255d)+.7152*Linear(c.G/255d)+.0722*Linear(c.B/255d);
 }
 internal static string InkFor(string hex){
  var y=Lightness(hex);
  if(y>=.24)return "#17202F";
  return y<=.18?"#FFFFFF":"#000000";
 }
 static readonly string[] OrigDots={"#FFE470","#99DF8B","#87CCFF","#FFA8CA","#FFB574"};
 static readonly string[] OrigInk={"#332D17","#203B26","#16344D","#462135","#4E2D17"};
 static readonly string[] OrigNames={"Жёлтый","Зелёный","Голубой","Розовый","Оранжевый"};
 internal static bool Single {get;private set;}
 internal static int Count=>Single?1:5;
 internal static readonly SolidColorBrush Marker=new SolidColorBrush();
 internal static readonly SolidColorBrush Check=new SolidColorBrush();
 internal static void RefreshAccents(){
  bool gray=Ui.Colors.All(hex=>hex.Substring(1,2)==hex.Substring(3,2)&&hex.Substring(3,2)==hex.Substring(5,2));
  Marker.Color=gray?Paint(Host.Dark?"#535353":"#DADADA").Color:Ui.B("#FFCF61").Color;
  Check.Color=Paint(gray?"#545454":"#397C45").Color;
 }
 internal static void Load(ColorChoice choice){
  Single=choice.Mode==1;
  bool classic=choice.Mode==0&&choice.Set==0;
  Ui.Colors=choice.Resolve().ToArray();
  RefreshAccents();
  Ui.Dots=classic?OrigDots:Ui.Colors;
  Ui.Inks=classic?OrigInk:Ui.Colors.Select(InkFor).ToArray();
  Ui.Names=classic?OrigNames:Ui.Colors.Select((s,i)=>Single?"Один цвет "+s:choice.Label()+" · "+(i+1)+" · "+s).ToArray();
 }
}
}

using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Xml;
public static class Calls
{
 public static List<string> FailureDetails { get; } = [];
 public static string[] Run()
 {
  FailureDetails.Clear();
  var rows = new List<string>();
  void Case(string name, Func<object?> action) { try { rows.Add(name + "=" + Show(action())); } catch(Exception e) { FailureDetails.Add(name+"\n"+e);var chain=new List<string>(); for(Exception? x=e;x!=null;x=x.InnerException) chain.Add(x.GetType().FullName+":"+(x is ArgumentException a?a.ParamName:"")); rows.Add(name+"=!"+string.Join(" -> ",chain)); } }
  var invariant=CultureInfo.InvariantCulture;
  Case("defaults",()=> {var p=new PropertyGroupDescription(); return $"{p.PropertyName??"<null>"}|{p.Converter==null}|{p.StringComparison}";});
  foreach(string? path in new string?[]{null,"","Name","Child","Child.Name","Items[1]","Map[key]","Missing","Child.Missing","Child.Name.Length","[1]","Name/Length","/Name","."})
  { var captured=path; Case("path:"+(path??"<null>"),()=>new PropertyGroupDescription(captured!).GroupNameFromItem(new Item(),7,invariant)); }
  Case("null:item",()=>new PropertyGroupDescription("Name").GroupNameFromItem(null!,0,invariant));
  Case("empty:item",()=>new PropertyGroupDescription("").GroupNameFromItem(new Item(),0,invariant) is Item);
  Case("xml:attribute",()=> {var xml=new XmlDocument();xml.LoadXml("<r k='v'><Name>text</Name></r>");return new PropertyGroupDescription("@k").GroupNameFromItem(xml.DocumentElement!,0,invariant);});
  Case("xml:element",()=> {var xml=new XmlDocument();xml.LoadXml("<r><Name>text</Name></r>");return new PropertyGroupDescription("Name").GroupNameFromItem(xml.DocumentElement!,0,invariant);});
  Case("converter:nullpath",()=>new PropertyGroupDescription(null!,new Converter(),StringComparison.OrdinalIgnoreCase).GroupNameFromItem("AbC",7,CultureInfo.GetCultureInfo("tr-TR")));
  Case("converter:identity",()=> { var converter=new IdentityConverter();var item=new object();var culture=CultureInfo.GetCultureInfo("ja-JP");var p=new PropertyGroupDescription(null!,converter);var result=p.GroupNameFromItem(item,-17,culture);return $"{ReferenceEquals(result,converter.Result)}|{ReferenceEquals(item,converter.Value)}|{ReferenceEquals(culture,converter.Culture)}|{converter.TargetType==typeof(object)}|{converter.Parameter}";});
  Case("converter:nullculture",()=> {var converter=new IdentityConverter();new PropertyGroupDescription(null!,converter).GroupNameFromItem(null!,int.MaxValue,null!);return $"{converter.Value==null}|{converter.Culture==null}|{converter.Parameter}";});
  Case("converter:path",()=>new PropertyGroupDescription("Name",new Converter()).GroupNameFromItem(new Item(),2,invariant));
  Case("notifications",()=> {var p=new PropertyGroupDescription();var names=new List<string?>();((INotifyPropertyChanged)p).PropertyChanged+=(_,e)=>names.Add(e.PropertyName);p.PropertyName=null!;p.PropertyName="";p.PropertyName="";p.Converter=null!;var c=new Converter();p.Converter=c;p.Converter=c;p.StringComparison=StringComparison.Ordinal;p.StringComparison=StringComparison.Ordinal;p.StringComparison=(StringComparison)123;return string.Join(",",names);});
  foreach(StringComparison comparison in Enum.GetValues<StringComparison>().Concat(new[]{(StringComparison)123})) {var c=comparison;Case("match:"+c,()=>new PropertyGroupDescription(null!,null!,c).NamesMatch("a","A"));}
  Case("match:null",()=>new PropertyGroupDescription().NamesMatch(null!,null!));
  Case("match:direction",()=> {var p=new PropertyGroupDescription();return $"{p.NamesMatch(new Direction(),"x")}|{p.NamesMatch("x",new Direction())}";});
  Case("match:mixednull",()=> {var p=new PropertyGroupDescription(null!,null!,(StringComparison)123);return $"{p.NamesMatch(null!,"x")}|{p.NamesMatch("x",null!)}|{p.NamesMatch(1,1)}";});
  Case("match:turkish",()=> {var old=CultureInfo.CurrentCulture;try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("tr-TR");return new PropertyGroupDescription(null!,null!,StringComparison.CurrentCultureIgnoreCase).NamesMatch("I","ı");}finally{CultureInfo.CurrentCulture=old;}});
  foreach(var descending in new[]{false,true}) foreach(var pair in new (object?,object?)[]{(null,null),(null,"a"),("a",null),("a","b"),("b","a"),(2,1),("a",2),(new Direction(),new Direction())}) {var p=pair;var d=descending;Case($"compare:{d}:{Show(p.Item1)}:{Show(p.Item2)}",()=>(d?PropertyGroupDescription.CompareNameDescending:PropertyGroupDescription.CompareNameAscending).Compare(new Group(p.Item1!),new Group(p.Item2!)));}
  Case("compare:nullgroup",()=>PropertyGroupDescription.CompareNameAscending.Compare(null,null));
  Case("compare:wrongtype",()=>PropertyGroupDescription.CompareNameAscending.Compare("a","b"));
  Case("compare:singletons",()=>ReferenceEquals(PropertyGroupDescription.CompareNameAscending,PropertyGroupDescription.CompareNameAscending)&&ReferenceEquals(PropertyGroupDescription.CompareNameDescending,PropertyGroupDescription.CompareNameDescending)&&!ReferenceEquals(PropertyGroupDescription.CompareNameAscending,PropertyGroupDescription.CompareNameDescending));
  foreach(var descending in new[]{false,true}) {var d=descending;Case("compare:mixed:"+d,()=> {var comparer=d?PropertyGroupDescription.CompareNameDescending:PropertyGroupDescription.CompareNameAscending;return $"{comparer.Compare(null,"a")}|{comparer.Compare("a",null)}|{comparer.Compare(new Group("a"),"b")}|{comparer.Compare("a",new Group("b"))}";});}
  Case("consumer:customsort",()=> {var p=new PropertyGroupDescription();p.CustomSort=PropertyGroupDescription.CompareNameAscending;p.GroupNames.Add("b");p.GroupNames.Add("a");return $"{p.CustomSort.Compare(new Group(p.GroupNames[0]),new Group(p.GroupNames[1]))}|{p.ShouldSerializeGroupNames()}";});
  return rows.ToArray();
 }
 static string Show(object? value)=> value==null?"<null>":value is string s?s:value is Direction?"Direction":value is Item?"Item":Convert.ToString(value,CultureInfo.InvariantCulture)??"<null>";
 public sealed class Item {public string Name=>"Alpha"; public Item? Child=>null;public string[] Items=>["zero","one"];public Dictionary<string,string> Map=>new(){{"key","mapped"}};}
 sealed class Converter:IValueConverter {public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>$"{Show(value)}|{targetType.FullName}|{parameter}|{culture.Name}";public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();}
 sealed class IdentityConverter:IValueConverter {public object Result=new object[]{"a","b"};public object? Value;public Type? TargetType;public object? Parameter;public CultureInfo? Culture;public object Convert(object value,Type targetType,object parameter,CultureInfo culture){Value=value;TargetType=targetType;Parameter=parameter;Culture=culture;return Result;}public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();}
 sealed class Direction {public override bool Equals(object? obj)=>obj is string;public override int GetHashCode()=>0;}
 sealed class Group(object name):CollectionViewGroup(name){public override bool IsBottomLevel=>true;}
}

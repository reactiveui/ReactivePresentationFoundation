using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Data;
using System.Xml;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void CanonicalCallerRetainsEveryRowAndSeparatesNativeBlockedPaths()
    {
        var expected=JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"oracle.json")))!;
        var actual=Calls.Run();
        Require(expected.Length==actual.Length,"Complete row count");
        var observations=new List<object>();
        var failed=new List<string>();
        int blocked=0;
        for(int i=0;i<expected.Length;i++)
        {
            bool nativeBlocked=expected[i].Contains("System.TypeInitializationException: -> System.DllNotFoundException:",StringComparison.Ordinal);
            if(nativeBlocked)blocked++;
            else if(expected[i]!=actual[i])failed.Add("Expected "+expected[i]+"\nActual "+actual[i]);
            observations.Add(new {scope=nativeBlocked?"Genuine native-blocked row; product path observation is separately source-guided":"Genuine public runtime oracle comparison",expected=expected[i],actual=actual[i],compared=!nativeBlocked});
        }
        File.WriteAllText(Environment.GetEnvironmentVariable("PROPERTY_GROUP_OBSERVATIONS")!,JsonSerializer.Serialize(observations,new JsonSerializerOptions{WriteIndented=true}));
        Require(blocked==16,"All sixteen blocked path rows retained");
        Require(failed.Count==0,string.Join("\n",failed));
    }

    [Test]
    public void SourceGuidedClrNestedIndexerAndXmlSupplement()
    {
        var supplement=new List<object>();
        object? Read(object? item,string path)
        {
            try
            {
                var result=new PropertyGroupDescription(path).GroupNameFromItem(item!,3,CultureInfo.InvariantCulture);
                supplement.Add(new {path,result=result is null?"<null>":ReferenceEquals(result,DependencyProperty.UnsetValue)?"DependencyProperty.UnsetValue":result is string text?text:result.GetType().FullName});
                return result;
            }
            catch(Exception e)
            {
                supplement.Add(new {path,exception=e.GetType().FullName,inner=e.InnerException?.GetType().FullName});
                throw;
            }
        }
        var item=new Item();
        Require(Equals(Read(item,"Name"),"root"),"CLR property");
        Require(Equals(Read(item,"Child.Name"),"leaf"),"Nested CLR path");
        Require(Equals(Read(item,"Items[1]"),"one"),"Array index");
        Require(Equals(Read(item,"Map[key]"),"mapped"),"Dictionary index");
        Require(Equals(Read(item,"Indexed[4]"),"index:4"),"Converted indexer");
        Require(Read(item,"NullChild")==null,"Final null value");
        Require(ReferenceEquals(Read(item,"NullChild.Name"),DependencyProperty.UnsetValue),"Intermediate null");
        Require(ReferenceEquals(Read(item,"Missing.Name"),DependencyProperty.UnsetValue),"Intermediate missing value");
        Require(Read(null,"Name")==null,"Null item");
        Require(ReferenceEquals(Read(item,"."),item),"Direct path");
        Require(ReferenceEquals(Read(item,"["),DependencyProperty.UnsetValue),"Unclosed indexer");
        Require(ReferenceEquals(Read(item,"Items[-1]"),DependencyProperty.UnsetValue),"Negative array index");
        Require(ReferenceEquals(Read(item,"Items[2]"),DependencyProperty.UnsetValue),"Upper array boundary");
        Require(ReferenceEquals(Read(item,"Items[not-an-index]"),DependencyProperty.UnsetValue),"Unconvertible index");
        Require(ReferenceEquals(Read(item,"Map[missing]"),DependencyProperty.UnsetValue),"Missing dictionary key");
        Require(ReferenceEquals(Read(item,"Failure"),DependencyProperty.UnsetValue),"Failed CLR getter");
        Require(ReferenceEquals(Read(item,"WrappedFailure"),DependencyProperty.UnsetValue),"Failed reflected invocation");
        Require(ReferenceEquals(Read(item,"EmptyInvocationFailure"),DependencyProperty.UnsetValue),"Invocation failure without inner exception");
        Require(ReferenceEquals(Read(new MethodDefault(),"[0]"),DependencyProperty.UnsetValue),"Nonproperty default member");
        Require(ReferenceEquals(Read(new PairIndexer(),"[0]"),DependencyProperty.UnsetValue),"Unsupported index arity");
        bool critical=false;try{Read(item,"CriticalFailure");}catch(TargetInvocationException e)when(e.InnerException is OutOfMemoryException){critical=true;}Require(critical,"Application critical getter exception escapes");
        var xml=new XmlDocument();xml.LoadXml("<r k='v'><Name>one<part>inner</part>two<![CDATA[ignored]]><!--ignored--></Name><empty/></r>");
        Require(Equals(Read(xml.DocumentElement,"@k"),"v"),"XML attribute XPath");
        Require(Equals(Read(xml.DocumentElement,"Name"),"onetwo"),"XML immediate text extraction");
        Require(Equals(Read(xml.DocumentElement,"Missing"),""),"Missing XML query");
        Require(Equals(Read(xml.DocumentElement,"empty"),""),"Empty XML element");
        Require(Equals(Read(xml.DocumentElement,"Name/text()"),"one"),"XML text node");
        var converter=new PathConverter();var culture=CultureInfo.GetCultureInfo("fr-FR");
        var description=new PropertyGroupDescription("Child.Name",converter);
        Require(Equals(description.GroupNameFromItem(item,17,culture),"converted"),"Converted path result");
        Require(Equals(converter.Value,"leaf")&&converter.Target==typeof(object)&&Equals(converter.Parameter,17)&&ReferenceEquals(converter.Culture,culture),"Path converter argument forwarding");
        description.PropertyName="Items[0]";Require(Equals(description.GroupNameFromItem(item,0,culture),"converted")&&Equals(converter.Value,"zero"),"Updated path");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("PROPERTY_GROUP_OBSERVATIONS"))!,"source-guided-supplement.json"),JsonSerializer.Serialize(new {scope="Separately labelled public MIT WPF v10.0.0 source-guided supplement; no genuine Microsoft native runtime equivalence claimed",rows=supplement},new JsonSerializerOptions{WriteIndented=true}));
    }

    [Test]
    public void LoadedAssembliesMatchImmutablePrelaunchPathAndMvidPins()
    {
        using var manifest=JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("PROPERTY_GROUP_MANIFEST")!));
        _=Calls.Run();
        foreach(var binding in manifest.RootElement.GetProperty("bindings").EnumerateArray())
        {
            if(binding.GetProperty("mvid").ValueKind==JsonValueKind.Null)continue;
            var assembly=System.Reflection.Assembly.LoadFrom(binding.GetProperty("runtime").GetString()!);
            Require(assembly.Location==binding.GetProperty("runtime").GetString(),"Required bound assembly runtime path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString()==binding.GetProperty("mvid").GetString(),"Required bound assembly runtime MVID");
        }
        foreach(var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic))
        {
            var binding=manifest.RootElement.GetProperty("runtimeModules").EnumerateArray().FirstOrDefault(b=>b.GetProperty("path").GetString()==assembly.Location);
            if(binding.ValueKind==JsonValueKind.Undefined)continue;
            Require(assembly.Location==binding.GetProperty("path").GetString(),"Runtime assembly path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString()==binding.GetProperty("mvid").GetString(),"Runtime assembly MVID");
        }
        foreach(var assembly in new[]{typeof(PropertyGroupDescription).Assembly,typeof(GroupDescription).Assembly,typeof(DependencyProperty).Assembly,typeof(Calls).Assembly})
            Require(manifest.RootElement.GetProperty("bindings").EnumerateArray().Any(b=>b.GetProperty("runtime").GetString()==assembly.Location),"Required loaded assembly has an independent pin");
    }

    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    public sealed class Item
    {
        public string Name=>"root";
        public Leaf Child=>new();
        public Leaf? NullChild=>null;
        public string[] Items=>["zero","one"];
        public Dictionary<string,string> Map=>new(){{"key","mapped"}};
        public Indexer Indexed=>new();
        public object Failure=>throw new InvalidOperationException("source-guided getter failure");
        public object WrappedFailure=>throw new TargetInvocationException(new InvalidOperationException());
        public object EmptyInvocationFailure=>throw new TargetInvocationException(null);
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage","CA2201",Justification="An explicitly thrown critical exception verifies the source-guided property accessor propagation boundary.")]
        public object CriticalFailure=>throw new OutOfMemoryException("Explicit test exception");
    }
    public sealed class Leaf{public string Name=>"leaf";}
    public sealed class Indexer{public string this[int index]=>"index:"+index;}
    [DefaultMember(nameof(Method))]
    public sealed class MethodDefault{public void Method(){}}
    public sealed class PairIndexer{public string this[int a,int b]=>"pair";}
    private sealed class PathConverter:IValueConverter
    {
        public object? Value;public Type? Target;public object? Parameter;public CultureInfo? Culture;
        public object Convert(object value,Type targetType,object parameter,CultureInfo culture){Value=value;Target=targetType;Parameter=parameter;Culture=culture;return "converted";}
        public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>throw new NotSupportedException();
    }
}

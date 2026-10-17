using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;

[ContentProperty(nameof(Content))]
public class MarkupOwner
{
    public object? Value { get; set; }
    public object? Other { get; set; }
    public object? Content { get; set; }
    public List<object> Children { get; } = new();
}
public class SampleExtension : MarkupExtension
{
    public SampleExtension() { }
    public SampleExtension(string text) { Text=text; }
    [ConstructorArgument("text")] public string? Text { get; set; }
    public object? Extra { get; set; }
    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}
public static class AttachedOwner
{
    public static object? GetTag(object target) => null;
    public static void SetTag(object target,object? value) { }
}
public static class XamlXmlMarkupReferenceCalls
{
    public static string Run()
    {
        var rows=new List<object>();
        foreach(var target in new[]{"Value","Content","Items","Attached","AfterValue","AfterContent"})
        foreach(var extension in new[]{"Null","Reference","CustomEmpty","CustomNamed","CustomPositional"})
            Add(rows,$"canonical/{target}/{extension}",s=> { s.Begin(target); s.Extension(extension,"alpha"); s.Finish(target); });
        foreach(var prefix in new[]{"none","default","prefixed","queued"})
            Add(rows,"namespace/"+prefix,s=> { s.Begin("Value",prefix!="none"); if(prefix=="default")s.W.WriteNamespace(new NamespaceDeclaration(s.FixtureNamespace,"")); if(prefix=="prefixed"||prefix=="queued")s.W.WriteNamespace(new NamespaceDeclaration(s.FixtureNamespace,"me")); s.Extension("CustomNamed","alpha"); s.Finish("Value"); });
        foreach(var value in new[]{"", "alpha", "a,b", "{alpha}", "a=b", "a'b", "a\"b", "a\\b", " alpha", "alpha ", "a b", "a\tb", "a\nb", "{}literal"})
        foreach(var kind in new[]{"CustomNamed","CustomPositional","Reference"})
            Add(rows,$"sensitive/{kind}/{JsonSerializer.Serialize(value)}",s=> {s.Begin("Value"); s.Extension(kind,value); s.Finish("Value");});
        foreach(var value in new[]{"{", "{x:Null}", "{}abc", "normal", ""})
            Add(rows,"literal/"+JsonSerializer.Serialize(value),s=> {s.Begin("Value");s.W.WriteValue(value);s.Finish("Value");});
        foreach(var edge in new[]{"directive","attached","namespace","null-value","object-value","buffer-then-object","buffer-then-directive","nested-pending","getobject-pending","namespace-pending","null-then-namespace","null-then-object","double-null"})
            Add(rows,"fallback/"+edge,s=>s.Edge(edge));
        return JsonSerializer.Serialize(rows);
    }
    static object Error(Exception e) => new {Type=e.GetType().FullName,Message=e.Message,HResult=e.HResult,ParamName=(e as ArgumentException)?.ParamName,Inner=e.InnerException==null?null:Error(e.InnerException),Stack=e.StackTrace};
    static void Add(List<object> rows,string id,Action<Session> action)
    {
        var s=new Session(); object? error=null;
        try {action(s);s.W.Flush();s.Xml.Flush();} catch(Exception e) {error=Error(e);}
        // Never retry, dispose, or normalize a failed writer: preserve its first public observation.
        rows.Add(new{id,result=s.Text.ToString(),error});
    }
    sealed class Session
    {
        public readonly StringWriter Text=new(CultureInfo.InvariantCulture);
        public readonly XamlSchemaContext Schema=new();
        public readonly XmlWriter Xml;
        public readonly XamlXmlWriter W;
        public string FixtureNamespace => "clr-namespace:;assembly="+typeof(MarkupOwner).Assembly.GetName().Name;
        XamlType T(Type t)=>Schema.GetXamlType(t);
        XamlMember M(Type t,string name)=>T(t).GetMember(name);
        public Session() {Xml=XmlWriter.Create(Text,new XmlWriterSettings{OmitXmlDeclaration=true,Indent=false,ConformanceLevel=ConformanceLevel.Fragment}); W=new XamlXmlWriter(Xml,Schema);}
        public void Begin(string target,bool bindFixture=true)
        {
            W.WriteNamespace(new NamespaceDeclaration(XamlLanguage.Xaml2006Namespace,"x"));
            if(bindFixture)W.WriteNamespace(new NamespaceDeclaration(FixtureNamespace,"p"));
            W.WriteStartObject(T(typeof(MarkupOwner)));
            if(target=="AfterValue"||target=="AfterContent") {W.WriteStartMember(M(typeof(MarkupOwner),target=="AfterValue"?"Other":"Content"));W.WriteValue("preceding");W.WriteEndMember();}
            if(target=="Items") {W.WriteStartMember(M(typeof(MarkupOwner),"Children"));W.WriteGetObject();W.WriteStartMember(XamlLanguage.Items);}
            else W.WriteStartMember(target=="Attached"?T(typeof(AttachedOwner)).GetAttachableMember("Tag"):M(typeof(MarkupOwner),target=="Content"?"Content":"Value"));
        }
        public void Finish(string target) {W.WriteEndMember();if(target=="Items"){W.WriteEndObject();W.WriteEndMember();}W.WriteEndObject();}
        public void Extension(string kind,string text)
        {
            var type=kind=="Null"?XamlLanguage.Null:kind=="Reference"?XamlLanguage.Reference:T(typeof(SampleExtension));
            W.WriteStartObject(type);
            if(kind=="Reference"||kind=="CustomPositional") {W.WriteStartMember(XamlLanguage.PositionalParameters);W.WriteValue(text);W.WriteEndMember();}
            if(kind=="CustomNamed") {W.WriteStartMember(M(typeof(SampleExtension),"Text"));W.WriteValue(text);W.WriteEndMember();}
            W.WriteEndObject();
        }
        public void Edge(string edge)
        {
            Begin("Value");
            if(edge.StartsWith("null-then")||edge=="double-null") {Extension("Null","");if(edge=="null-then-namespace")W.WriteNamespace(new NamespaceDeclaration("urn:after","a"));else Extension(edge=="double-null"?"Null":"CustomEmpty","");Finish("Value");return;}
            W.WriteStartObject(T(typeof(SampleExtension)));
            if(edge.StartsWith("buffer-then")) {W.WriteStartMember(M(typeof(SampleExtension),"Text"));W.WriteValue("buffered");W.WriteEndMember();}
            if(edge=="namespace"||edge=="namespace-pending")W.WriteNamespace(new NamespaceDeclaration("urn:inner","i"));
            W.WriteStartMember(edge=="directive"||edge=="buffer-then-directive"?XamlLanguage.Key:edge=="attached"?T(typeof(AttachedOwner)).GetAttachableMember("Tag"):M(typeof(SampleExtension),"Extra"));
            if(edge=="null-value")W.WriteValue(null);
            else if(edge=="getobject-pending") {W.WriteGetObject();W.WriteEndObject();}
            else if(edge=="object-value"||edge=="buffer-then-object"||edge=="nested-pending") {W.WriteStartObject(T(typeof(MarkupOwner)));W.WriteEndObject();}
            else W.WriteValue("edge");
            W.WriteEndMember();W.WriteEndObject();Finish("Value");
        }
    }
}

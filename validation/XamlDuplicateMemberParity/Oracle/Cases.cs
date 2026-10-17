using System.Collections;
using System.Globalization;
using System.Runtime.Serialization;
using System.Text.Json.Nodes;
using System.Xaml;
#pragma warning disable SYSLIB0050, SYSLIB0051
namespace XamlDuplicateMemberParityV196;
public sealed class Fixture { public string? Value { get; set; } }
public sealed class DerivedDuplicate : XamlDuplicateMemberException
{
    public DerivedDuplicate(string? message) : base(message!) { }
    public DerivedDuplicate(SerializationInfo? info) : base(info!, default) { }
    public void Coordinates(int line, int offset) { LineNumber = line; LinePosition = offset; }
}
public static partial class Program
{
    static object? Error(Exception? e) => e is null ? null : new { Type=e.GetType().FullName,e.Message,e.HResult,ParamName=(e as ArgumentException)?.ParamName,Inner=Error(e.InnerException) };
    static object? Member(XamlMember? m) => m is null ? null : new {m.Name,Text=m.ToString(),m.IsUnknown,m.IsDirective,DeclaringType=m.DeclaringType?.Name};
    static object? XType(XamlType? t) => t is null ? null : new {t.Name,Text=t.ToString(),t.IsUnknown,UnderlyingType=t.UnderlyingType?.FullName};
    static object State(XamlDuplicateMemberException e, XamlMember? member=null, XamlType? type=null) => new {Type=e.GetType().FullName,e.Message,e.HResult,e.LineNumber,e.LinePosition,Inner=Error(e.InnerException),DuplicateMember=Member(e.DuplicateMember),ParentType=XType(e.ParentType),MemberSame=ReferenceEquals(e.DuplicateMember,member),TypeSame=ReferenceEquals(e.ParentType,type)};
    static SerializationInfo Info() => new(typeof(XamlDuplicateMemberException),new FormatterConverter());
    static object? Value(object? value) => value switch { null=>null,XamlMember m=>Member(m),XamlType t=>XType(t),Exception e=>Error(e),IDictionary d=>new {Type=value.GetType().FullName,Count=d.Count},_=>value.ToString() };
    static object Entries(SerializationInfo info) { var values=new List<object>();var en=info.GetEnumerator();while(en.MoveNext()) values.Add(new {en.Name,Type=en.ObjectType.FullName,Value=Value(en.Value)});return values; }
    static SerializationInfo RoundInfo(string? omitted=null, string? replace=null, object? value=null, Type? valueType=null)
    {
        var source=Info();new XamlDuplicateMemberException("roundtrip").GetObjectData(source,default);var target=Info();var en=source.GetEnumerator();while(en.MoveNext()) {if(en.Name==omitted)continue;if(en.Name==replace)target.AddValue(en.Name,value,valueType!);else target.AddValue(en.Name,en.Value,en.ObjectType);}return target;
    }
    static void Collect(string output)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;CultureInfo.CurrentUICulture=CultureInfo.InvariantCulture;
        var schema=new XamlSchemaContext();var type=schema.GetXamlType(typeof(Fixture));var member=type.GetMember(nameof(Fixture.Value));var unknownType=new XamlType("urn:duplicate","UnknownType",null,schema);var unknownMember=new XamlMember("UnknownMember",unknownType,false);
        var inner=new InvalidOperationException("inner cause",new ArgumentException("nested cause","nested"));
        var rows=new List<object>();
        void Add(string id,Func<object?> action) {try{rows.Add(new {Id=id,Result=action(),Error=(object?)null});}catch(Exception e){rows.Add(new {Id=id,Result=(object?)null,Error=Error(e)});}}
        void Ctor(string id,Func<XamlDuplicateMemberException> make,XamlMember? m=null,XamlType? t=null) => Add(id,()=>State(make(),m,t));
        void Serialize(string id,XamlDuplicateMemberException e,string? prefill=null) => Add(id,()=>{var info=Info();if(prefill is not null)info.AddValue(prefill,"prior");object? error=null;try{e.GetObjectData(info,default);}catch(Exception x){error=Error(x);}return new {Exception=State(e),Error=error,Entries=Entries(info)};});
        Ctor("ctor.default",()=>new());
        Ctor("ctor.message.null",()=>new((string)null!));
        Ctor("ctor.message.empty",()=>new(""));
        Ctor("ctor.message.text",()=>new("duplicate"));
        Ctor("ctor.message.unicode",()=>new("重複\n'value'"));
        Ctor("ctor.inner.null-null",()=>new((string)null!,null!));
        Ctor("ctor.inner.empty",()=>new("",inner));
        Ctor("ctor.inner.text",()=>new("outer",inner));
        Ctor("ctor.member.both-null",()=>new((XamlMember)null!,null!));
        Ctor("ctor.member.member-null",()=>new((XamlMember)null!,type),null,type);
        Ctor("ctor.member.type-null",()=>new(member,null!),member);
        Ctor("ctor.member.known",()=>new(member,type),member,type);
        Ctor("ctor.member.unknown",()=>new(unknownMember,unknownType),unknownMember,unknownType);
        Ctor("ctor.member.directive",()=>new(XamlLanguage.Name,type),XamlLanguage.Name,type);
        Ctor("ctor.member.mismatched-type",()=>new(member,XamlLanguage.String),member,XamlLanguage.String);
        Add("setter.default-to-values",()=>{var e=new XamlDuplicateMemberException();e.DuplicateMember=member;e.ParentType=type;return State(e,member,type);});
        Add("setter.values-to-null",()=>{var e=new XamlDuplicateMemberException(member,type);e.DuplicateMember=null!;e.ParentType=null!;return State(e);});
        Add("setter.replace-member",()=>{var e=new XamlDuplicateMemberException(member,type);e.DuplicateMember=unknownMember;return State(e,unknownMember,type);});
        Add("setter.replace-type",()=>{var e=new XamlDuplicateMemberException(member,type);e.ParentType=unknownType;return State(e,member,unknownType);});
        Add("setter.independence",()=>{var a=new XamlDuplicateMemberException(member,type);var b=new XamlDuplicateMemberException(member,type);a.DuplicateMember=unknownMember;a.ParentType=unknownType;return new{A=State(a,unknownMember,unknownType),B=State(b,member,type)};});
        foreach(var (line,offset) in new[]{(0,0),(1,0),(1,2),(0,2),(-1,-2)}) Add($"coordinates.{line}.{offset}",()=>{var e=new DerivedDuplicate("line message");e.Coordinates(line,offset);return State(e);});
        Serialize("serialize.default",new());
        Serialize("serialize.message-null",new((string)null!));
        Serialize("serialize.member-known",new(member,type));
        Serialize("serialize.member-null",new((XamlMember)null!,null!));
        Serialize("serialize.inner",new("outer",inner));
        var coordinates=new DerivedDuplicate("coordinate message");coordinates.Coordinates(3,5);Serialize("serialize.coordinates",coordinates);
        foreach(var key in new[]{"DuplicateMember","ParentType","Line","Offset","ClassName"}) Serialize("serialize.collision."+key,new(member,type),key);
        Add("serialize.info-null",()=>{new XamlDuplicateMemberException().GetObjectData(null!,default);return "returned";});
        Ctor("deserialize.info-null",()=>new DerivedDuplicate((SerializationInfo)null!));
        Ctor("deserialize.empty",()=>new DerivedDuplicate(Info()));
        Ctor("deserialize.roundtrip-null",()=>new DerivedDuplicate(RoundInfo()));
        Ctor("deserialize.omit-member",()=>new DerivedDuplicate(RoundInfo(omitted:"DuplicateMember")));
        Ctor("deserialize.omit-type",()=>new DerivedDuplicate(RoundInfo(omitted:"ParentType")));
        Ctor("deserialize.member-wrong-type",()=>new DerivedDuplicate(RoundInfo(replace:"DuplicateMember",value:"wrong",valueType:typeof(string))));
        Ctor("deserialize.type-wrong-type",()=>new DerivedDuplicate(RoundInfo(replace:"ParentType",value:42,valueType:typeof(int))));
        Ctor("deserialize.valid-identities",()=>{var info=RoundInfo(replace:"DuplicateMember",value:member,valueType:typeof(XamlMember));var copy=Info();var en=info.GetEnumerator();while(en.MoveNext()){if(en.Name=="ParentType")copy.AddValue(en.Name,type,typeof(XamlType));else copy.AddValue(en.Name,en.Value,en.ObjectType);}return new DerivedDuplicate(copy);},member,type);
        Save(output,new {Schema="XamlDuplicateMemberParity.PublicObservation.v1",Culture=CultureInfo.CurrentCulture.Name,Runtime=Identity(typeof(XamlDuplicateMemberException).Assembly),NativeBlocks=0,Rows=rows});
    }
}

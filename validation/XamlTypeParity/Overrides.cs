using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.XamlTypeParity;

public static partial class TypeParityCases
{
    private static void Overrides(Dictionary<string,object> rows,XamlSchemaContext context)
    {
        var unknown=new UnknownOnlyType(context);rows["unknown.bypass.underlying"]=Safe(()=>new{unknown.IsUnknown,unknown.IsAmbient,content=unknown.ContentProperty?.Name,baseType=unknown.BaseType?.Name,underlyingCalls=unknown.UnderlyingCalls});
        var reads=new Dictionary<string,Func<XamlType,object>>{
            ["underlying"]=t=>t.UnderlyingType?.FullName,["unknown"]=t=>t.IsUnknown,["base"]=t=>t.BaseType?.Name,
            ["requires"]=t=>t.ConstructionRequiresArguments,["ambient"]=t=>t.IsAmbient,["constructible"]=t=>t.IsConstructible,["markup"]=t=>t.IsMarkupExtension,["scope"]=t=>t.IsNameScope,["nullable"]=t=>t.IsNullable,["public"]=t=>t.IsPublic,["usable"]=t=>t.IsUsableDuringInitialization,["whitespace"]=t=>t.IsWhitespaceSignificantCollection,["xml"]=t=>t.IsXData,["trim"]=t=>t.TrimSurroundingWhitespace,["collection"]=t=>t.IsCollection,
            ["item"]=t=>t.ItemType?.Name,["key"]=t=>t.KeyType?.Name,["return"]=t=>t.MarkupExtensionReturnType?.Name,["content"]=t=>t.ContentProperty?.Name,["converter"]=t=>t.TypeConverter?.Name,["serializer"]=t=>t.ValueSerializer?.Name,["loader"]=t=>t.DeferringLoader?.Name,["invoker"]=t=>ReferenceEquals(t.Invoker,XamlTypeInvoker.UnknownInvoker),
            ["wrappers"]=t=>t.ContentWrappers?.Select(x=>x.Name).ToArray(),["allowed"]=t=>t.AllowedContentTypes?.Select(x=>x.Name).ToArray(),
            ["member"]=t=>t.GetMember("Text")?.Name,["attachable"]=t=>t.GetAttachableMember("Attached")?.Name,["all"]=t=>t.GetAllMembers().Select(x=>x.Name).Order().ToArray(),["allAttachable"]=t=>t.GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray(),["positional"]=t=>t.GetPositionalParameters(1)?.Select(x=>x.Name).ToArray(),["alias"]=t=>t.GetAliasedProperty(XamlLanguage.Name)?.Name,
            ["markupHandler"]=t=>t.Invoker.SetMarkupExtensionHandler?.Method.Name,["converterHandler"]=t=>t.Invoker.SetTypeConverterHandler?.Method.Name
        };
        foreach(var (name,read) in reads)
        {
            foreach(var value in new[]{false,true})
            {
                var t=new OverrideType(context,value,name=="key"?XamlCollectionKind.Dictionary:XamlCollectionKind.Collection);
                var first=Safe(()=>read(t));var second=Safe(()=>read(t));rows[$"override.{name}.{value}"]=new{first,second,calls=t.Calls};
            }
            var retry=new OverrideType(context,true,name=="key"?XamlCollectionKind.Dictionary:XamlCollectionKind.Collection){ThrowKey=name};
            rows["retry."+name]=new{first=Safe(()=>read(retry)),second=Safe(()=>read(retry)),third=Safe(()=>read(retry)),calls=retry.Calls};
        }
        rows["members.context.identity"]=Safe(()=>{var a=new XamlType(typeof(TypeFixture),context);var b=new XamlType(typeof(TypeFixture),context);var aa=new XamlType(typeof(AttachedFixture),context);var bb=new XamlType(typeof(AttachedFixture),context);return new[]{ReferenceEquals(a.GetMember("Text"),b.GetMember("Text")),ReferenceEquals(a.GetMember("Changed"),b.GetMember("Changed")),ReferenceEquals(aa.GetAttachableMember("Text"),bb.GetAttachableMember("Text")),ReferenceEquals(aa.GetAttachableMember("Changed"),bb.GetAttachableMember("Changed"))};});
        rows["format.custom"]=Safe(()=>{var t=new OverrideType(context,true,XamlCollectionKind.None);var before=t.ToString();_=t.UnderlyingType;return new {before,after=t.ToString()};});
        rows["members.miss.then.all"]=Safe(()=>{var t=new OverrideType(context,true,XamlCollectionKind.None);_=t.GetMember("Missing");var all=t.GetAllMembers();_=t.GetMember("Text");_=t.GetMember("NotInAll");return new {all=all.Select(x=>x.Name).ToArray(),t.Calls};});
        rows["members.all.then.get"]=Safe(()=>{var t=new OverrideType(context,true,XamlCollectionKind.None);_=t.GetAllMembers();_=t.GetMember("Text");_=t.GetMember("Missing");return t.Calls;});
        rows["attachable.all.then.get"]=Safe(()=>{var t=new OverrideType(context,true,XamlCollectionKind.None);_=t.GetAllAttachableMembers();_=t.GetAttachableMember("Text");_=t.GetAttachableMember("Missing");return t.Calls;});
    }
    private sealed class UnknownOnlyType:XamlType {public int UnderlyingCalls;public UnknownOnlyType(XamlSchemaContext c):base("Unknown",null,c){}protected override bool LookupIsUnknown()=>true;protected override Type LookupUnderlyingType(){UnderlyingCalls++;throw new InvalidOperationException();}}
    private sealed class OverrideType:XamlType
    {
        private readonly bool _value;private readonly XamlCollectionKind _kind;private readonly XamlMember _member;
        public string ThrowKey;public Dictionary<string,int> Calls=new();
        public OverrideType(XamlSchemaContext context,bool value,XamlCollectionKind kind):base("Override",null,context){_value=value;_kind=kind;_member=new XamlMember(typeof(TypeFixture).GetProperty(nameof(TypeFixture.Text)),context);}
        private void Hit(string name){Calls[name]=Calls.GetValueOrDefault(name)+1;if(ThrowKey==name){ThrowKey=null;throw new InvalidOperationException();}}
        protected override Type LookupUnderlyingType(){Hit("underlying");return _value?typeof(TypeFixture):null;}
        protected override bool LookupIsUnknown(){Hit("unknown");return false;}
        protected override XamlType LookupBaseType(){Hit("base");return _value?XamlLanguage.Object:null;}
        protected override bool LookupConstructionRequiresArguments(){Hit("requires");return _value;}
        protected override bool LookupIsAmbient(){Hit("ambient");return _value;}
        protected override bool LookupIsConstructible(){Hit("constructible");return _value;}
        protected override bool LookupIsMarkupExtension(){Hit("markup");return _value;}
        protected override bool LookupIsNameScope(){Hit("scope");return _value;}
        protected override bool LookupIsNullable(){Hit("nullable");return _value;}
        protected override bool LookupIsPublic(){Hit("public");return _value;}
        protected override bool LookupUsableDuringInitialization(){Hit("usable");return _value;}
        protected override bool LookupIsWhitespaceSignificantCollection(){Hit("whitespace");return _value;}
        protected override bool LookupIsXData(){Hit("xml");return _value;}
        protected override bool LookupTrimSurroundingWhitespace(){Hit("trim");return _value;}
        protected override XamlCollectionKind LookupCollectionKind(){Hit("collection");return _kind;}
        protected override XamlType LookupItemType(){Hit("item");return _value?XamlLanguage.String:null;}
        protected override XamlType LookupKeyType(){Hit("key");return _value?XamlLanguage.String:null;}
        protected override XamlType LookupMarkupExtensionReturnType(){Hit("return");return _value?XamlLanguage.String:null;}
        protected override XamlMember LookupContentProperty(){Hit("content");return _value?_member:null;}
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter(){Hit("converter");return _value?new XamlValueConverter<TypeConverter>(typeof(ProbeConverter),null):null;}
        protected override XamlValueConverter<ValueSerializer> LookupValueSerializer(){Hit("serializer");return _value?new XamlValueConverter<ValueSerializer>(typeof(ProbeSerializer),null):null;}
        protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader(){Hit("loader");return _value?new XamlValueConverter<XamlDeferringLoader>(typeof(ProbeLoader),null):null;}
        protected override XamlTypeInvoker LookupInvoker(){Hit("invoker");return _value?new XamlTypeInvoker(this):null;}
        protected override IList<XamlType> LookupContentWrappers(){Hit("wrappers");return _value?new[]{XamlLanguage.String}:null;}
        protected override IList<XamlType> LookupAllowedContentTypes(){Hit("allowed");return _value?new[]{XamlLanguage.String}:null;}
        protected override XamlMember LookupMember(string name,bool skipReadOnlyCheck){Hit("member");return _value?_member:null;}
        protected override XamlMember LookupAttachableMember(string name){Hit("attachable");return _value?_member:null;}
        protected override IEnumerable<XamlMember> LookupAllMembers(){Hit("all");return _value?new[]{_member}:null;}
        protected override IEnumerable<XamlMember> LookupAllAttachableMembers(){Hit("allAttachable");return _value?new[]{_member}:null;}
        protected override IList<XamlType> LookupPositionalParameters(int parameterCount){Hit("positional");return _value?new[]{XamlLanguage.String}:null;}
        protected override XamlMember LookupAliasedProperty(XamlDirective directive){Hit("alias");return _value?_member:null;}
        protected override EventHandler<XamlSetMarkupExtensionEventArgs> LookupSetMarkupExtensionHandler(){Hit("markupHandler");return _value?AttributedFixture.SetMarkup:null;}
        protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler(){Hit("converterHandler");return _value?AttributedFixture.SetConverter:null;}
    }
}

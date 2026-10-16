using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.Xaml.InvocationParity;

public static class InvocationParityCases
{
    public static Dictionary<string, object> Run()
    {
        var result = new Dictionary<string, object>();
        var context = new XamlSchemaContext();
        void Record(string key, Func<object> action)
        {
            try { result.Add(key, action()); }
            catch (Exception error) { result.Add(key, new { error = error.GetType().FullName, param = (error as ArgumentException)?.ParamName, inner = error.InnerException?.GetType().FullName }); }
        }
        XamlType Type(Type type) => context.GetXamlType(type);
        XamlMember Member(string name) => Type(typeof(Subject)).GetMember(name);
        object Method(MethodInfo method) => method == null ? null : new { method.Name, declaring = TypeName(method.DeclaringType), args = method.GetParameters().Select(p => TypeName(p.ParameterType)).ToArray() };
        Record("enum", () => new object[] { Enum.GetUnderlyingType(typeof(XamlCollectionKind)).FullName, (int)AllowedMemberLocations.Any, (byte)XamlCollectionKind.Array, (int)ShouldSerializeResult.False });
        Record("member.ctor.null", () => new XamlMemberInvoker(null));
        Record("type.ctor.null", () => new XamlTypeInvoker(null));
        var unknownMember = XamlMemberInvoker.UnknownInvoker;
        var unknownType = XamlTypeInvoker.UnknownInvoker;
        Record("unknown.singletons", () => new[] { ReferenceEquals(unknownMember, XamlMemberInvoker.UnknownInvoker), ReferenceEquals(unknownType, XamlTypeInvoker.UnknownInvoker) });
        Record("unknown.member.accessors", () => new object[] { Method(unknownMember.UnderlyingGetter), Method(unknownMember.UnderlyingSetter), unknownMember.ShouldSerializeValue(null).ToString() });
        Record("unknown.member.get.null", () => unknownMember.GetValue(null));
        Record("unknown.member.get", () => unknownMember.GetValue(new object()));
        Record("unknown.member.set.null", () => { unknownMember.SetValue(null, null); return true; });
        Record("unknown.member.set", () => { unknownMember.SetValue(new object(), null); return true; });
        Record("unknown.type.create", () => unknownType.CreateInstance(null));
        Record("unknown.type.addmethod.null", () => Method(unknownType.GetAddMethod(null)));
        Record("unknown.type.addmethod", () => Method(unknownType.GetAddMethod(XamlLanguage.Object)));
        Record("unknown.type.enumerator", () => Method(unknownType.GetEnumeratorMethod()));
        Record("unknown.type.handlers", () => new[] { unknownType.SetMarkupExtensionHandler == null, unknownType.SetTypeConverterHandler == null });
        Record("unknown.type.list", () => { var list = new ArrayList(); unknownType.AddToCollection(list, 7); return list[0]; });
        Record("unknown.type.dictionary", () => { var list = new Hashtable(); unknownType.AddToDictionary(list, "a", 7); return list["a"]; });
        Record("unknown.type.items", () => Items(unknownType.GetItems(new[] { 1, 2 })));
        Record("unknown.type.add.null", () => { unknownType.AddToCollection(null, null); return true; });
        Record("unknown.type.dict.null", () => { unknownType.AddToDictionary(null, null, null); return true; });
        Record("unknown.type.items.null", () => unknownType.GetItems(null));
        Record("unknown.type.add.object", () => { unknownType.AddToCollection(new object(), null); return true; });
        Record("unknown.type.dict.object", () => { unknownType.AddToDictionary(new object(), null, null); return true; });
        Record("unknown.type.items.object", () => unknownType.GetItems(new object()));
        var subject = new Subject();
        Record("member.scalar", () => { var inv = Member("Number").Invoker; inv.SetValue(subject, 12); return new object[] { inv.GetValue(subject), Method(inv.UnderlyingGetter), Method(inv.UnderlyingSetter), inv.ShouldSerializeValue(subject).ToString(), inv.ShouldSerializeValue(subject).ToString() }; });
        Record("member.false", () => Member("False").Invoker.ShouldSerializeValue(subject).ToString());
        Record("member.default", () => Member("Plain").Invoker.ShouldSerializeValue(subject).ToString());
        Record("member.staticserialize", () => Member("Static").Invoker.ShouldSerializeValue(null).ToString());
        Record("member.serialize.null", () => Member("Number").Invoker.ShouldSerializeValue(null));
        Record("member.serialize.badreturn", () => Member("Bad").Invoker.ShouldSerializeValue(subject));
        Record("member.serialize.throw", () => Member("Throwing").Invoker.ShouldSerializeValue(subject));
        Record("member.readonly", () => { new XamlMember(typeof(Subject).GetProperty("ReadOnly"), context).Invoker.SetValue(subject, 5); return true; });
        Record("member.writeonly", () => Member("WriteOnly").Invoker.GetValue(subject));
        Record("member.get.null", () => Member("Number").Invoker.GetValue(null));
        Record("member.set.null", () => { Member("Number").Invoker.SetValue(null, 4); return true; });
        Record("member.get.badinstance", () => Member("Number").Invoker.GetValue(new object()));
        Record("member.set.badvalue", () => { Member("Number").Invoker.SetValue(subject, "x"); return true; });
        Record("member.get.throw", () => Member("Throwing").Invoker.GetValue(subject));
        Record("member.set.throw", () => { Member("Throwing").Invoker.SetValue(subject, 4); return true; });
        Record("member.event", () => { var fired = 0; EventHandler handler = (_, _) => fired++; Member("Changed").Invoker.SetValue(subject, handler); subject.Raise(); return fired; });
        Record("member.event.get", () => Member("Changed").Invoker.GetValue(subject));
        var attached = new XamlMember("Attached", typeof(Attach).GetMethod("GetAttached"), typeof(Attach).GetMethod("SetAttached"), context);
        Record("member.attached", () => { attached.Invoker.SetValue(subject, 22); return new object[] { attached.Invoker.GetValue(subject), attached.Invoker.ShouldSerializeValue(subject).ToString() }; });
        Record("member.directive.null", () => XamlLanguage.Name.Invoker.GetValue(null));
        Record("member.directive.set.null", () => { XamlLanguage.Name.Invoker.SetValue(null, null); return true; });
        Record("member.directive.serialize", () => XamlLanguage.Name.Invoker.ShouldSerializeValue(null).ToString());
        Record("member.customgetter", () => { var member = new OverrideMember(context, false); var inv = member.Invoker; var values = new object[] { inv.GetValue(subject), inv.GetValue(subject), Method(inv.UnderlyingSetter) }; return new object[] { values, member.GetterCalls, member.SetterCalls }; });
        Record("member.nullgetter", () => { var member = new OverrideMember(context, true); var inv = member.Invoker; _ = inv.UnderlyingGetter; _ = inv.UnderlyingGetter; _ = inv.UnderlyingSetter; _ = inv.UnderlyingSetter; return new[] { member.GetterCalls, member.SetterCalls }; });
        foreach (var test in new[] { typeof(Subject), typeof(int), typeof(ArgumentCtor), typeof(NoDefault), typeof(ThrowCtor), typeof(PrivateSubject), typeof(AbstractSubject), typeof(string), typeof(NoPublicCtor) })
        {
            var fixture = test;
            Record("create." + fixture.Name, () => Type(fixture).Invoker.CreateInstance(fixture == typeof(ArgumentCtor) ? new object[] { 9 } : null)?.GetType().FullName);
        }
        Record("create.emptyargs", () => ((Subject)Type(typeof(Subject)).Invoker.CreateInstance(Array.Empty<object>())).Number);
        Record("create.mismatch", () => Type(typeof(ArgumentCtor)).Invoker.CreateInstance(new object[] { "bad" }));
        Record("type.scalar.add", () => { Type(typeof(Subject)).Invoker.AddToCollection(new Subject(), null); return true; });
        Record("type.scalar.dict", () => { Type(typeof(Subject)).Invoker.AddToDictionary(new Subject(), null, null); return true; });
        Record("type.scalar.items", () => Type(typeof(Subject)).Invoker.GetItems(new Subject()));
        Record("type.scalar.addmethod", () => Method(Type(typeof(Subject)).Invoker.GetAddMethod(XamlLanguage.String)));
        Record("collection.generic", () => { var collection = new GenericCollection(); var inv = Type(typeof(GenericCollection)).Invoker; inv.AddToCollection(collection, "a"); inv.AddToCollection(collection, null); return new object[] { collection.Values.ToArray(), Method(inv.GetAddMethod(Type(typeof(string)))), Method(inv.GetEnumeratorMethod()), Items(inv.GetItems(collection)) }; });
        Record("collection.duck", () => { var collection = new DuckCollection(); var inv = Type(typeof(DuckCollection)).Invoker; inv.AddToCollection(collection, "a"); return new object[] { collection.Values.ToArray(), Method(inv.GetEnumeratorMethod()), Items(inv.GetItems(collection)) }; });
        Record("collection.multi", () => { var collection = new MultiCollection(); var inv = Type(typeof(MultiCollection)).Invoker; inv.AddToCollection(collection, "a"); inv.AddToCollection(collection, 4); return new object[] { collection.Values.ToArray(), Method(inv.GetAddMethod(Type(typeof(int)))), Method(inv.GetAddMethod(Type(typeof(double)))), Method(inv.GetAddMethod(Type(typeof(string)))) }; });
        Record("dictionary.generic", () => { var dictionary = new GenericDictionary(); var inv = Type(typeof(GenericDictionary)).Invoker; inv.AddToDictionary(dictionary, "a", "b"); return new object[] { dictionary["a"], Method(inv.GetAddMethod(Type(typeof(string)))), Items(inv.GetItems(dictionary)) }; });
        Record("converter.allnull", () => new XamlValueConverter<TypeConverter>(null, null));
        foreach (var fixture in new[] { typeof(StringConverter), typeof(object), typeof(EnumConverter), typeof(NoDefaultConverter), typeof(ThrowConverter) })
        {
            var converterType = fixture;
            Record("converter." + fixture.Name, () => new XamlValueConverter<TypeConverter>(converterType, Type(typeof(DayOfWeek))).ConverterInstance?.GetType().FullName);
        }
        Record("converter.enum.notenum", () => new XamlValueConverter<TypeConverter>(typeof(EnumConverter), XamlLanguage.String).ConverterInstance);
        Record("converter.enum.nulltarget", () => new XamlValueConverter<TypeConverter>(typeof(EnumConverter), null).ConverterInstance);
        Record("converter.targetonly", () => { var value = new XamlValueConverter<TypeConverter>(null, XamlLanguage.String); return new object[] { value.Name, value.ToString(), value.ConverterInstance, value.ConverterType, value.TargetType.Name }; });
        Record("converter.typeonly", () => new XamlValueConverter<TypeConverter>(typeof(StringConverter), null).Name);
        Record("converter.nameonly", () => { var value = new XamlValueConverter<TypeConverter>(null, null, "custom"); _ = value.GetHashCode(); return new object[] { value.Name, value.ConverterInstance }; });
        Record("converter.names", () => new object[] { new XamlValueConverter<TypeConverter>(typeof(StringConverter), XamlLanguage.String).Name, new XamlValueConverter<TypeConverter>(typeof(StringConverter), null, "").Name });
        Record("converter.cache", () => { var value = new CountingConverter(false, false); var a = value.ConverterInstance; var b = value.ConverterInstance; return new object[] { value.Calls, ReferenceEquals(a, b) }; });
        Record("converter.cache.null", () => { var value = new CountingConverter(true, false); _ = value.ConverterInstance; _ = value.ConverterInstance; return value.Calls; });
        Record("converter.cache.retry", () => { var value = new CountingConverter(false, true); try { _ = value.ConverterInstance; } catch (InvalidOperationException) {} _ = value.ConverterInstance; _ = value.ConverterInstance; return value.Calls; });
        Record("converter.equality", () => { var a = new XamlValueConverter<TypeConverter>(typeof(StringConverter), XamlLanguage.String); var b = new XamlValueConverter<TypeConverter>(typeof(StringConverter), XamlLanguage.String); var c = new XamlValueConverter<TypeConverter>(typeof(Int32Converter), XamlLanguage.String); var d = new XamlValueConverter<TypeConverter>(typeof(StringConverter), XamlLanguage.Int32); var e = new XamlValueConverter<TypeConverter>(typeof(StringConverter), XamlLanguage.String, "other"); XamlValueConverter<TypeConverter> n = null; return new[] { a == b, a != b, a.Equals((object)b), a.Equals(b), a.GetHashCode() == b.GetHashCode(), a.Equals(new object()), a.Equals((object)null), n == null, n == a, a == n, a == c, a == d, a == e }; });
        Record("events.value", () => { var value = new XamlSetValueEventArgs(null, null); value.CallBase(); value.Handled = true; return new object[] { value.Member, value.Value, value.Handled }; });
        Record("events.markup", () => { var extension = new NullExtension(); var value = new XamlSetMarkupExtensionEventArgs(Member("Number"), extension, null); value.CallBase(); return new object[] { value.Member.Name, ReferenceEquals(value.Value, extension), ReferenceEquals(value.MarkupExtension, extension), value.ServiceProvider, value.Handled }; });
        Record("events.markup.null", () => { var value = new XamlSetMarkupExtensionEventArgs(null, null, null); value.CallBase(); return new object[] { value.MarkupExtension, value.Member, value.Value }; });
        Record("events.converter", () => { var converter = new StringConverter(); var value = new XamlSetTypeConverterEventArgs(Member("Number"), converter, "abc", null, CultureInfo.InvariantCulture); value.CallBase(); return new object[] { value.Member.Name, value.Value, ReferenceEquals(value.TypeConverter, converter), value.ServiceProvider, value.CultureInfo.Name }; });
        Record("events.converter.null", () => { var value = new XamlSetTypeConverterEventArgs(null, null, null, null, null); value.CallBase(); return new object[] { value.TypeConverter, value.Member, value.Value, value.CultureInfo }; });
        Record("handler.base", () => { var invoker = Type(typeof(HandlerDerived)).Invoker; var value = new XamlSetMarkupExtensionEventArgs(null, null, null); invoker.SetMarkupExtensionHandler(null, value); var typeValue = new XamlSetTypeConverterEventArgs(null, null, null, null, null); invoker.SetTypeConverterHandler(null, typeValue); return new[] { value.Handled, typeValue.Handled }; });
        Record("member.nullgetter.read", () => new OverrideMember(context, true).Invoker.GetValue(subject));
        Record("member.nullsetter.write", () => { new OverrideMember(context, false).Invoker.SetValue(subject, 4); return true; });
        Record("collection.incompatible", () => { Type(typeof(GenericCollection)).Invoker.AddToCollection(new GenericCollection(), 3); return true; });
        Record("dictionary.incompatible", () => { Type(typeof(GenericDictionary)).Invoker.AddToDictionary(new GenericDictionary(), "a", 3); return true; });
        Record("dictionary.nullvalue", () => { var dictionary = new GenericDictionary(); Type(typeof(GenericDictionary)).Invoker.AddToDictionary(dictionary, "a", null); return dictionary["a"]; });
        Record("type.unknown.instance", () => new XamlTypeInvoker(new XamlType("urn:unknown", "U", null, context)).CreateInstance(null));
        Record("member.unknown.instance", () => new XamlMemberInvoker(new XamlMember("U", XamlLanguage.Object, false)).GetValue(subject));
        Record("converter.enum.unknowntarget", () => new XamlValueConverter<TypeConverter>(typeof(EnumConverter), new XamlType("urn:unknown", "U", null, context)).ConverterInstance);
        Record("converter.hash", () => { var a = new XamlValueConverter<TypeConverter>(typeof(StringConverter), null); var b = new XamlValueConverter<TypeConverter>(null, XamlLanguage.String); return new[] { a.GetHashCode() == a.GetHashCode(), b.GetHashCode() == b.GetHashCode() }; });
        Record("collection.custommethods", () => { var type = new OverrideCollectionType(typeof(MultiWithObject), context, XamlLanguage.Object, new[] { XamlLanguage.String, XamlLanguage.Int32, XamlLanguage.String }); var inv = type.Invoker; return new object[] { Method(inv.GetAddMethod(XamlLanguage.String)), Method(inv.GetAddMethod(XamlLanguage.Int32)), Method(inv.GetAddMethod(Type(typeof(Subject)))), Method(inv.GetAddMethod(XamlLanguage.String)) }; });
        Record("collection.customexplicit", () => { var type = new OverrideCollectionType(typeof(GenericCollection), context, XamlLanguage.String, new[] { XamlLanguage.String, XamlLanguage.Object }); return Method(type.Invoker.GetAddMethod(XamlLanguage.Int32)); });
        Record("collection.assignable", () => Method(Type(typeof(List<object>)).Invoker.GetAddMethod(XamlLanguage.String)));
        Record("dictionary.duck", () => { var dictionary = new DuckDictionary(); var inv = Type(typeof(DuckDictionary)).Invoker; inv.AddToDictionary(dictionary, "a", "b"); return Items(inv.GetItems(dictionary)); });
        Record("member.attached.unknowntarget", () => new UnknownTargetMember(context).Invoker.ShouldSerializeValue(subject).ToString());
        return result;
    }
    public static Dictionary<string, object> RunActualCallbacks()
    {
        var context = new XamlSchemaContext();
        var sender = new object();
        var markup = new List<string>();
        var converters = new List<string>();
        var terminal = new CallbackType(context, null, null, null);
        var bottom = new CallbackType(context, terminal, (s, e) => { if (!ReferenceEquals(s, sender)) throw new InvalidOperationException("markup sender"); markup.Add("bottom"); e.CallBase(); e.CallBase(); }, (s, e) => { if (!ReferenceEquals(s, sender)) throw new InvalidOperationException("converter sender"); converters.Add("bottom"); e.CallBase(); e.CallBase(); });
        var middle = new CallbackType(context, bottom, (s, e) => { markup.Add("middle"); e.CallBase(); }, (s, e) => { converters.Add("middle"); e.CallBase(); });
        var top = new CallbackType(context, middle, null, null);
        var markupArgs = new XamlSetMarkupExtensionEventArgs(null, null, null);
        var converterArgs = new XamlSetTypeConverterEventArgs(null, null, null, null, null);
        InitializeCursor(markupArgs, top, sender);
        InitializeCursor(converterArgs, top, sender);
        markupArgs.CallBase();
        converterArgs.CallBase();
        if (!markup.SequenceEqual(new[] { "middle", "bottom" }) || !converters.SequenceEqual(new[] { "middle", "bottom" })) throw new InvalidOperationException("callback chain");
        var firstMarkup = markup.ToArray();
        var firstConverter = converters.ToArray();
        markup.Clear();
        converters.Clear();
        var proxyBase = new XamlType(typeof(Subject), context, new XamlTypeInvoker(bottom));
        var proxyTop = new CallbackType(context, proxyBase, null, null);
        InitializeCursor(markupArgs, proxyTop, sender);
        InitializeCursor(converterArgs, proxyTop, sender);
        markupArgs.CallBase();
        converterArgs.CallBase();
        if (!markup.SequenceEqual(new[] { "bottom" }) || !converters.SequenceEqual(new[] { "bottom" })) throw new InvalidOperationException("custom invoker callback");
        return new Dictionary<string, object> { ["markup.chain"] = firstMarkup, ["converter.chain"] = firstConverter, ["markup.custominvoker"] = markup.ToArray(), ["converter.custominvoker"] = converters.ToArray() };
    }
    private static void InitializeCursor(object args, XamlType current, object target)
    {
        args.GetType().GetProperty("CurrentType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(args, current);
        args.GetType().GetProperty("TargetObject", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(args, target);
    }
    public sealed class CallbackType : XamlType
    {
        private readonly XamlType _base;
        private readonly EventHandler<XamlSetMarkupExtensionEventArgs> _markup;
        private readonly EventHandler<XamlSetTypeConverterEventArgs> _converter;
        public CallbackType(XamlSchemaContext context, XamlType baseType, EventHandler<XamlSetMarkupExtensionEventArgs> markup, EventHandler<XamlSetTypeConverterEventArgs> converter) : base(typeof(Subject), context) { _base = baseType; _markup = markup; _converter = converter; }
        protected override XamlType LookupBaseType() => _base;
        protected override EventHandler<XamlSetMarkupExtensionEventArgs> LookupSetMarkupExtensionHandler() => _markup;
        protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler() => _converter;
    }
    private static string TypeName(Type type) => type.IsGenericType ? type.GetGenericTypeDefinition().FullName + "<" + string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">" : type.FullName;
    private static object[] Items(IEnumerator enumerator) { var values = new List<object>(); while (enumerator.MoveNext()) values.Add(enumerator.Current is DictionaryEntry entry ? entry.Key + "=" + entry.Value : enumerator.Current?.ToString()); return values.ToArray(); }
    public class Subject
    {
        public int Number { get; set; }
        public int False { get; set; }
        public int Plain { get; set; }
        public int Static { get; set; }
        public int Bad { get; set; }
        public int Throwing { get => throw new InvalidOperationException(); set => throw new InvalidOperationException(); }
        public int ReadOnly => 7;
        public int WriteOnly { set => Number = value; }
        public event EventHandler Changed;
        public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
        private bool ShouldSerializeNumber() => true;
        public bool ShouldSerializeFalse() => false;
        public static bool ShouldSerializeStatic() => true;
        public int ShouldSerializeBad() => 1;
        public bool ShouldSerializeThrowing() => throw new InvalidOperationException();
    }
    public static class Attach
    {
        public static int GetAttached(Subject subject) => subject.Number;
        public static void SetAttached(Subject subject, int value) => subject.Number = value;
        public static bool ShouldSerializeAttached(Subject subject) => subject.Number > 0;
    }
    public sealed class UnknownTargetMember : XamlMember
    {
        private readonly XamlSchemaContext _context;
        public UnknownTargetMember(XamlSchemaContext context) : base("Attached", typeof(Attach).GetMethod("GetAttached"), typeof(Attach).GetMethod("SetAttached"), context) => _context = context;
        protected override XamlType LookupTargetType() => new XamlType("urn:unknown", "U", null, _context);
    }
    public sealed class OverrideMember : XamlMember
    {
        private readonly bool _null;
        public int GetterCalls, SetterCalls;
        public OverrideMember(XamlSchemaContext context, bool returnNull) : base(typeof(Subject).GetProperty("Number"), context) => _null = returnNull;
        protected override MethodInfo LookupUnderlyingGetter() { GetterCalls++; return _null ? null : typeof(Subject).GetProperty("ReadOnly").GetMethod; }
        protected override MethodInfo LookupUnderlyingSetter() { SetterCalls++; return null; }
    }
    public class ArgumentCtor { public ArgumentCtor(int value) { Value = value; } public int Value; }
    public class NoDefault { public NoDefault(int value) {} }
    public class ThrowCtor { public ThrowCtor() => throw new InvalidOperationException(); }
    private class PrivateSubject { public static readonly PrivateSubject Instance = new(); }
    public abstract class AbstractSubject { protected AbstractSubject() {} }
    public class NoPublicCtor { private NoPublicCtor() {} }
    public class GenericCollection : ICollection<string>
    {
        public List<string> Values = new();
        int ICollection<string>.Count => Values.Count;
        bool ICollection<string>.IsReadOnly => false;
        void ICollection<string>.Add(string item) => Values.Add(item);
        void ICollection<string>.Clear() => Values.Clear();
        bool ICollection<string>.Contains(string item) => Values.Contains(item);
        void ICollection<string>.CopyTo(string[] array, int index) => Values.CopyTo(array, index);
        bool ICollection<string>.Remove(string item) => Values.Remove(item);
        IEnumerator<string> IEnumerable<string>.GetEnumerator() => Values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => Values.GetEnumerator();
    }
    public class DuckCollection
    {
        public List<string> Values = new();
        public void Add(string value) => Values.Add(value);
        public IEnumerator GetEnumerator() => Values.GetEnumerator();
    }
    public class MultiCollection
    {
        public List<object> Values = new();
        public void Add(string value) => Values.Add(value);
        public void Add(int value) => Values.Add(value);
        public IEnumerator GetEnumerator() => Values.GetEnumerator();
    }
    public class DuckDictionary
    {
        private readonly Hashtable _values = new();
        public void Add(string key, string value) => _values.Add(key, value);
        public IEnumerator GetEnumerator() => _values.GetEnumerator();
    }
    public class GenericDictionary : IDictionary<string,string>
    {
        private readonly Dictionary<string,string> _values = new();
        public string this[string key] { get => _values[key]; set => _values[key] = value; }
        public ICollection<string> Keys => _values.Keys;
        public ICollection<string> Values => _values.Values;
        public int Count => _values.Count;
        public bool IsReadOnly => false;
        public void Add(string key, string value) => _values.Add(key, value);
        public void Add(KeyValuePair<string,string> item) => ((ICollection<KeyValuePair<string,string>>)_values).Add(item);
        public void Clear() => _values.Clear();
        public bool Contains(KeyValuePair<string,string> item) => ((ICollection<KeyValuePair<string,string>>)_values).Contains(item);
        public bool ContainsKey(string key) => _values.ContainsKey(key);
        public void CopyTo(KeyValuePair<string,string>[] array, int index) => ((ICollection<KeyValuePair<string,string>>)_values).CopyTo(array,index);
        public IEnumerator<KeyValuePair<string,string>> GetEnumerator() => _values.GetEnumerator();
        public bool Remove(string key) => _values.Remove(key);
        public bool Remove(KeyValuePair<string,string> item) => ((ICollection<KeyValuePair<string,string>>)_values).Remove(item);
        public bool TryGetValue(string key, out string value) => _values.TryGetValue(key,out value);
        IEnumerator IEnumerable.GetEnumerator() => _values.GetEnumerator();
    }
    public class MultiWithObject
    {
        public void Add(object value) {}
        public void Add(string value) {}
        public void Add(int value) {}
        public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
    }
    public sealed class OverrideCollectionType : XamlType
    {
        private readonly XamlType _item;
        private readonly IList<XamlType> _allowed;
        public OverrideCollectionType(Type underlying, XamlSchemaContext context, XamlType item, IList<XamlType> allowed) : base(underlying, context) { _item = item; _allowed = allowed; }
        protected override XamlType LookupItemType() => _item;
        protected override IList<XamlType> LookupAllowedContentTypes() => _allowed;
    }
    public class NoDefaultConverter : TypeConverter { public NoDefaultConverter(int value) {} }
    public class ThrowConverter : TypeConverter { public ThrowConverter() => throw new InvalidOperationException(); }
    public sealed class CountingConverter : XamlValueConverter<TypeConverter>
    {
        private readonly bool _null, _throw;
        public int Calls;
        public CountingConverter(bool returnNull, bool throwOnce) : base(null, null, "count") { _null = returnNull; _throw = throwOnce; }
        protected override TypeConverter CreateInstance() { Calls++; if (_throw && Calls == 1) throw new InvalidOperationException(); return _null ? null : new StringConverter(); }
    }
    [XamlSetMarkupExtension(nameof(SetMarkup))]
    [XamlSetTypeConverter(nameof(SetConverter))]
    public class HandlerBase
    {
        public static void SetMarkup(object sender, XamlSetMarkupExtensionEventArgs args) { args.Handled = true; args.CallBase(); }
        public static void SetConverter(object sender, XamlSetTypeConverterEventArgs args) { args.Handled = true; args.CallBase(); }
    }
    public class HandlerDerived : HandlerBase {}
}

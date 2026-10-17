#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Xaml;

public static class RoutedEventConverterReferenceCaller
{
    public static void Verify()
    {
        Capabilities();
        QualifiedAndRegistration();
        AmbientAndMissingServices();
        Failures();
        WriterAndRoute();
        WriterAmbient();
    }

    public static void Capabilities()
    {
        var c = new RoutedEventConverter();
        Check(c.CanConvertFrom(null, typeof(string)), "string capability");
        Check(!c.CanConvertFrom(null, typeof(int)), "integer capability");
        Check(!c.CanConvertFrom(null, null), "null source type");
        Check(!c.CanConvertTo(null, typeof(string)) && !c.CanConvertTo(null, null), "output capabilities");
    }

    public static void QualifiedAndRegistration()
    {
        var c = new RoutedEventConverter();
        var context = new Context { Owner = typeof(ChildOwner) };
        // Neither field has been accessed: conversion must run child and base initializers.
        var value = c.ConvertFrom(context, CultureInfo.InvariantCulture, "  p:ChildOwner.Signal  ");
        Check(ReferenceEquals(value, ChildOwner.Signal), "nearest-owner shadowing");
        Check(context.Resolved == "p:ChildOwner", "prefix retained");
        Check(ReferenceEquals(c.ConvertFrom(context, null, "ChildOwner.BaseOnly"), BaseOwner.BaseOnly), "base constructor and inheritance");
        context.Owner = typeof(AdditionalOwner);
        Check(ReferenceEquals(c.ConvertFrom(context, null, "AdditionalOwner.Signal"), BaseOwner.Signal), "additional owner identity");
        context.Owner = typeof(ChildOwner);
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "ChildOwner.Signal.Extra"));
        Check(context.Resolved == "ChildOwner", "split at first dot");
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "ChildOwner. Signal"));
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "ChildOwner.signal"));
        c.ConvertFrom(context, null, "ChildOwner .Signal");
        Check(context.Resolved == "ChildOwner ", "inner owner whitespace retained");
        c.ConvertFrom(context, null, ".Signal");
        Check(context.Resolved == "", "empty owner passed to resolver");
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "ChildOwner."));
        context.Owner = typeof(UnregisteredOwner);
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "UnregisteredOwner.Missing"));
        context.Owner = typeof(ColdChildOwner);
        Check(ReferenceEquals(c.ConvertFrom(context, null, "ColdChildOwner.ColdBase"), ColdBaseOwner.ColdBase), "converter runs unreferenced base initializer");
        Check(ColdChildOwner.Initialized, "converter runs derived initializer");
    }

    public static void AmbientAndMissingServices()
    {
        var c = new RoutedEventConverter();
        var context = new Context { Ambient = typeof(ChildOwner) };
        Check(ReferenceEquals(c.ConvertFrom(context, null, " Signal "), ChildOwner.Signal), "ambient TargetType");
        Check(context.RequestedStyle && context.RequestedTarget, "ambient ceiling and member");
        Check(ReferenceEquals(c.ConvertFrom(context, null, "Unknown.Signal"), ChildOwner.Signal), "unresolved owner uses ambient");
        context.ResolverEnabled = false;
        Check(ReferenceEquals(c.ConvertFrom(context, null, "Signal"), ChildOwner.Signal), "ambient without resolver");
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "Unknown.Signal"));
        var fallback = EventManager.RegisterRoutedEvent("V1134Fallback", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(FrameworkElement));
        foreach (var ambient in new object[] { null, "wrong value", typeof(FrameworkElement) })
        {
            context.Ambient = ambient;
            Check(ReferenceEquals(c.ConvertFrom(context, null, "V1134Fallback"), fallback), "FrameworkElement fallback");
        }
        context.ReturnAmbient = false;
        Check(ReferenceEquals(c.ConvertFrom(context, null, "V1134Fallback"), fallback), "absent ambient value");
        context.SchemaEnabled = false;
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "V1134Fallback"));
        context.SchemaEnabled = true;
        context.AmbientEnabled = false;
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "V1134Fallback"));
        context.SchemaEnabled = false;
        Expect<NotSupportedException>(() => c.ConvertFrom(context, null, "V1134Fallback"));
    }

    public static void Failures()
    {
        var c = new RoutedEventConverter();
        foreach (var source in new object[] { null, 42, new object(), "", "Missing", "   " })
            Expect<NotSupportedException>(() => c.ConvertFrom(null, null, source));
        Expect<NotSupportedException>(() => c.ConvertFrom(new Context(), null, ""));
        var context = new Context { ResolverFailure = new FormatException("resolver sentinel") };
        Check(ReferenceEquals(Expect<FormatException>(() => c.ConvertFrom(context, null, "Owner.Signal")), context.ResolverFailure), "resolver failure propagation");
        Check(Expect<ArgumentNullException>(() => c.ConvertTo(null, null, null, null)).ParamName == "value", "value checked first");
        Check(Expect<ArgumentNullException>(() => c.ConvertTo(null, null, 1, null)).ParamName == "destinationType", "destination checked second");
        Expect<NotSupportedException>(() => c.ConvertTo(null, null, ChildOwner.Signal, typeof(string)));
        Expect<NotSupportedException>(() => c.ConvertTo(null, null, 1, typeof(int)));
    }

    public static void WriterAndRoute()
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema);
        writer.WriteNamespace(new NamespaceDeclaration("clr-namespace:;assembly=RoutedEventConverterReferenceCaller", "p"));
        var type = schema.GetXamlType(typeof(EventHolder));
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(EventHolder.Event)));
        writer.WriteValue("p:ChildOwner.Signal");
        writer.WriteEndMember();
        writer.WriteEndObject();
        var result = (EventHolder)writer.Result;
        Check(ReferenceEquals(result.Event, ChildOwner.Signal), "actual object-writer conversion");
        var element = new FrameworkElement();
        int calls = 0;
        element.AddHandler(result.Event, new RoutedEventHandler((sender, e) =>
        {
            Check(ReferenceEquals(sender, element) && ReferenceEquals(e.RoutedEvent, result.Event), "actual route identity");
            calls++;
        }));
        element.RaiseEvent(new RoutedEventArgs(result.Event));
        Check(calls == 1, "actual routed delivery");
    }

    public static void WriterAmbient()
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema);
        var styleType = schema.GetXamlType(typeof(Style));
        var holderType = schema.GetXamlType(typeof(EventHolder));
        var setterType = schema.GetXamlType(typeof(Setter));
        writer.WriteStartObject(styleType);
        writer.WriteStartMember(styleType.GetMember(nameof(Style.TargetType)));
        writer.WriteValue(typeof(ChildOwner));
        writer.WriteEndMember();
        writer.WriteStartMember(styleType.GetMember(nameof(Style.Setters)));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(setterType);
        writer.WriteStartMember(setterType.GetMember(nameof(Setter.Property)));
        writer.WriteValue(EventHolder.ValueProperty);
        writer.WriteEndMember();
        writer.WriteStartMember(setterType.GetMember(nameof(Setter.Value)));
        writer.WriteStartObject(holderType);
        writer.WriteStartMember(holderType.GetMember(nameof(EventHolder.Event)));
        writer.WriteValue("Signal");
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        var style = (Style)writer.Result;
        Check(ReferenceEquals(((EventHolder)((Setter)style.Setters[0]).Value).Event, ChildOwner.Signal), "actual writer ambient Style.TargetType");
    }

    public static T Expect<T>(Action action) where T : Exception
    {
        try { action(); } catch (T e) { return e; }
        throw new InvalidOperationException("Expected " + typeof(T).FullName);
    }

    public static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class Context : ITypeDescriptorContext, IXamlTypeResolver, IXamlSchemaContextProvider, IAmbientProvider
    {
        public Type Owner;
        public object Ambient;
        public string Resolved;
        public Exception ResolverFailure;
        public bool ResolverEnabled = true, SchemaEnabled = true, AmbientEnabled = true, ReturnAmbient = true;
        public bool RequestedStyle, RequestedTarget;
        public IContainer Container => null;
        public object Instance => null;
        public PropertyDescriptor PropertyDescriptor => null;
        public XamlSchemaContext SchemaContext { get; } = new();
        public object GetService(Type type) => type == typeof(IXamlTypeResolver) ? (ResolverEnabled ? this : null) : type == typeof(IXamlSchemaContextProvider) ? (SchemaEnabled ? this : null) : type == typeof(IAmbientProvider) && AmbientEnabled ? this : null;
        public Type Resolve(string name) { Resolved = name; if (ResolverFailure != null) throw ResolverFailure; return Owner; }
        public void OnComponentChanged() { }
        public bool OnComponentChanging() => true;
        public AmbientPropertyValue GetFirstAmbientValue(IEnumerable<XamlType> ceilings, params XamlMember[] properties)
        {
            RequestedStyle = ceilings.Single().UnderlyingType == typeof(Style);
            RequestedTarget = properties.Single().Name == "TargetType";
            return ReturnAmbient ? new AmbientPropertyValue(properties[0], Ambient) : null;
        }
        public object GetFirstAmbientValue(params XamlType[] types) => throw new NotSupportedException();
        public IEnumerable<object> GetAllAmbientValues(params XamlType[] types) => throw new NotSupportedException();
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilings, params XamlMember[] properties) => throw new NotSupportedException();
        public IEnumerable<AmbientPropertyValue> GetAllAmbientValues(IEnumerable<XamlType> ceilings, bool live, IEnumerable<XamlType> types, params XamlMember[] properties) => throw new NotSupportedException();
    }
}

public class BaseOwner : FrameworkElement
{
    public static readonly RoutedEvent Signal;
    public static readonly RoutedEvent BaseOnly;
    static BaseOwner()
    {
        Signal = EventManager.RegisterRoutedEvent("Signal", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(BaseOwner));
        BaseOnly = EventManager.RegisterRoutedEvent("BaseOnly", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(BaseOwner));
    }
}
public class ChildOwner : BaseOwner
{
    public new static readonly RoutedEvent Signal;
    static ChildOwner()
    {
        _ = BaseOwner.Signal;
        Signal = EventManager.RegisterRoutedEvent("Signal", RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(ChildOwner));
    }
}
public class AdditionalOwner
{
    static AdditionalOwner() => BaseOwner.Signal.AddOwner(typeof(AdditionalOwner));
}
public class UnregisteredOwner { }
public class ColdBaseOwner
{
    public static readonly RoutedEvent ColdBase;
    static ColdBaseOwner() => ColdBase = EventManager.RegisterRoutedEvent("ColdBase", RoutingStrategy.Direct, typeof(RoutedEventHandler), typeof(ColdBaseOwner));
}
public class ColdChildOwner : ColdBaseOwner
{
    public static bool Initialized;
    static ColdChildOwner() => Initialized = true;
}
public class EventHolder
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("V1134Value", typeof(object), typeof(FrameworkElement));

    [TypeConverter(typeof(RoutedEventConverter))]
    public RoutedEvent Event { get; set; }
}

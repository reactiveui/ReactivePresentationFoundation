using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

public static class DependencyPropertyConverterQualifiedReferenceCaller
{
    public static void Verify() { Capabilities(); Qualified(); Failures(); }
    public static void Capabilities()
    {
        var converter = new DependencyPropertyConverter();
        foreach (var type in new Type?[] { typeof(string), typeof(byte[]), typeof(int), typeof(DependencyProperty), null })
        {
            Check(converter.CanConvertFrom(null, type!) == (type == typeof(string) || type == typeof(byte[])), "CanConvertFrom");
            Check(!converter.CanConvertTo(null, type!), "CanConvertTo");
        }
        var context = new Context();
        Check(ReferenceEquals(converter.ConvertFrom(context, CultureInfo.InvariantCulture, Owner.Token), Owner.Token), "DP identity");
    }
    public static void Qualified()
    {
        var converter = new DependencyPropertyConverter();
        var context = new Context();
        Check(ReferenceEquals(converter.ConvertFrom(context, null, "  dotted.prefix:Owner.Token  "), Owner.Token), "qualified lookup");
        Check(context.Requested == "dotted.prefix:Owner", "last dot and trim");
        context.OwnerType = typeof(Derived);
        Check(ReferenceEquals(converter.ConvertFrom(context, null, "Owner.Token"), Owner.Token), "inherited lookup");
        context.OwnerType = typeof(Alias);
        Check(ReferenceEquals(converter.ConvertFrom(context, null, "Owner.Token"), Owner.Token), "AddOwner identity");
        context.OwnerType = typeof(FieldOnly);
        CanonicalFailure(converter, context, "Owner.Ghost");
    }
    public static void Failures()
    {
        var converter = new DependencyPropertyConverter();
        var context = new Context();
        var nullContext = Throws<ArgumentNullException>(() => converter.ConvertFrom(null, null, null!));
        Check(nullContext.ParamName == "context", "context before source");
        Check(Throws<ArgumentNullException>(() => converter.ConvertFrom(null, null, Owner.Token)).ParamName == "context", "context before DP identity");
        context.ServiceError = new InvalidOperationException("service sentinel");
        Check(Throws<ArgumentNullException>(() => converter.ConvertFrom(context, null, null!)).ParamName == "source", "source parameter");
        Check(ReferenceEquals(converter.ConvertFrom(context, null, Owner.Token), Owner.Token), "identity before service access");
        foreach (var value in new object[] { "Token", "prefix:Token", "", "  ", 42 })
            Throws<NotSupportedException>(() => converter.ConvertFrom(context, null, value));
        Check(context.ServiceRequests == 0 && context.ResolveCalls == 0, "null, identity and unqualified values do not request services");
        Check(ReferenceEquals(Throws<InvalidOperationException>(() => converter.ConvertFrom(context, null, "Owner.Token")), context.ServiceError), "service exception propagation");
        Check(context.ServiceRequests == 1 && context.LastService == typeof(IXamlTypeResolver) && context.ResolveCalls == 0, "service requested before resolver");
        context.ServiceError = null;
        foreach (var text in new[] { "Owner.Missing", "  Owner.Missing  ", "Owner.token", "Owner.Token ", "Owner.", ".Token", "Owner. Token" })
        {
            // Whole-value trailing whitespace is trimmed; whitespace inside the name is retained.
            if (text == "Owner.Token ") { Check(ReferenceEquals(converter.ConvertFrom(context, null, text), Owner.Token), "trim end"); continue; }
            CanonicalFailure(converter, context, text);
        }
        context.NoResolver = true;
        Throws<NullReferenceException>(() => converter.ConvertFrom(context, null, "Owner.Token"));
        context.NoResolver = false;
        context.ResolverError = new InvalidOperationException("resolver sentinel");
        Check(ReferenceEquals(Throws<InvalidOperationException>(() => converter.ConvertFrom(context, null, "Owner.Token")), context.ResolverError), "resolver exception propagation");
        context.ResolverError = null;
        context.OwnerType = typeof(string);
        var unrelatedOwnerFailure = CanonicalFailure(converter, context, "Owner.Token");
        context.OwnerType = null;
        var nullOwnerFailure = Throws<NotSupportedException>(() => converter.ConvertFrom(context, null, "Owner.Token"));
        Check(nullOwnerFailure.Message != unrelatedOwnerFailure.Message, "null owner fallback differs from resolved owner without registration");
        foreach (var value in new object[] { "Token", "prefix:Token", "", "  ", 42 })
            Throws<NotSupportedException>(() => converter.ConvertFrom(context, null, value));
        foreach (var value in new object?[] { null, Owner.Token, "Token" })
            foreach (var destination in new Type?[] { null, typeof(string), typeof(DependencyProperty) })
            {
                var expected = Throws<Exception>(() => new CanonicalConverter().DestinationFailure(value, destination));
                var actual = Throws<Exception>(() => converter.ConvertTo(null, null, value, destination!));
                Check(actual.GetType() == expected.GetType() && actual.Message == expected.Message.Replace(nameof(CanonicalConverter), nameof(DependencyPropertyConverter)), "canonical GetConvertToException details");
            }
    }
    private static NotSupportedException CanonicalFailure(DependencyPropertyConverter converter, Context context, string source)
    {
        var expected = Throws<NotSupportedException>(() => new CanonicalConverter().Failure(source));
        var actual = Throws<NotSupportedException>(() => converter.ConvertFrom(context, null, source));
        Check(actual.GetType() == expected.GetType() && actual.Message == expected.Message.Replace(nameof(CanonicalConverter), nameof(DependencyPropertyConverter)), "canonical GetConvertFromException details");
        return actual;
    }
    private sealed class CanonicalConverter : TypeConverter
    {
        public Exception Failure(object source) => GetConvertFromException(source);
        public Exception DestinationFailure(object? value, Type? destination) => GetConvertToException(value, destination!);
    }
    private static void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); }
    private static T Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T exception) { return exception; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
    public class Owner : DependencyObject
    {
        public static readonly DependencyProperty Token = DependencyProperty.Register("Token", typeof(int), typeof(Owner));
    }
    public sealed class Derived : Owner { }
    public sealed class Alias : DependencyObject
    {
        public static readonly DependencyProperty Token = Owner.Token.AddOwner(typeof(Alias));
    }
    public sealed class FieldOnly : DependencyObject
    {
        public static readonly DependencyProperty GhostProperty = Owner.Token;
    }
    private sealed class Context : ITypeDescriptorContext, IXamlTypeResolver
    {
        internal Type? OwnerType = typeof(Owner);
        internal bool NoResolver;
        internal Exception? ResolverError;
        internal Exception? ServiceError;
        internal int ServiceRequests;
        internal int ResolveCalls;
        internal Type? LastService;
        internal string? Requested;
        public IContainer? Container => null;
        public object? Instance => null;
        public PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType)
        {
            ServiceRequests++;
            LastService = serviceType;
            if (ServiceError is not null) throw ServiceError;
            return serviceType == typeof(IXamlTypeResolver) && !NoResolver ? this : null;
        }
        public Type Resolve(string qualifiedTypeName)
        {
            Check(ServiceRequests > ResolveCalls && LastService == typeof(IXamlTypeResolver), "resolver follows service request");
            ResolveCalls++;
            Requested = qualifiedTypeName;
            if (ResolverError is not null) throw ResolverError;
            return qualifiedTypeName.Length == 0 ? typeof(FieldOnly) : OwnerType!;
        }
        public bool OnComponentChanging() => true;
        public void OnComponentChanged() { }
    }
}

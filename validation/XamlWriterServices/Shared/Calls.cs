using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;

namespace XamlWriterServiceContracts;

public static class Calls
{
    public static int Control() => typeof(IComponentConnector).Assembly.GetName().Name == "System.Xaml" ? 31 : -1;

    public static int Exchange()
    {
        var target = new Target();
        var property = typeof(Target).GetProperty(nameof(Target.Value)) ?? throw new InvalidOperationException();
        var services = new Services(new Destination(property), new Prefixes(), new Names(target));
        var extension = new InspectExtension(target);
        var result = extension.ProvideValue(services) as Observation;
        return result is { Type: not null, Prefix: "sample", Name: "NamedTarget" }
            && result.Type == typeof(int) && services.Requests == 3 ? 31 : -1;
    }

    public static int NullableForwarding()
    {
        IDestinationTypeProvider destination = new Destination(null);
        INamespacePrefixLookup prefixes = new Prefixes();
        IXamlNameProvider names = new Names(new object());
        return ForwardDestination(destination) is null
            && ForwardPrefix(prefixes, null) is null
            && ForwardName(names, null) is null ? 31 : -1;
    }

    public static Type? ForwardDestination(IDestinationTypeProvider provider) => provider.GetDestinationType();

    public static string? ForwardPrefix(INamespacePrefixLookup provider, string? ns) => provider.LookupPrefix(ns: ns);

    public static string? ForwardName(IXamlNameProvider provider, object? value) => provider.GetName(value: value);

    private sealed class Target
    {
        public int Value { get; set; }
    }

    private sealed class Destination(PropertyInfo? property) : IDestinationTypeProvider
    {
        public Type? GetDestinationType() => property?.PropertyType;
    }

    private sealed class Prefixes : INamespacePrefixLookup
    {
        private readonly Dictionary<string, string> _prefixes = new() { ["urn:sample"] = "sample" };

        public string? LookupPrefix(string? ns) => ns is not null && _prefixes.TryGetValue(ns, out var prefix) ? prefix : null;
    }

    private sealed class Names : IXamlNameProvider
    {
        private readonly Dictionary<object, string> _names = new(ReferenceEqualityComparer.Instance);

        internal Names(object target) => _names.Add(target, "NamedTarget");

        public string? GetName(object? value) => value is not null && _names.TryGetValue(value, out var name) ? name : null;
    }

    private sealed class Services(IDestinationTypeProvider destination, INamespacePrefixLookup prefixes, IXamlNameProvider names) : IServiceProvider
    {
        public int Requests { get; private set; }

        public object? GetService(Type serviceType)
        {
            Requests++;
            if (serviceType == typeof(IDestinationTypeProvider)) return destination;
            if (serviceType == typeof(INamespacePrefixLookup)) return prefixes;
            return serviceType == typeof(IXamlNameProvider) ? names : null;
        }
    }

    private sealed class InspectExtension(object target) : MarkupExtension
    {
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var destination = serviceProvider.GetService(typeof(IDestinationTypeProvider)) as IDestinationTypeProvider
                ?? throw new InvalidOperationException("Destination service is missing.");
            var prefixes = serviceProvider.GetService(typeof(INamespacePrefixLookup)) as INamespacePrefixLookup
                ?? throw new InvalidOperationException("Namespace prefix service is missing.");
            var names = serviceProvider.GetService(typeof(IXamlNameProvider)) as IXamlNameProvider
                ?? throw new InvalidOperationException("Name service is missing.");
            return new Observation(destination.GetDestinationType(), prefixes.LookupPrefix(ns: "urn:sample"), names.GetName(value: target));
        }
    }

    private sealed class Observation(Type? type, string? prefix, string? name)
    {
        public Type? Type { get; } = type;

        public string? Prefix { get; } = prefix;

        public string? Name { get; } = name;
    }
}

using System.Windows;
using System.Windows.Markup;
using System.Xaml;

namespace XamlServiceContracts;

public static class HealthyControl
{
    public static int Run() => typeof(FrameworkElement).FullName == "System.Windows.FrameworkElement" ? 31 : 1;
}

public static class Calls
{
    public static int Exchange()
    {
        var root = new object();
        var target = new object();
        var property = new object();
        var provider = new ContextProvider(root, target, property);
        var extension = new ContextExtension();
        return ReferenceEquals(extension.ProvideValue(provider), root)
            && provider.RequestCount == 4
            && provider.ResolvedName == "local:Root"
            && ReferenceEquals(provider.TargetObject, target)
            && ReferenceEquals(provider.TargetProperty, property)
            && provider.BaseUri == new Uri("https://example.test/base/") ? 31 : 1;
    }

    public static Type NullableName(IXamlTypeResolver resolver, string? qualifiedTypeName) =>
        resolver.Resolve(qualifiedTypeName: qualifiedTypeName);

    public static object Root(IRootObjectProvider provider) => provider.RootObject;

    public static object Target(IProvideValueTarget provider) => provider.TargetObject;

    public static object Property(IProvideValueTarget provider) => provider.TargetProperty;

    public static Uri BaseUri(IUriContext context) => context.BaseUri;

    public static void SetBaseUri(IUriContext context, Uri? uri) => context.BaseUri = uri;
}

public class ContextExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (serviceProvider.GetService(typeof(IXamlTypeResolver)) is not IXamlTypeResolver resolver
            || serviceProvider.GetService(typeof(IRootObjectProvider)) is not IRootObjectProvider root
            || serviceProvider.GetService(typeof(IProvideValueTarget)) is not IProvideValueTarget target
            || serviceProvider.GetService(typeof(IUriContext)) is not IUriContext uri)
        {
            throw new InvalidOperationException("The user service context is incomplete.");
        }

        if (resolver.Resolve(qualifiedTypeName: "local:Root") != typeof(Calls)
            || target.TargetObject is null || target.TargetProperty is null || uri.BaseUri is null)
        {
            throw new InvalidOperationException("The user service exchange returned an unexpected value.");
        }

        return root.RootObject;
    }
}

public sealed class ContextProvider(object root, object target, object property) : IServiceProvider,
    IXamlTypeResolver, IRootObjectProvider, IProvideValueTarget, IUriContext
{
    public int RequestCount { get; private set; }

    public string? ResolvedName { get; private set; }

    public object RootObject => root;

    public object TargetObject => target;

    public object TargetProperty => property;

    public Uri BaseUri { get; set; } = new("https://example.test/base/");

    public object? GetService(Type serviceType)
    {
        RequestCount++;
        return serviceType == typeof(IXamlTypeResolver) || serviceType == typeof(IRootObjectProvider)
            || serviceType == typeof(IProvideValueTarget) || serviceType == typeof(IUriContext) ? this : null;
    }

    public Type Resolve(string qualifiedTypeName)
    {
        ResolvedName = qualifiedTypeName;
        return typeof(Calls);
    }
}

using System;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace OrdinaryWpfNullableSignatures;

public sealed class StandardExtension : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}

public sealed class StandardUriContext : IUriContext
{
    public Uri BaseUri { get; set; } = new("https://example.invalid/");
}

public sealed class StandardMetadata : PropertyMetadata
{
    protected override void OnApply(DependencyProperty dp, Type targetType) { }
}

public sealed class StandardFreezable : Freezable
{
    protected override Freezable? CreateInstanceCore() => new StandardFreezable();
}

public sealed class StandardElement : FrameworkElement
{
    protected override Visual? GetVisualChild(int index) => this;
}

public static class OrdinaryCallers
{
    public static object TargetObject(IProvideValueTarget provider) => provider.TargetObject;
    public static object TargetProperty(IProvideValueTarget provider) => provider.TargetProperty;
    public static Uri BaseUri(IUriContext context) => context.BaseUri;
}

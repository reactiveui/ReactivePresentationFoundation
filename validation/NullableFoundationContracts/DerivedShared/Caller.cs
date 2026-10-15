using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace OrdinaryWpfDerivedNullableSignatures;

public sealed class NullableResultExtension : MarkupExtension
{
    public override object? ProvideValue(IServiceProvider? serviceProvider) => this;
}

public sealed class DerivedVisual : Visual
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedPanel : Panel
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedDecorator : Decorator
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedGrid : Grid
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedTextBlock : TextBlock
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedViewport : Viewport3D
{
    protected override Visual? GetVisualChild(int index) => base.GetVisualChild(index);
}

public sealed class DerivedDoubleAnimation : DoubleAnimation
{
    protected override Freezable? CreateInstanceCore() => new DerivedDoubleAnimation();
}

public sealed class DerivedMediaPlayer : MediaPlayer
{
    protected override Freezable? CreateInstanceCore() => new DerivedMediaPlayer();
}

public sealed class DerivedMediaTimeline : MediaTimeline
{
    protected override Freezable? CreateInstanceCore() => new DerivedMediaTimeline();
}

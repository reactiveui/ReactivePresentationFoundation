using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Records native layer behavior when callbacks mutate its children.</summary>
[STAThreadExecutor]
public sealed class AdornerLayerMutationTests
{
    /// <summary>Checks native self-removal and whether the shifted sibling receives layout.</summary>
    /// <param name="duringArrange">Whether removal occurs during arrange instead of measure.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LayoutSelfRemovalPreservesSiblingWithNativeArrangeSkip(bool duringArrange)
    {
        var target = new Border { Width = 80, Height = 30 };
        var decorator = new AdornerDecorator { Child = target };
        decorator.Measure(new Size(300, 200));
        decorator.Arrange(new Rect(0, 0, 300, 200));
        var layer = decorator.AdornerLayer;
        var removing = new Probe(target, layer, duringArrange);
        var surviving = new Probe(target, layer, null);
        layer.Add(removing);
        layer.Add(surviving);
        decorator.UpdateLayout();
        await Assert.That(layer.GetAdorners(target)!.Length).IsEqualTo(1);
        await Assert.That(layer.GetAdorners(target)![0]).IsSameReferenceAs(surviving);
        await Assert.That(surviving.MeasureCount).IsGreaterThan(0);
        if (duringArrange)
        {
            await Assert.That(surviving.ArrangeCount).IsEqualTo(0);
        }
        else
        {
            await Assert.That(surviving.ArrangeCount).IsGreaterThan(0);
        }
    }

    /// <summary>Checks orphan cleanup waits for a layout update.</summary>
    [Test]
    public async Task DetachKeepsAdornerUntilLayoutUpdate()
    {
        var target = new Border { Width = 80, Height = 30 };
        var panel = new Grid();
        panel.Children.Add(target);
        var decorator = new AdornerDecorator { Child = panel };
        decorator.Measure(new Size(300, 200));
        decorator.Arrange(new Rect(0, 0, 300, 200));
        var layer = decorator.AdornerLayer;
        var adorner = new Probe(target, layer, null);
        layer.Add(adorner);
        decorator.UpdateLayout();
        panel.Children.Remove(target);
        await Assert.That(layer.GetAdorners(target)).IsNotNull();
        decorator.UpdateLayout();
        await Assert.That(layer.GetAdorners(target)).IsNull();
    }

    private sealed class Probe(UIElement target, AdornerLayer layer, bool? duringArrange) : Adorner(target)
    {
        public int MeasureCount { get; private set; }

        public int ArrangeCount { get; private set; }

        protected override Size MeasureOverride(Size constraint)
        {
            MeasureCount++;
            if (duringArrange == false)
            {
                layer.Remove(this);
            }

            return new Size(80, 30);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            ArrangeCount++;
            if (duringArrange == true)
            {
                layer.Remove(this);
            }

            return finalSize;
        }
    }
}

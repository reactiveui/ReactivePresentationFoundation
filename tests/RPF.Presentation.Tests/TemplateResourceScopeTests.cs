// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks template resources through admitted trees and live resource expressions.</summary>
[NotInParallel]
public sealed class TemplateResourceScopeTests
{
    /// <summary>The resource consumed by each factory root.</summary>
    private const string WidthKey = "template-width";

    /// <summary>The name assigned to each factory root.</summary>
    private const string PartName = "part";

    /// <summary>The initial and replacement resource widths.</summary>
    private const double WidthTwelve = 12D;

    /// <summary>The second merged resource width.</summary>
    private const double WidthTwentyFour = 24D;

    /// <summary>The replacement template resource width.</summary>
    private const double WidthThirtySix = 36D;

    /// <summary>The retired template resource width.</summary>
    private const double WidthFortyEight = 48D;

    /// <summary>The local root resource width.</summary>
    private const double LocalWidth = 60D;

    /// <summary>The unrelated resource value.</summary>
    private const double UnrelatedWidth = 99D;

    /// <summary>The dimension used to measure a data presenter.</summary>
    private const double MeasureDimension = 100D;

    /// <summary>Canonical control roots follow merged changes and lose retired template scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlFactoryResourceTracksMergedMutationReplacementAndRetirement()
    {
        var merged = new ResourceDictionary { [WidthKey] = WidthTwelve };
        var template = new ControlTemplate(typeof(Control)) { VisualTree = CreateRoot() };
        template.Resources.MergedDictionaries.Add(merged);
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        var root = (Border)template.FindName(PartName, control);
        await Assert.That(root.Width).IsEqualTo(WidthTwelve);
        template.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = WidthTwentyFour });
        await Assert.That(root.Width).IsEqualTo(WidthTwentyFour);
        var replacement = new ControlTemplate(typeof(Control)) { VisualTree = CreateRoot() };
        replacement.Resources[WidthKey] = WidthThirtySix;
        control.Template = replacement;
        _ = control.ApplyTemplate();
        var replacementRoot = (Border)replacement.FindName(PartName, control);
        await Assert.That(replacementRoot.Width).IsEqualTo(WidthThirtySix);
        await Assert.That(double.IsNaN(root.Width)).IsTrue();
        template.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = WidthFortyEight });
        await Assert.That(replacementRoot.Width).IsEqualTo(WidthThirtySix);
        await Assert.That(double.IsNaN(root.Width)).IsTrue();
    }

    /// <summary>Data resources follow the actually retained definition and its merged dictionaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataFactoryResourceTracksMergedMutationAndRetirement()
    {
        var merged = new ResourceDictionary { [WidthKey] = WidthTwelve };
        var template = new DataTemplate { VisualTree = CreateRoot() };
        template.Resources.MergedDictionaries.Add(merged);
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(MeasureDimension, MeasureDimension));
        var root = (Border)template.FindName(PartName, presenter);
        await Assert.That(root.Width).IsEqualTo(WidthTwelve);
        template.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = WidthTwentyFour });
        await Assert.That(root.Width).IsEqualTo(WidthTwentyFour);
        var replacement = new DataTemplate { VisualTree = CreateRoot() };
        replacement.Resources[WidthKey] = WidthThirtySix;
        presenter.ContentTemplate = replacement;
        presenter.Measure(new(MeasureDimension, MeasureDimension));
        var replacementRoot = (Border)replacement.FindName(PartName, presenter);
        await Assert.That(replacementRoot.Width).IsEqualTo(WidthThirtySix);
        await Assert.That(double.IsNaN(root.Width)).IsTrue();
        template.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = WidthFortyEight });
        await Assert.That(replacementRoot.Width).IsEqualTo(WidthThirtySix);
    }

    /// <summary>Owner local and style resources precede its template before outer scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateLookupPreservesEachOwnersScopeOrder()
    {
        var template = new ControlTemplate(typeof(Control)) { VisualTree = CreateRoot() };
        template.Resources[WidthKey] = WidthTwelve;
        var style = new Style(typeof(Control));
        style.Resources[WidthKey] = WidthTwentyFour;
        var control = new Control { Template = template, Style = style };
        var parent = new Grid();
        parent.Resources[WidthKey] = WidthFortyEight;
        _ = parent.Children.Add(control);
        _ = control.ApplyTemplate();
        var root = (Border)template.FindName(PartName, control);
        await Assert.That(root.Width).IsEqualTo(WidthTwentyFour);
        control.Resources[WidthKey] = WidthThirtySix;
        await Assert.That(root.Width).IsEqualTo(WidthThirtySix);
        control.Resources.Clear();
        control.Style = null;
        await Assert.That(root.Width).IsEqualTo(WidthTwelve);
        root.Resources[WidthKey] = LocalWidth;
        await Assert.That(root.Width).IsEqualTo(LocalWidth);
    }

    /// <summary>Unrelated template merged changes preserve cached values, while hook permissions remain authoritative.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateMergedHookHonorsCachePermissionAndKeyFiltering()
    {
        var merged = new CountingDictionary { [WidthKey] = WidthTwelve };
        var template = new ControlTemplate(typeof(Control)) { VisualTree = CreateRoot() };
        template.Resources.MergedDictionaries.Add(merged);
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        var root = (Border)template.FindName(PartName, control);
        var initial = root.Width;
        var calls = merged.Calls;
        template.Resources.MergedDictionaries.Add(new ResourceDictionary { ["unrelated"] = UnrelatedWidth });
        await Assert.That(root.Width).IsEqualTo(initial);
        await Assert.That(merged.Calls).IsEqualTo(calls);
        var volatileWinner = new CountingDictionary { Cache = false, [WidthKey] = WidthTwelve };
        template.Resources.MergedDictionaries.Add(volatileWinner);
        var first = root.Width;
        var firstCalls = volatileWinner.Calls;
        var second = root.Width;
        await Assert.That(second > first).IsTrue();
        await Assert.That(volatileWinner.Calls > firstCalls).IsTrue();
    }

    /// <summary>Resource misses and expression scope capture do not allocate template dictionaries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingResourcesRemainUnmaterialized()
    {
        var template = new ControlTemplate(typeof(Control)) { VisualTree = CreateRoot() };
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        var root = (Border)template.FindName(PartName, control);
        _ = root.Width;
        _ = root.TryFindResource("missing");
        await Assert.That(((IQueryAmbient)template).IsAmbientPropertyAvailable(nameof(FrameworkTemplate.Resources))).IsFalse();
    }

    /// <summary>Creates a canonical dynamic-resource factory definition.</summary>
    /// <returns>The named root factory.</returns>
    private static FrameworkElementFactory CreateRoot()
    {
        var factory = new FrameworkElementFactory(typeof(Border), PartName);
        factory.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        return factory;
    }

    /// <summary>Counts actual resource materializations and exposes cache permission.</summary>
    private sealed class CountingDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets whether the result may be retained.</summary>
        internal bool Cache { get; set; } = true;

        /// <summary>Gets the actual materialization count.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            canCache = Cache;
            if (!Equals(key, WidthKey))
            {
                return;
            }

            Calls++;
            value = (double)Calls;
        }
    }
}

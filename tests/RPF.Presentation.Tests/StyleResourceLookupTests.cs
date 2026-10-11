// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks style resource ordering, implicit selection and live scope invalidation.</summary>
[NotInParallel] // Resource mutations in other fixtures invalidate the process-wide resource generation.
public sealed class StyleResourceLookupTests
{
    /// <summary>The key shared by scope precedence fixtures.</summary>
    private const string AccentKey = "accent";

    /// <summary>The value supplied by a style dictionary.</summary>
    private const string StyleValue = "style";

    /// <summary>The value supplied by a parent dictionary.</summary>
    private const string ParentValue = "parent";

    /// <summary>The value supplied by a local dictionary.</summary>
    private const string LocalValue = "local";

    /// <summary>The selected style resource name.</summary>
    private const string SelectedName = "selected";

    /// <summary>The dynamic width resource key.</summary>
    private const string WidthKey = "width";

    /// <summary>The original dynamic resource value.</summary>
    private const double InitialResourceValue = 10D;

    /// <summary>The replacement dynamic resource value.</summary>
    private const double ChangedResourceValue = 20D;

    /// <summary>The derived style's overriding resource value.</summary>
    private const double DerivedResourceValue = 30D;

    /// <summary>A value assigned under an unrelated resource key.</summary>
    private const double UnrelatedResourceValue = 2D;

    /// <summary>Each owner's local dictionary precedes its style and then its parent's scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementLocalAndStyleScopesPrecedeParentScopes()
    {
        var style = new Style(typeof(FrameworkElement));
        style.Resources[AccentKey] = StyleValue;
        var child = new FrameworkElement { Style = style };
        var parent = new Grid();
        _ = parent.Children.Add(child);
        parent.Resources[AccentKey] = ParentValue;
        await Assert.That(child.FindResource(AccentKey)).IsEqualTo(StyleValue);
        child.Resources[AccentKey] = LocalValue;
        await Assert.That(child.FindResource(AccentKey)).IsEqualTo(LocalValue);
        child.Resources.Clear();
        child.Style = null;
        await Assert.That(child.FindResource(AccentKey)).IsEqualTo(ParentValue);
    }

    /// <summary>Explicit content styles contribute resources before the next document scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentLocalAndStyleScopesPrecedeParentScopes()
    {
        var style = new Style(typeof(Run));
        style.Resources[AccentKey] = StyleValue;
        var run = new Run { Style = style };
        var paragraph = new Paragraph(run);
        paragraph.Resources[AccentKey] = ParentValue;
        await Assert.That(run.FindResource(AccentKey)).IsEqualTo(StyleValue);
        run.Resources[AccentKey] = LocalValue;
        await Assert.That(run.FindResource(AccentKey)).IsEqualTo(LocalValue);
        run.Resources.Clear();
        run.Style = null;
        await Assert.That(run.FindResource(AccentKey)).IsEqualTo(ParentValue);
    }

    /// <summary>Derived nulls count as hits while absent keys continue through BasedOn.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedNullShadowsBaseAndParentWhileMissingKeysUseBase()
    {
        var inherited = new Style(typeof(FrameworkElement));
        inherited.Resources["null"] = "base";
        inherited.Resources["fallback"] = "inherited";
        var style = new Style(typeof(FrameworkElement), inherited);
        style.Resources["null"] = null!;
        var child = new FrameworkElement { Style = style };
        var parent = new Grid();
        _ = parent.Children.Add(child);
        parent.Resources["null"] = ParentValue;
        await Assert.That(child.FindResource("null")).IsNull();
        await Assert.That(child.FindResource("fallback")).IsEqualTo("inherited");
    }

    /// <summary>Implicit selection excludes its own style but includes ancestor style resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStyleUsesAncestorStyleAndDoesNotSelectItsOwnReplacement()
    {
        var poison = new Style(typeof(FrameworkElement));
        var selected = new Style(typeof(FrameworkElement));
        selected.Resources[typeof(FrameworkElement)] = poison;
        selected.Resources[AccentKey] = SelectedName;
        var parentStyle = new Style(typeof(Grid));
        parentStyle.Resources[typeof(FrameworkElement)] = selected;
        var parent = new Grid { Style = parentStyle };
        var child = new FrameworkElement();
        _ = parent.Children.Add(child);
        await Assert.That(ReferenceEquals(child.Style, selected)).IsTrue();
        await Assert.That(child.FindResource(AccentKey)).IsEqualTo(SelectedName);
        await Assert.That(ReferenceEquals(child.Style, selected)).IsTrue();
    }

    /// <summary>Resource probing leaves empty style dictionaries unmaterialized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingLookupDoesNotMaterializeStyleOrBaseResources()
    {
        var inherited = new Style(typeof(FrameworkElement));
        var style = new Style(typeof(FrameworkElement), inherited);
        var element = new FrameworkElement { Style = style };
        _ = element.TryFindResource("absent");
        await Assert.That(((System.Windows.Markup.IQueryAmbient)style).IsAmbientPropertyAvailable(nameof(Style.Resources))).IsFalse();
        await Assert.That(((System.Windows.Markup.IQueryAmbient)inherited).IsAmbientPropertyAvailable(nameof(Style.Resources))).IsFalse();
    }

    /// <summary>A merged winner's noncacheable hook remains authoritative through style lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceRespectsMergedStyleWinnerCachePermission()
    {
        var merged = new CountingDictionary { Cache = false };
        merged[WidthKey] = 1D;
        var style = new Style(typeof(FrameworkElement));
        style.Resources.MergedDictionaries.Add(merged);
        var element = new FrameworkElement { Style = style };
        element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        var first = element.Width;
        var second = element.Width;
        await Assert.That(second > first).IsTrue();
    }

    /// <summary>Style merged scopes invalidate matching dynamic references, including BasedOn scopes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceTracksDerivedAndBaseMergedScopeMutations()
    {
        var inherited = new Style(typeof(FrameworkElement));
        inherited.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = InitialResourceValue });
        var style = new Style(typeof(FrameworkElement), inherited);
        var element = new FrameworkElement { Style = style };
        element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        await Assert.That(element.Width).IsEqualTo(InitialResourceValue);
        inherited.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = ChangedResourceValue });
        await Assert.That(element.Width).IsEqualTo(ChangedResourceValue);
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = DerivedResourceValue });
        await Assert.That(element.Width).IsEqualTo(DerivedResourceValue);
        style.Resources.MergedDictionaries.Clear();
        await Assert.That(element.Width).IsEqualTo(ChangedResourceValue);
    }

    /// <summary>Content dynamic references capture explicit style dictionaries in their scope snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentDynamicResourceTracksStyleMergedScopeChanges()
    {
        var style = new Style(typeof(Run));
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { ["size"] = InitialResourceValue });
        var run = new Run { Style = style };
        run.SetResourceReference(TextElement.FontSizeProperty, "size");
        await Assert.That(run.FontSize).IsEqualTo(InitialResourceValue);
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { ["size"] = ChangedResourceValue });
        await Assert.That(run.FontSize).IsEqualTo(ChangedResourceValue);
    }

    /// <summary>A style-valued dynamic reference skips its starting style and observes ancestor style changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicStyleReferenceSkipsOwnStyleAndTracksAncestorStyleScopes()
    {
        var poison = new Style(typeof(FrameworkElement));
        var first = new Style(typeof(FrameworkElement));
        first.Resources[SelectedName] = poison;
        var second = new Style(typeof(FrameworkElement));
        var parentStyle = new Style(typeof(Grid));
        parentStyle.Resources.MergedDictionaries.Add(new ResourceDictionary { [SelectedName] = first });
        var parent = new Grid { Style = parentStyle };
        var child = new FrameworkElement();
        _ = parent.Children.Add(child);

        // A separate style mutation makes the owner's resource generation stale before admission.
        _ = new Style(typeof(FrameworkElement));
        child.SetResourceReference(FrameworkElement.StyleProperty, SelectedName);
        await Assert.That(ReferenceEquals(child.ReadLocalValue(FrameworkElement.StyleProperty), DependencyProperty.UnsetValue)).IsFalse();
        await Assert.That(ReferenceEquals(child.Style, first)).IsTrue();
        parentStyle.Resources.MergedDictionaries.Add(new ResourceDictionary { [SelectedName] = second });
        await Assert.That(ReferenceEquals(child.Style, second)).IsTrue();
    }

    /// <summary>Unrelated key changes do not evict a style dictionary's cached dynamic result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnrelatedStyleMergedMutationPreservesCachedResource()
    {
        var dictionary = new CountingDictionary();
        dictionary[WidthKey] = 1D;
        var style = new Style(typeof(FrameworkElement));
        style.Resources.MergedDictionaries.Add(dictionary);
        var element = new FrameworkElement { Style = style };
        element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        var first = element.Width;
        var calls = dictionary.Calls;
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { ["unrelated"] = UnrelatedResourceValue });
        await Assert.That(element.Width).IsEqualTo(first);
        await Assert.That(dictionary.Calls).IsEqualTo(calls);
    }

    /// <summary>An implicit style hook can query the same owner without recursive style selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStyleSelectionFencesReentrantPublicStyleReads()
    {
        var dictionary = new ReentrantDictionary();
        var selected = new Style(typeof(FrameworkElement));
        dictionary[typeof(FrameworkElement)] = selected;
        var element = new FrameworkElement { Resources = dictionary };
        dictionary.Callback = () => _ = element.Style;
        await Assert.That(ReferenceEquals(element.Style, selected)).IsTrue();
        await Assert.That(dictionary.CallbackCalls).IsEqualTo(1);
    }

    /// <summary>Scope capture preserves callback writes and retires replaced expressions.</summary>
    /// <param name="keepExpression">Whether the callback changes only the current effective value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ScopeCapturePreservesNewerCurrentOrLocalReplacement(bool keepExpression)
    {
        var (element, style, dictionary) = CreateImplicitLookupOwner();
        dictionary.CallbackReady = () => element.GetLocalExpression(FrameworkElement.WidthProperty) is Expression;
        dictionary.Callback = () =>
        {
            dictionary.Cache = true;
            if (keepExpression)
            {
                element.SetCurrentValue(FrameworkElement.WidthProperty, ChangedResourceValue);
                return;
            }

            element.Width = ChangedResourceValue;
        };
        element.SetResourceReference(FrameworkElement.WidthProperty, WidthKey);
        await Assert.That(element.Width).IsEqualTo(ChangedResourceValue);
        await Assert.That(element.GetLocalExpression(FrameworkElement.WidthProperty) is Expression).IsEqualTo(keepExpression);
        await Assert.That(element.ReadLocalValue(FrameworkElement.WidthProperty)).IsEqualTo(ChangedResourceValue);
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = DerivedResourceValue });
        await Assert.That(element.Width).IsEqualTo(keepExpression ? DerivedResourceValue : ChangedResourceValue);
    }

    /// <summary>Builds an initialized owner whose scope capture selects an implicit style through a hook.</summary>
    /// <returns>The owner, its selected style and the hook dictionary.</returns>
    private static (FrameworkElement Element, Style Style, ReentrantDictionary Dictionary) CreateImplicitLookupOwner()
    {
        var style = new Style(typeof(FrameworkElement));
        style.Resources.MergedDictionaries.Add(new ResourceDictionary { [WidthKey] = InitialResourceValue });
        var dictionary = new ReentrantDictionary { Cache = false, [typeof(FrameworkElement)] = style };
        var element = new FrameworkElement { Resources = dictionary };
        _ = element.Width;
        return (element, style, dictionary);
    }

    /// <summary>Runs one callback while an implicit style resource is being selected.</summary>
    private sealed class ReentrantDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets whether the current implicit selection may be cached.</summary>
        internal bool Cache { get; set; } = true;

        /// <summary>Gets or sets the one-shot lookup callback.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets or sets the attachment condition required before invoking the callback.</summary>
        internal Func<bool>? CallbackReady { get; set; }

        /// <summary>Gets the number of callbacks run.</summary>
        internal int CallbackCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            canCache = Cache;
            if (Callback is not { } callback || CallbackReady?.Invoke() == false)
            {
                return;
            }

            Callback = null;
            CallbackCalls++;
            callback();
        }
    }

    /// <summary>Transforms width requests to reveal each actual source lookup.</summary>
    private sealed class CountingDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets whether consumers may retain a hook result.</summary>
        internal bool Cache { get; set; } = true;

        /// <summary>Gets the width lookup count.</summary>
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

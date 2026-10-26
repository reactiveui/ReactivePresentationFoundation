// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks implicit content styles through real document ownership and public value APIs.</summary>
[NotInParallel] // Resource generation and application activation are process-wide.
public sealed partial class FrameworkContentElementImplicitStyleTests
{
    /// <summary>The initial setter value.</summary>
    private const double FirstSize = 21D;

    /// <summary>The replacement setter value.</summary>
    private const double SecondSize = 27D;

    /// <summary>The dynamic style resource key.</summary>
    private const string StyleKey = "content-style";

    /// <summary>The dynamic formatting resource key.</summary>
    private const string SizeKey = "content-size";

    /// <summary>Only the exact runtime key selects an implicit style and setters apply before Style is read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactTypeKeyAppliesSettersAndMatchesDependencyPropertyRead()
    {
        var run = new Run();
        run.Resources[typeof(TextElement)] = CreateStyle(SecondSize);
        var initial = run.FontSize;
        var selected = CreateStyle(FirstSize);
        run.Resources[typeof(Run)] = selected;
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
        await Assert.That(ReferenceEquals(run.Style, selected)).IsTrue();
        await Assert.That(ReferenceEquals(run.GetValue(FrameworkContentElement.StyleProperty), selected)).IsTrue();
        await Assert.That(run.HasLocalValue(FrameworkContentElement.StyleProperty)).IsFalse();
        run.Resources.Remove(typeof(Run));
        await Assert.That(run.FontSize).IsEqualTo(initial);
    }

    /// <summary>Ancestor style BasedOn resources participate, while the selected style cannot select itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorStyleBasedOnContributesWithoutOwnStyleRecursion()
    {
        var selected = CreateStyle(FirstSize);
        selected.Resources[typeof(Run)] = CreateStyle(SecondSize);
        var inherited = new Style(typeof(Paragraph));
        inherited.Resources[typeof(Run)] = selected;
        var paragraph = new Paragraph { Style = new(typeof(Paragraph), inherited) };
        var run = new Run();
        paragraph.Inlines.Add(run);
        await Assert.That(ReferenceEquals(run.Style, selected)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
        var nearer = CreateStyle(SecondSize);
        paragraph.Resources[typeof(Run)] = nearer;
        await Assert.That(ReferenceEquals(run.Style, nearer)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
    }

    /// <summary>Explicit null and explicit styles suppress implicit selection until the local value is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitNullAndStyleRetainLocalPriorityUntilClear()
    {
        var run = new Run();
        var initial = run.FontSize;
        var implicitStyle = CreateStyle(FirstSize);
        run.Resources[typeof(Run)] = implicitStyle;
        run.Style = null;
        await Assert.That(run.Style).IsNull();
        await Assert.That(run.GetValue(FrameworkContentElement.StyleProperty)).IsNull();
        await Assert.That(run.FontSize).IsEqualTo(initial);
        run.Style = CreateStyle(SecondSize);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        run.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(ReferenceEquals(run.Style, implicitStyle)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
    }

    /// <summary>Resource replacement and actual document reparenting select new setter layers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementAndReparentingRefreshSelectedStyle()
    {
        var run = new Run();
        var first = new Paragraph(run);
        first.Resources[typeof(Run)] = CreateStyle(FirstSize);
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
        first.Resources[typeof(Run)] = CreateStyle(SecondSize);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        _ = first.Inlines.Remove(run);
        var second = new Paragraph(run);
        second.Resources[typeof(Run)] = CreateStyle(FirstSize);
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
    }

    /// <summary>A hook's newer local style or null replaces its obsolete implicit lookup result.</summary>
    /// <param name="useNull">Whether the newer local value is null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LookupHookPreservesNewerLocalSelection(bool useNull)
    {
        var dictionary = new HookDictionary { [typeof(Run)] = CreateStyle(FirstSize) };
        var run = new Run { Resources = dictionary };
        var replacement = useNull ? null : CreateStyle(SecondSize);
        dictionary.Callback = () => run.Style = replacement;
        await Assert.That(ReferenceEquals(run.Style, replacement)).IsTrue();
        await Assert.That(ReferenceEquals(run.GetValue(FrameworkContentElement.StyleProperty), replacement)).IsTrue();
        if (useNull)
        {
            return;
        }

        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
    }

    /// <summary>Reentrant reads cannot recurse and a throwing hook releases the selection guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantAndThrowingHooksReleaseLookupGuard()
    {
        var selected = CreateStyle(FirstSize);
        var dictionary = new HookDictionary { [typeof(Run)] = selected };
        var run = new Run { Resources = dictionary };
        dictionary.Callback = () => _ = run.Style;
        await Assert.That(ReferenceEquals(run.Style, selected)).IsTrue();
        dictionary.Callback = static () => throw new InvalidOperationException(StyleKey);
        await Assert.That(() => _ = run.Style).Throws<InvalidOperationException>();
        await Assert.That(ReferenceEquals(run.Style, selected)).IsTrue();
    }

    /// <summary>A local resource expression keeps priority and applies each accepted style's setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicLocalStyleSurvivesImplicitStylePublication()
    {
        var run = new Run();
        run.Resources[typeof(Run)] = CreateStyle(FirstSize);
        run.Resources[StyleKey] = CreateStyle(SecondSize);
        run.SetResourceReference(FrameworkContentElement.StyleProperty, StyleKey);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        var replacement = CreateStyle(FirstSize);
        run.Resources[StyleKey] = replacement;
        await Assert.That(ReferenceEquals(run.Style, replacement)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
    }

    /// <summary>Scope capture selects implicit style resources without retiring the pending local expression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicFormattingUsesImplicitStyleResourceScope()
    {
        var selected = CreateStyle(FirstSize);
        selected.Resources.MergedDictionaries.Add(new ResourceDictionary { [SizeKey] = SecondSize });
        var run = new Run();
        run.Resources[typeof(Run)] = selected;
        run.SetResourceReference(TextElement.FontSizeProperty, SizeKey);
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
        selected.Resources.MergedDictionaries.Add(new ResourceDictionary { [SizeKey] = FirstSize });
        await Assert.That(run.FontSize).IsEqualTo(FirstSize);
    }

    /// <summary>Application resources provide the last implicit scope and a local null shadows that scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationScopeAndFoundNullHaveDistinctPrecedence()
    {
        var result = await OnApplicationOwner(static () =>
        {
            var application = new Application();
            PresentationRuntime.ActivateApplication(application);
            try
            {
                var selected = CreateStyle(FirstSize);
                application.Resources[typeof(Run)] = selected;
                var run = new Run();
                var inherited = ReferenceEquals(run.Style, selected);
                run.Resources[typeof(Run)] = null!;
                var shadowed = run.Style is null;
                run.Resources.Remove(typeof(Run));
                return (inherited, shadowed, restored: ReferenceEquals(run.Style, selected));
            }
            finally
            {
                application.Resources.Clear();
                application.Shutdown();
            }
        });
        await Assert.That(result.inherited).IsTrue();
        await Assert.That(result.shadowed).IsTrue();
        await Assert.That(result.restored).IsTrue();
    }

    /// <summary>Missing and null implicit resources retain the native metadata style default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingResourceAndFoundNullRetainMetadataStyle()
    {
        var content = new MetadataContent();
        await Assert.That(ReferenceEquals(content.Style, MetadataContent.DefaultStyle)).IsTrue();
        content.Resources[typeof(MetadataContent)] = null!;
        await Assert.That(ReferenceEquals(content.Style, MetadataContent.DefaultStyle)).IsTrue();
        await Assert.That(ReferenceEquals(content.GetValue(FrameworkContentElement.StyleProperty), MetadataContent.DefaultStyle)).IsTrue();
        content.Resources.Remove(typeof(MetadataContent));
        await Assert.That(ReferenceEquals(content.Style, MetadataContent.DefaultStyle)).IsTrue();
    }

    /// <summary>Sealing callbacks can supersede an implicit candidate before its identity or setters publish.</summary>
    /// <param name="mutation">The context change made by the sealing callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("replace")]
    [Arguments("remove")]
    [Arguments("local-null")]
    [Arguments("reparent")]
    public async Task SealingCallbackUsesCurrentStyleSelection(string mutation)
    {
        var run = new Run();
        var initial = run.FontSize;
        var parent = new Paragraph(run);
        var destination = new Paragraph();
        var replacement = CreateStyle(SecondSize);
        destination.Resources[typeof(Run)] = replacement;
        var obsolete = CreateStyle(FirstSize);
        obsolete.Resources[StyleKey] = new CallbackResource
        {
            OnFreeze = () =>
            {
                if (mutation == "replace")
                {
                    parent.Resources[typeof(Run)] = replacement;
                    return;
                }

                if (mutation == "remove")
                {
                    parent.Resources.Remove(typeof(Run));
                    return;
                }

                if (mutation == "local-null")
                {
                    run.Style = null;
                    return;
                }

                _ = parent.Inlines.Remove(run);
                destination.Inlines.Add(run);
            },
        };
        parent.Resources[typeof(Run)] = obsolete;

        var actualSize = run.FontSize;
        var expected = mutation is "replace" or "reparent" ? replacement : null;
        await Assert.That(actualSize).IsEqualTo(expected is null ? initial : SecondSize);
        await Assert.That(ReferenceEquals(run.Style, expected)).IsTrue();
        await Assert.That(ReferenceEquals(run.GetValue(FrameworkContentElement.StyleProperty), expected)).IsTrue();
    }

    /// <summary>A setter callback's new local style stops the obsolete style's remaining setters.</summary>
    /// <param name="useNull">Whether the callback removes all style setters with local null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetterCallbackStopsObsoleteRemainingSetters(bool useNull)
    {
        var content = new CallbackContent();
        var obsolete = new Style(typeof(CallbackContent));
        obsolete.Setters.Add(new Setter(CallbackContent.FirstProperty, FirstSize));
        obsolete.Setters.Add(new Setter(CallbackContent.SecondProperty, FirstSize));
        var replacement = new Style(typeof(CallbackContent));
        replacement.Setters.Add(new Setter(CallbackContent.FirstProperty, SecondSize));
        content.Resources[typeof(CallbackContent)] = obsolete;
        content.OnFirstChanged = () => content.Style = useNull ? null : replacement;

        var actual = content.GetValue(CallbackContent.FirstProperty);
        await Assert.That(actual).IsEqualTo(useNull ? 0D : SecondSize);
        await Assert.That(content.GetValue(CallbackContent.SecondProperty)).IsEqualTo(0D);
        await Assert.That(content.SawObsoleteSecondSetter).IsFalse();
        await Assert.That(ReferenceEquals(content.Style, useNull ? null : replacement)).IsTrue();
    }

    /// <summary>Deep implicit scope enumeration resolves each ancestor selection only once per generation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepScopeEnumerationCachesAncestorSelections()
    {
        const int depth = 64;
        var root = new Span();
        var leaf = root;
        for (var index = 0; index < depth; index++)
        {
            var child = new Span();
            leaf.Inlines.Add(child);
            leaf = child;
        }

        var dictionary = new CountingDictionary { [typeof(Span)] = null! };
        root.Resources = dictionary;
        _ = leaf.TryFindResource(StyleKey);
        var firstReads = dictionary.Reads;
        _ = leaf.TryFindResource(StyleKey);
        await Assert.That(firstReads <= depth + 1).IsTrue();
        await Assert.That(dictionary.Reads).IsEqualTo(firstReads);
    }

    /// <summary>An ancestor's noncacheable implicit style cannot make a descendant's selection cacheable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AncestorNoncacheableStyleRemainsLiveForDescendantSelection()
    {
        var first = CreateStyle(FirstSize);
        var second = CreateStyle(SecondSize);
        var firstScope = new Style(typeof(Span));
        firstScope.Resources[typeof(Run)] = first;
        var secondScope = new Style(typeof(Span));
        secondScope.Resources[typeof(Run)] = second;
        var dictionary = new CountingDictionary { [typeof(Span)] = firstScope, Cacheable = false };
        var parent = new Span { Resources = dictionary };
        var run = new Run();
        parent.Inlines.Add(run);
        await Assert.That(ReferenceEquals(run.Style, first)).IsTrue();
        dictionary.Replacement = secondScope;
        await Assert.That(ReferenceEquals(run.Style, second)).IsTrue();
        await Assert.That(run.FontSize).IsEqualTo(SecondSize);
    }

    /// <summary>Creates a run style with an observable formatting setter.</summary>
    /// <param name="size">The requested font size.</param>
    /// <returns>The new style.</returns>
    private static Style CreateStyle(double size)
    {
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(TextElement.FontSizeProperty, size));
        return style;
    }

    /// <summary>Counts actual dictionary value callbacks and can change their result without a dictionary mutation.</summary>
    private sealed class CountingDictionary : ResourceDictionary
    {
        /// <summary>Gets the number of actual value callbacks.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets or sets whether results permit caching.</summary>
        internal bool Cacheable { get; set; } = true;

        /// <summary>Gets or sets a callback result without advancing resource generations.</summary>
        internal Style? Replacement { get; set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            Reads++;
            canCache = Cacheable;
            if (Replacement is null)
            {
                return;
            }

            value = Replacement;
        }
    }

    /// <summary>Provides a nonnull Style metadata default for missing versus found-null tests.</summary>
    private sealed class MetadataContent : FrameworkContentElement
    {
        /// <summary>The metadata style retained when implicit lookup misses or returns null.</summary>
        internal static readonly Style DefaultStyle = new(typeof(MetadataContent));

        /// <summary>Installs the derived metadata before instances are created.</summary>
        static MetadataContent()
        {
            DefaultStyle.Seal();
            StyleProperty.OverrideMetadata(typeof(MetadataContent), new FrameworkPropertyMetadata(DefaultStyle));
        }
    }

    /// <summary>Exposes effective setter callbacks through ordinary dependency property publication.</summary>
    private sealed class CallbackContent : FrameworkContentElement
    {
        /// <summary>The first setter, which changes the selected style.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.RegisterAttached("First", typeof(double), typeof(CallbackContent), new(0D));

        /// <summary>The second setter, which must not publish an obsolete value.</summary>
        internal static readonly DependencyProperty SecondProperty = DependencyProperty.RegisterAttached("Second", typeof(double), typeof(CallbackContent), new(0D));

        /// <summary>Gets or sets the next first-setter callback.</summary>
        internal Action? OnFirstChanged { get; set; }

        /// <summary>Gets whether an obsolete second setter was observed.</summary>
        internal bool SawObsoleteSecondSetter { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (ReferenceEquals(e.Property, SecondProperty) && Equals(e.NewValue, FirstSize))
            {
                SawObsoleteSecondSetter = true;
            }

            if (!ReferenceEquals(e.Property, FirstProperty))
            {
                return;
            }

            var callback = OnFirstChanged;
            OnFirstChanged = null;
            callback?.Invoke();
        }
    }

    /// <summary>Runs a resource callback during Style's actual sealing phase.</summary>
    private sealed class CallbackResource : Freezable
    {
        /// <summary>Gets or sets the sealing callback.</summary>
        internal Action? OnFreeze { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CallbackResource();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return true;
            }

            OnFreeze?.Invoke();
            return true;
        }
    }

    /// <summary>Runs one callback from a dictionary value hook.</summary>
    private sealed class HookDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets the next lookup callback.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            canCache = false;
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.WindowsBase.Tests;

/// <summary>Certifies selected property producers at effective acceptance rather than raw admission.</summary>
public sealed class AcceptedValueSourceTests
{
    /// <summary>The actual raw input shared by equal-valued producers.</summary>
    private const int Input = 7;

    /// <summary>The distinct current input.</summary>
    private const int Current = 9;

    /// <summary>The application style producer.</summary>
    private const string StyleLayer = "style";

    /// <summary>All actual stored source layers and default producers retain their identity through current composition.</summary>
    /// <param name="layer">The actual raw producer.</param>
    /// <param name="expected">The canonical WPF source identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("default", BaseValueSource.Default)]
    [Arguments("local", BaseValueSource.Local)]
    [Arguments("parent-trigger", BaseValueSource.ParentTemplateTrigger)]
    [Arguments("template", BaseValueSource.ParentTemplate)]
    [Arguments("style-trigger", BaseValueSource.StyleTrigger)]
    [Arguments("template-trigger", BaseValueSource.TemplateTrigger)]
    [Arguments(StyleLayer, BaseValueSource.Style)]
    [Arguments("theme", BaseValueSource.DefaultStyle)]
    [Arguments("theme-trigger", BaseValueSource.DefaultStyleTrigger)]
    [Arguments("implicit", BaseValueSource.ImplicitStyleReference)]
    [Arguments("virtual-theme", BaseValueSource.DefaultStyle)]
    [Arguments("inherited", BaseValueSource.Inherited)]
    public async Task SelectedProducerSurvivesCurrentComposition(string layer, BaseValueSource expected)
    {
        var owner = new Owner();
        owner.Publish(layer);
        var accepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var source, out var flags);
        owner.SetCurrentValue(Owner.ValueProperty, Current);
        var currentAccepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var currentSource, out var currentFlags);
        var calls = owner.CoerceCalls;
        owner.Reject = true;
        var inspected = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var inspectedSource, out var inspectedFlags);

        await Assert.That(accepted).IsTrue();
        await Assert.That((BaseValueSource)source).IsEqualTo(expected);
        await Assert.That(flags.IsExpression).IsFalse();
        await Assert.That(currentAccepted).IsTrue();
        await Assert.That((BaseValueSource)currentSource).IsEqualTo(expected);
        await Assert.That(currentFlags.IsCurrent).IsTrue();
        await Assert.That(currentFlags.IsCoerced).IsTrue();
        await Assert.That(inspected).IsTrue();
        await Assert.That(inspectedSource).IsEqualTo(currentSource);
        await Assert.That(inspectedFlags).IsEqualTo(currentFlags);
        await Assert.That(owner.CoerceCalls).IsEqualTo(calls);
        var evaluations = 0;
        owner.InstallDeferredCurrentValueRequest(Owner.ValueProperty, () =>
        {
            evaluations++;
            return Current;
        });
        var deferredAccepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var deferredSource, out var deferredFlags);
        await Assert.That(deferredAccepted).IsTrue();
        await Assert.That(deferredSource).IsEqualTo(currentSource);
        await Assert.That(deferredFlags).IsEqualTo(currentFlags);
        await Assert.That(evaluations).IsEqualTo(0);
        await Assert.That(owner.CoerceCalls).IsEqualTo(calls);
    }

    /// <summary>A failed new raw winner cannot replace the source certificate of the accepted effective value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedRawWinnerRetainsAcceptedSourceUntilSuccessfulRefresh()
    {
        var owner = new Owner();
        owner.Publish(StyleLayer);
        owner.Reject = true;
        await Assert.That(() => owner.Publish("style-trigger")).Throws<InvalidOperationException>();
        var accepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var source, out _);
        owner.Reject = false;
        owner.Refresh();
        var refreshed = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var refreshedSource, out _);

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Style);
        await Assert.That(owner.SourceDuringRejection).IsEqualTo(BaseValueSourceInternal.Style);
        await Assert.That(refreshed).IsTrue();
        await Assert.That(refreshedSource).IsEqualTo(BaseValueSourceInternal.StyleTrigger);
    }

    /// <summary>Equal hidden raw changes and ordinary invalidations preserve the actually selected binding source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingSourceSurvivesHiddenLayerAndOrdinaryRefresh()
    {
        var owner = new Owner();
        _ = BindingOperations.SetBinding(owner, Owner.ValueProperty, new Binding(nameof(Source.Value)) { Source = new Source() });
        owner.Publish(StyleLayer);
        owner.Refresh();
        var accepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var source, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags.IsExpression).IsTrue();
        await Assert.That(flags.IsCurrent).IsFalse();
    }

    /// <summary>Nested accepted sources remain final after obsolete outer preparation unwinds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedAcceptedWriteSupersedesOuterCertificate()
    {
        var owner = new Owner();
        owner.Publish(StyleLayer);
        owner.Coercing = () => owner.SetValue(Owner.ValueProperty, Current);
        owner.Publish("style-trigger");
        var accepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var source, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags.IsExpression).IsFalse();
        await Assert.That(owner.GetValue(Owner.ValueProperty)).IsEqualTo(Current);
    }

    /// <summary>Template scalar expression tags survive refresh and are retired by literal replacement.</summary>
    /// <param name="masked">Whether a higher local input masks the initial expression transfer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateExpressionTagTracksItsActualRawProducer(bool masked)
    {
        var owner = new Owner();
        if (masked)
        {
            owner.SetValue(Owner.ValueProperty, Current);
        }

        var expression = new Expression(owner);
        owner.SetExpressionValue(Owner.ValueProperty, Input, expression, expression.BeginValueRequest(), true);
        var accepted = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var initialSource, out var initialFlags);
        if (masked)
        {
            owner.ClearValue(Owner.ValueProperty);
        }

        owner.Refresh();
        var refreshed = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var refreshedSource, out var refreshedFlags);
        owner.SetTemplateValue(Owner.ValueProperty, Input);
        var replaced = owner.TryReadAcceptedValueSource(Owner.ValueProperty, out var literalSource, out var literalFlags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(initialSource).IsEqualTo(masked ? BaseValueSourceInternal.Local : BaseValueSourceInternal.ParentTemplate);
        await Assert.That(initialFlags.IsExpression).IsEqualTo(!masked);
        await Assert.That(refreshed).IsTrue();
        await Assert.That(refreshedSource).IsEqualTo(BaseValueSourceInternal.ParentTemplate);
        await Assert.That(refreshedFlags.IsExpression).IsTrue();
        await Assert.That(replaced).IsTrue();
        await Assert.That(literalSource).IsEqualTo(BaseValueSourceInternal.ParentTemplate);
        await Assert.That(literalFlags.IsExpression).IsFalse();
    }

    /// <summary>Document fallback selects an actual formatting ancestor instead of a metadata default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentFallbackCertifiesInheritedSource()
    {
        var parent = new Span { DataContext = new() };
        var child = new Run();
        parent.Inlines.Add(child);
        child.CoerceValue(FrameworkContentElement.DataContextProperty);
        var accepted = child.TryReadAcceptedValueSource(FrameworkContentElement.DataContextProperty, out var source, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Inherited);
        await Assert.That(flags.IsExpression).IsFalse();
        await Assert.That(child.DataContext).IsSameReferenceAs(parent.DataContext);
    }

    /// <summary>The values a hyperlink takes from its theme style retain theme provenance independently of raw style slots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HyperlinkThemeStyleCertifiesThemeSource()
    {
        var link = new Hyperlink();
        _ = new Paragraph(link);
        link.CoerceValue(TextElement.ForegroundProperty);
        var accepted = link.TryReadAcceptedValueSource(TextElement.ForegroundProperty, out var source, out var flags);

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.ThemeStyle);
        await Assert.That(flags.IsExpression).IsFalse();
    }

    /// <summary>A binding mentor does not manufacture an inherited property entry, including in a frozen copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezableMentorDoesNotManufactureInheritedPropertyEntry()
    {
        var parent = new DependencyObject();
        parent.SetValue(MentorValue.InheritedProperty, Input);
        var child = new MentorValue();
        parent.SetValue(MentorValue.ChildProperty, child);
        child.CoerceValue(MentorValue.InheritedProperty);
        var accepted = child.TryReadAcceptedValueSource(MentorValue.InheritedProperty, out var source, out _);
        child.Freeze();
        var frozen = await Task.Run(() =>
        {
            var available = child.TryReadAcceptedValueSource(MentorValue.InheritedProperty, out var frozenSource, out var flags);
            return (available, frozenSource, flags.IsExpression);
        });

        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(child.GetValue(MentorValue.InheritedProperty)).IsEqualTo(0);
        await Assert.That(frozen.available).IsTrue();
        await Assert.That(frozen.frozenSource).IsEqualTo(source);
        await Assert.That(frozen.IsExpression).IsFalse();
    }

    /// <summary>Real attached-property inheritance follows the native tree's current-value propagation behavior.</summary>
    /// <param name="promoted">Whether a prior accepted local inheritable value permanently promoted the child.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InheritedTreeCurrentTransitionMatchesNative(bool promoted)
    {
        var parent = new StackPanel();
        parent.SetValue(InheritedElement.ValueProperty, Input);
        var child = new InheritedElement();
        _ = parent.Children.Add(child);
        if (promoted)
        {
            child.SetValue(InheritedElement.MarkerProperty, true);
            child.ClearValue(InheritedElement.MarkerProperty);
        }

        child.SetCurrentValue(InheritedElement.ValueProperty, Current);
        var accepted = child.TryReadAcceptedValueSource(InheritedElement.ValueProperty, out var source, out var flags);
        var effective = child.GetValue(InheritedElement.ValueProperty);

        await Assert.That(effective).IsEqualTo(promoted ? Current : Input);
        await Assert.That(accepted).IsTrue();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Inherited);
        await Assert.That(flags.IsCurrent).IsEqualTo(promoted);
        await Assert.That(child.LastNotified).IsEqualTo(Current);
        await Assert.That(child.ReadDuringNotification).IsEqualTo(effective);
    }

    /// <summary>An external fallback with no producer certificate must not be guessed to be a metadata default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UncertifiedFallbackRemainsUnavailableWithoutReevaluation()
    {
        var owner = new UncertifiedOwner();
        owner.Refresh();
        var calls = owner.FallbackCalls;
        var accepted = owner.TryReadAcceptedValueSource(UncertifiedOwner.ValueProperty, out var source, out var flags);

        await Assert.That(accepted).IsFalse();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Unknown);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(owner.FallbackCalls).IsEqualTo(calls);
        owner.InstallDeferredCurrentValueRequest(UncertifiedOwner.ValueProperty, static () => Current);
        await Assert.That(owner.TryReadAcceptedValueSource(UncertifiedOwner.ValueProperty, out var deferredSource, out _)).IsFalse();
        await Assert.That(deferredSource).IsEqualTo(BaseValueSourceInternal.Unknown);
        await Assert.That(owner.FallbackCalls).IsEqualTo(calls);
    }

    /// <summary>A real binding source with an equal layer value.</summary>
    private sealed class Source
    {
        /// <summary>Gets the binding input.</summary>
        public int Value => Input;
    }

    /// <summary>A concrete graph node whose inheritable property resolves through a genuine mentor.</summary>
    private sealed class MentorValue : Freezable
    {
        /// <summary>The actual inheritable identity.</summary>
        internal static readonly DependencyProperty InheritedProperty = DependencyProperty.RegisterAttached(
            "AcceptedMentorValue",
            typeof(int),
            typeof(MentorValue),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>The actual parent slot creating the inheritance context.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.RegisterAttached("AcceptedMentorChild", typeof(MentorValue), typeof(MentorValue));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new MentorValue();
    }

    /// <summary>The exact native oracle's attached inheritable property shape.</summary>
    private sealed class InheritedElement : FrameworkElement
    {
        /// <summary>The actual attached inherited identity.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
            "AcceptedTreeValue",
            typeof(int),
            typeof(InheritedElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits, Changed, static (_, value) => value));

        /// <summary>A separate inherited identity that promotes the native per-owner storage bit.</summary>
        internal static readonly DependencyProperty MarkerProperty = DependencyProperty.RegisterAttached(
            "AcceptedTreeMarker",
            typeof(bool),
            typeof(InheritedElement),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>Gets the actual prepared value reported to the property callback.</summary>
        internal object? LastNotified { get; private set; }

        /// <summary>Gets the independently accepted value visible from that property callback.</summary>
        internal object? ReadDuringNotification { get; private set; }

        /// <summary>Captures native notification identity independently of the accepted inherited read.</summary>
        /// <param name="owner">The actual owner, including ancestors of other types.</param>
        /// <param name="change">The prepared notification.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs change)
        {
            if (owner is not InheritedElement target)
            {
                return;
            }

            target.LastNotified = change.NewValue;
            target.ReadDuringNotification = target.GetValue(change.Property);
        }
    }

    /// <summary>An application extension whose arbitrary fallback cannot certify a canonical base source.</summary>
    private sealed class UncertifiedOwner : DependencyObject
    {
        /// <summary>The actual extension property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("UncertifiedSource", typeof(int), typeof(UncertifiedOwner), new(0));

        /// <summary>Gets the actual provider invocation count.</summary>
        internal int FallbackCalls { get; private set; }

        /// <summary>Refreshes the unclassified provider through actual storage acceptance.</summary>
        internal void Refresh() => InvalidateEffectiveValue(ValueProperty);

        /// <inheritdoc/>
        protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
        {
            FallbackCalls++;
            return Input;
        }
    }

    /// <summary>Exposes the actual raw producers and hostile metadata used by source selection.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>The actual tested property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("AcceptedSourceValue", typeof(int), typeof(Owner), new(0, null, Coerce));

        /// <summary>Gets or sets whether actual metadata rejects preparation.</summary>
        internal bool Reject { get; set; }

        /// <summary>Gets or sets one nested accepted metadata write.</summary>
        internal Action? Coercing { get; set; }

        /// <summary>Gets the prior source seen during rejected metadata preparation.</summary>
        internal BaseValueSourceInternal SourceDuringRejection { get; private set; }

        /// <summary>Gets the actual metadata invocation count.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Gets or sets whether the virtual theme supplies a value.</summary>
        private bool Theme { get; set; }

        /// <summary>Refreshes through the ordinary protected invalidation pipeline.</summary>
        internal void Refresh() => InvalidateEffectiveValue(ValueProperty);

        /// <summary>Publishes one actual precedence layer.</summary>
        /// <param name="layer">The exact producer to exercise.</param>
        internal void Publish(string layer)
        {
            Action publish = layer switch
            {
                "default" => Refresh,
                "local" => () => SetValue(ValueProperty, Input),
                "parent-trigger" => () => SetParentTemplateTriggerValue(ValueProperty, Input),
                "template" => () => SetTemplateValue(ValueProperty, Input),
                "style-trigger" => () => SetStyleTriggerValue(ValueProperty, Input),
                "template-trigger" => () => SetTemplateTriggerValue(ValueProperty, Input),
                StyleLayer => () => SetStyleValue(ValueProperty, Input),
                "theme" => () => SetStyleValue(ValueProperty, Input, BaseValueSourceInternal.ThemeStyle),
                "theme-trigger" => () => SetStyleValue(ValueProperty, Input, BaseValueSourceInternal.ThemeStyleTrigger),
                "implicit" => () => SetStyleValue(ValueProperty, Input, BaseValueSourceInternal.ImplicitReference),
                "virtual-theme" => PublishTheme,
                "inherited" => () => SetInheritedValue(ValueProperty, Input),
                _ => throw new ArgumentException("Unknown source.", nameof(layer)),
            };
            publish();
        }

        /// <inheritdoc/>
        protected override bool TryGetDefaultStyleValue(DependencyProperty dependencyProperty, out object? value)
        {
            value = Input;
            return Theme && ReferenceEquals(dependencyProperty, ValueProperty);
        }

        /// <summary>Captures metadata inspection before optionally rejecting or nesting.</summary>
        /// <param name="owner">The actual owner.</param>
        /// <param name="value">The proposed input.</param>
        /// <returns>The unchanged input.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (Owner)owner;
            target.CoerceCalls++;
            if (target.Reject)
            {
                _ = target.TryReadAcceptedValueSource(ValueProperty, out var source, out _);
                target.SourceDuringRejection = source;
                throw new InvalidOperationException("coercer");
            }

            var callback = target.Coercing;
            target.Coercing = null;
            callback?.Invoke();
            return value;
        }

        /// <summary>Enables the actual virtual theme producer before refreshing.</summary>
        private void PublishTheme()
        {
            Theme = true;
            Refresh();
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.WindowsBase.Tests;

/// <summary>Matches native ancestor entry contribution without inheriting metadata defaults.</summary>
public sealed class AncestorDefaultContributionTests
{
    /// <summary>The ancestor metadata default.</summary>
    private const int RootDefault = 1;

    /// <summary>The immediate descendant metadata default.</summary>
    private const int ChildDefault = 2;

    /// <summary>The final descendant metadata default.</summary>
    private const int LeafDefault = 3;

    /// <summary>The nonidentity metadata result.</summary>
    private const int Coerced = 5;

    /// <summary>The distinct current input.</summary>
    private const int Current = 9;

    /// <summary>The document owner's metadata default.</summary>
    private const int ContentDefault = 12;

    /// <summary>The Freezable owner's metadata default.</summary>
    private const int NodeDefault = 13;

    /// <summary>The first binding mentor input.</summary>
    private const int BindingInput = 23;

    /// <summary>The replacement binding mentor input.</summary>
    private const int ReplacementInput = 31;

    /// <summary>The four distinct equal-value source transitions in the style/local control.</summary>
    private const int ReplacementHookCount = 4;

    /// <summary>The local admission and clear source transitions.</summary>
    private const int LocalSourceHookCount = 2;

    /// <summary>The explicitly contributed formatting size.</summary>
    private const double FormattingSize = 10;

    /// <summary>The explicitly contributed formatting family.</summary>
    private const string FormattingFamily = "ContributionRoot";

    /// <summary>Reading an untouched ancestor default never turns it into an inherited entry.</summary>
    /// <param name="readParent">Whether the ancestor's default has been read normally.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UntouchedAncestorPreservesReceiverDefault(bool readParent)
    {
        var parent = new Root();
        var child = new Middle();
        _ = parent.Children.Add(child);
        if (readParent)
        {
            _ = parent.GetValue(Root.ValueProperty);
        }

        var getters = parent.GetterCalls;
        var coercers = parent.CoerceCalls;
        var source = child.ReadValueSource(Root.ValueProperty, out var flags);
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(parent.GetterCalls).IsEqualTo(getters);
        await Assert.That(parent.CoerceCalls).IsEqualTo(coercers);
        await Assert.That(child.GetValue(Root.ValueProperty)).IsEqualTo(ChildDefault);
    }

    /// <summary>Explicit local equality contributes while clear removes the contribution without value callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualLocalDefaultAndClearPropagateSourceWithoutValueCallbacks()
    {
        var parent = new Root();
        var child = new Middle();
        _ = parent.Children.Add(child);
        parent.SetValue(Root.ValueProperty, RootDefault);
        var inherited = child.GetValue(Root.ValueProperty);
        var inheritedSource = child.ReadValueSource(Root.ValueProperty, out _);
        parent.ClearValue(Root.ValueProperty);

        await Assert.That(inherited).IsEqualTo(RootDefault);
        await Assert.That(inheritedSource).IsEqualTo(BaseValueSourceInternal.Inherited);
        await Assert.That(child.GetValue(Root.ValueProperty)).IsEqualTo(ChildDefault);
        await Assert.That(child.ReadValueSource(Root.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(parent.MetadataCalls).IsEqualTo(0);
        await Assert.That(parent.PropertyHooks).IsEqualTo(LocalSourceHookCount);
        await Assert.That(parent.LastHookIsValueChange).IsFalse();
    }

    /// <summary>Equal-valued style and local entries preserve their distinct contribution sources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualStyleDefaultAndClearPropagateContribution()
    {
        var parent = new Root();
        var child = new Middle();
        _ = parent.Children.Add(child);
        var style = new Style(typeof(Root));
        style.Setters.Add(new Setter(Root.ValueProperty, RootDefault));
        parent.Style = style;
        var inherited = child.GetValue(Root.ValueProperty);
        parent.SetValue(Root.ValueProperty, RootDefault);
        parent.ClearValue(Root.ValueProperty);
        parent.Style = null;

        await Assert.That(inherited).IsEqualTo(RootDefault);
        await Assert.That(child.GetValue(Root.ValueProperty)).IsEqualTo(ChildDefault);
        await Assert.That(parent.MetadataCalls).IsEqualTo(0);
        await Assert.That(parent.PropertyHooks).IsEqualTo(ReplacementHookCount);
        await Assert.That(parent.LastHookIsValueChange).IsFalse();
    }

    /// <summary>A resource edit on another dispatcher cannot cancel an accepted source change.</summary>
    /// <param name="onClear">Whether to edit during clear instead of assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ResourceChangeDuringEqualLocalReplacementPreservesBothHooks(bool onClear)
    {
        const int hooksAfterAssignment = 2;
        const int hooksAfterClear = 3;
        var parent = new Root();
        var child = new Middle();
        _ = parent.Children.Add(child);
        var style = new Style(typeof(Root));
        style.Setters.Add(new Setter(Root.ValueProperty, RootDefault));
        parent.Style = style;

        parent.ChangeResources = !onClear;
        parent.SetValue(Root.ValueProperty, RootDefault);
        var localHooks = parent.PropertyHooks;
        var pendingAfterSet = parent.ChangeResources;
        parent.ChangeResources = onClear;
        parent.ClearValue(Root.ValueProperty);
        var pendingAfterClear = parent.ChangeResources;
        var restoredHooks = parent.PropertyHooks;
        var inherited = child.GetValue(Root.ValueProperty);
        parent.Style = null;

        await Assert.That(pendingAfterSet).IsFalse();
        await Assert.That(pendingAfterClear).IsFalse();
        await Assert.That(localHooks).IsEqualTo(hooksAfterAssignment);
        await Assert.That(restoredHooks).IsEqualTo(hooksAfterClear);
        await Assert.That(parent.PropertyHooks).IsEqualTo(ReplacementHookCount);
        await Assert.That(parent.MetadataCalls).IsEqualTo(0);
        await Assert.That(parent.LastHookIsValueChange).IsFalse();
        await Assert.That(inherited).IsEqualTo(RootDefault);
        await Assert.That(child.GetValue(Root.ValueProperty)).IsEqualTo(ChildDefault);
    }

    /// <summary>Default coercion and current modifiers contribute, but their flags are not copied to descendants.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiedDefaultsContributeAndRetirementRestoresChildDefault()
    {
        var parent = new Root();
        var child = new Middle();
        _ = parent.Children.Add(child);
        parent.Transform = true;
        parent.CoerceValue(Root.ValueProperty);
        var constrained = child.GetValue(Root.ValueProperty);
        parent.Transform = false;
        parent.CoerceValue(Root.ValueProperty);
        var unconstrained = child.GetValue(Root.ValueProperty);
        parent.SetCurrentValue(Root.ValueProperty, Current);
        var source = child.ReadValueSource(Root.ValueProperty, out var flags);
        var current = child.GetValue(Root.ValueProperty);
        parent.ClearValue(Root.ValueProperty);

        await Assert.That(constrained).IsEqualTo(Coerced);
        await Assert.That(unconstrained).IsEqualTo(ChildDefault);
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Inherited);
        await Assert.That(flags).IsEqualTo(default((bool, bool, bool, bool)));
        await Assert.That(current).IsEqualTo(Current);
        await Assert.That(child.GetValue(Root.ValueProperty)).IsEqualTo(ChildDefault);
    }

    /// <summary>Untouched intermediates and a new default-only parent never replace a descendant's own default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThreeGenerationsAndReparentingPreserveActualContribution()
    {
        var parent = new Root();
        var middle = new Middle();
        var leaf = new Leaf();
        _ = parent.Children.Add(middle);
        _ = middle.Children.Add(leaf);
        var initial = leaf.GetValue(Root.ValueProperty);
        parent.SetValue(Root.ValueProperty, RootDefault);
        var inherited = leaf.GetValue(Root.ValueProperty);
        parent.Children.Remove(middle);
        var replacement = new Root();
        _ = replacement.Children.Add(middle);
        var reparented = leaf.GetValue(Root.ValueProperty);
        middle.SetValue(Root.ValueProperty, ChildDefault);
        var localMiddle = leaf.GetValue(Root.ValueProperty);
        middle.ClearValue(Root.ValueProperty);

        await Assert.That(initial).IsEqualTo(LeafDefault);
        await Assert.That(inherited).IsEqualTo(RootDefault);
        await Assert.That(reparented).IsEqualTo(LeafDefault);
        await Assert.That(localMiddle).IsEqualTo(ChildDefault);
        await Assert.That(leaf.GetValue(Root.ValueProperty)).IsEqualTo(LeafDefault);
        await Assert.That(leaf.ReadValueSource(Root.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
    }

    /// <summary>Document fallback inherits explicit defaults and otherwise resolves the Run metadata default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentDefaultIsNotAnAncestorContribution()
    {
        _ = Root.ValueProperty;
        var span = new Span();
        var run = new Run();
        span.Inlines.Add(run);
        var initial = run.GetValue(Root.ValueProperty);
        span.SetValue(Root.ValueProperty, RootDefault);
        var inherited = run.GetValue(Root.ValueProperty);
        span.ClearValue(Root.ValueProperty);

        await Assert.That(initial).IsEqualTo(ContentDefault);
        await Assert.That(inherited).IsEqualTo(RootDefault);
        await Assert.That(run.GetValue(Root.ValueProperty)).IsEqualTo(ContentDefault);
        await Assert.That(run.ReadValueSource(Root.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
    }

    /// <summary>Native sticky storage promotion does not sever inherited formatting through an intermediate Bold.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PromotedIntermediateStillContributesAncestorFormatting()
    {
        var run = new Run("content");
        var bold = new Bold(run);
        var owner = new TextBlock(bold) { FontFamily = new(FormattingFamily), FontSize = FormattingSize };
        var middleSource = bold.ReadValueSource(TextElement.FontFamilyProperty, out _);

        await Assert.That(middleSource).IsEqualTo(BaseValueSourceInternal.Inherited);
        await Assert.That(run.FontFamily.Source).IsEqualTo(FormattingFamily);
        await Assert.That(run.FontSize).IsEqualTo(FormattingSize);
        await Assert.That(owner.FontSize).IsEqualTo(FormattingSize);
    }

    /// <summary>A Freezable uses a mentor for binding while direct property values retain its own defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezableMentorBindingIsSeparateFromDirectPropertyInheritance()
    {
        var mentor = new Root { DataContext = new Source(BindingInput) };
        mentor.SetValue(Root.ValueProperty, Coerced);
        var node = new Node();
        mentor.SetValue(Node.ChildProperty, node);
        var direct = node.GetValue(Root.ValueProperty);
        var context = node.GetValue(FrameworkElement.DataContextProperty);
        _ = BindingOperations.SetBinding(node, Node.TargetProperty, new Binding(nameof(Source.Value)));
        var initial = node.GetValue(Node.TargetProperty);
        mentor.DataContext = new Source(ReplacementInput);

        await Assert.That(direct).IsEqualTo(NodeDefault);
        await Assert.That(context).IsNull();
        await Assert.That(initial).IsEqualTo(BindingInput);
        await Assert.That(node.GetValue(Node.TargetProperty)).IsEqualTo(ReplacementInput);
        await Assert.That(node.ReadValueSource(Root.ValueProperty, out _)).IsEqualTo(BaseValueSourceInternal.Default);
        await Assert.That(node.ReadValueSource(Node.TargetProperty, out var flags)).IsEqualTo(BaseValueSourceInternal.Local);
        await Assert.That(flags.IsExpression).IsTrue();
    }

    /// <summary>A binding source whose replacement is observed through the mentor.</summary>
    /// <param name="value">The actual input.</param>
    private sealed class Source(int value)
    {
        /// <summary>Gets the actual input.</summary>
        public int Value { get; } = value;
    }

    /// <summary>The native oracle's inherited entry owner and callback counters.</summary>
    private class Root : StackPanel
    {
        /// <summary>The inherited identity with an explicit ancestor default.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
            "AncestorContributionValue",
            typeof(int),
            typeof(Root),
            new FrameworkPropertyMetadata(RootDefault, FrameworkPropertyMetadataOptions.Inherits, Changed, Coerce));

        /// <summary>Initializes static members of the <see cref="Root"/> class.</summary>
        static Root()
        {
            _ = ValueProperty.AddOwner(typeof(Run), new FrameworkPropertyMetadata(ContentDefault, FrameworkPropertyMetadataOptions.Inherits));
            _ = ValueProperty.AddOwner(typeof(Node), new FrameworkPropertyMetadata(NodeDefault, FrameworkPropertyMetadataOptions.Inherits));
        }

        /// <summary>Gets or sets whether to edit resources on another dispatcher during the next coercion.</summary>
        internal bool ChangeResources { get; set; }

        /// <summary>Gets or sets whether metadata transforms the default.</summary>
        internal bool Transform { get; set; }

        /// <summary>Gets application getter calls for this identity.</summary>
        internal int GetterCalls { get; private set; }

        /// <summary>Gets actual coercer calls for this identity.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Gets value-change metadata callbacks.</summary>
        internal int MetadataCalls { get; private set; }

        /// <summary>Gets protected property-hook calls, including source-only transitions.</summary>
        internal int PropertyHooks { get; private set; }

        /// <summary>Gets the last protected hook's value-change flag.</summary>
        internal bool LastHookIsValueChange { get; private set; }

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            if (ReferenceEquals(dp, ValueProperty))
            {
                GetterCalls++;
            }

            return base.GetValueCore(dp);
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (ReferenceEquals(e.Property, ValueProperty))
            {
                PropertyHooks++;
                LastHookIsValueChange = e.IsValueChange;
            }

            base.OnPropertyChanged(e);
        }

        /// <summary>Counts only actual value-change metadata callbacks.</summary>
        /// <param name="owner">The actual owner.</param>
        /// <param name="change">The effective change.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs change)
        {
            if (owner is not Root root)
            {
                return;
            }

            root.MetadataCalls++;
        }

        /// <summary>Counts the actual coercer while preserving defaults on other owners.</summary>
        /// <param name="owner">The actual owner.</param>
        /// <param name="value">The input.</param>
        /// <returns>The input or a distinct metadata result.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            if (owner is not Root root)
            {
                return value;
            }

            if (root.ChangeResources)
            {
                root.ChangeResources = false;
                var worker = new Thread(static () => new StackPanel().Resources["unrelated"] = true);
                worker.Start();
                worker.Join();
            }

            root.CoerceCalls++;
            return root.Transform ? Coerced : value;
        }
    }

    /// <summary>The native immediate descendant metadata shape.</summary>
    private class Middle : Root
    {
        /// <summary>Initializes static members of the <see cref="Middle"/> class.</summary>
        static Middle() => ValueProperty.OverrideMetadata(typeof(Middle), new FrameworkPropertyMetadata(ChildDefault));
    }

    /// <summary>The native final descendant metadata shape.</summary>
    private sealed class Leaf : Middle
    {
        /// <summary>Initializes static members of the <see cref="Leaf"/> class.</summary>
        static Leaf() => ValueProperty.OverrideMetadata(typeof(Leaf), new FrameworkPropertyMetadata(LeafDefault));
    }

    /// <summary>The Freezable mentor target with an independent owner default.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>The actual owner slot creating the mentor context.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.RegisterAttached("AncestorContributionChild", typeof(Node), typeof(Node));

        /// <summary>The actual binding target.</summary>
        internal static readonly DependencyProperty TargetProperty = DependencyProperty.Register("AncestorContributionTarget", typeof(int), typeof(Node), new(0));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();
    }
}

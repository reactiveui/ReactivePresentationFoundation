// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises mixed path ownership and current-item policy with injected accessors.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>The first item text.</summary>
    private const string FirstText = "first";

    /// <summary>The second item text.</summary>
    private const string SecondText = "second";

    /// <summary>The edited item text.</summary>
    private const string EditedText = "edited";

    /// <summary>The exact root property, deliberately lacking a CLR wrapper.</summary>
    private static readonly DependencyProperty ChildProperty = DependencyProperty.RegisterAttached("ParameterizedChild", typeof(object), typeof(BindingPathParameterTests), new(null));

    /// <summary>Every replaced layer retires its descriptor and plain-property subscriptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedDependencyPropertyInfoDescriptorAndPlainPathRetiresOldOwners()
    {
        var oldLeaf = new TextBlock { Text = "old" };
        var newLeaf = new TextBlock { Text = "new" };
        var oldNode = new DescriptorNode(oldLeaf);
        var newNode = new DescriptorNode(newLeaf);
        var root = new DependencyObject();
        root.SetValue(ChildProperty, new Branch(oldNode));
        var target = new TextBox();
        var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = root,
            Path = new("(0).(1).(2).Text", ChildProperty, typeof(Branch).GetProperty(nameof(Branch.Next))!, new NodeDescriptor()),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        var initial = target.Text;
        var oldSubscribed = oldNode.Subscribers;
        oldLeaf.Text = "old-live";
        var live = target.Text;
        root.SetValue(ChildProperty, new Branch(newNode));
        oldLeaf.Text = "obsolete";
        oldNode.Value = new TextBlock { Text = "obsolete-node" };
        var replaced = target.Text;
        var oldRetained = oldNode.Subscribers;
        var newSubscribed = newNode.Subscribers;
        var owner = expression.ResolvedSource;
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        var written = newLeaf.Text;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);
        await Assert.That(initial).IsEqualTo("old");
        await Assert.That(live).IsEqualTo("old-live");
        await Assert.That(replaced).IsEqualTo("new");
        await Assert.That(oldSubscribed).IsEqualTo(1);
        await Assert.That(oldRetained).IsEqualTo(0);
        await Assert.That(newSubscribed).IsEqualTo(1);
        await Assert.That(owner).IsSameReferenceAs(newLeaf);
        await Assert.That(written).IsEqualTo(EditedText);
        await Assert.That(newNode.Subscribers).IsEqualTo(0);
    }

    /// <summary>Slash selects a current item before reading the exact injected accessor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParameterizedSlashPreservesCurrentItemPolicy()
    {
        var first = new TextBlock { Text = FirstText };
        var second = new TextBlock { Text = SecondText };
        var rows = new ObservableCollection<TextBlock> { first, second };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = rows,
            Path = new("/(0)", TextBlock.TextProperty),
            FallbackValue = "missing",
        });
        var initial = target.Text;
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToNext();
        first.Text = "obsolete";
        var moved = target.Text;
        second.Text = "live";
        var live = target.Text;
        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
        await Assert.That(live).IsEqualTo("live");
    }

    /// <summary>A slash between two parameterized steps observes collection currency and writes the current leaf.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedParameterizedSlashUsesCurrentItemForTwoWayWrites()
    {
        var first = new TextBlock { Text = FirstText };
        var second = new TextBlock { Text = SecondText };
        var rows = new ObservableCollection<TextBlock> { first, second };
        var root = new DependencyObject();
        root.SetValue(ChildProperty, rows);
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding
        {
            Source = root,
            Path = new(" (0) / (1) ", ChildProperty, TextBlock.TextProperty),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        });
        var initial = target.Text;
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToNext();
        var moved = target.Text;
        var owner = expression.ResolvedSource;
        var name = expression.ResolvedSourcePropertyName;
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        await Assert.That(initial).IsEqualTo(FirstText);
        await Assert.That(moved).IsEqualTo(SecondText);
        await Assert.That(owner).IsSameReferenceAs(second);
        await Assert.That(name).IsEqualTo(nameof(TextBlock.Text));
        await Assert.That(first.Text).IsEqualTo(FirstText);
        await Assert.That(second.Text).IsEqualTo(EditedText);
    }

    /// <summary>An exact PropertyInfo supplies an intermediate object.</summary>
    /// <param name="next">The actual next owner.</param>
    private sealed class Branch(DescriptorNode next)
    {
        /// <summary>Gets the exact next owner.</summary>
        public DescriptorNode Next => next;
    }

    /// <summary>Exposes a descriptor-only child and independently measurable registrations.</summary>
    /// <param name="value">The actual child.</param>
    private sealed class DescriptorNode(TextBlock value)
    {
        /// <summary>The actual retained handlers.</summary>
        private EventHandler? _changed;

        /// <summary>The real descriptor producer.</summary>
        internal event EventHandler? Changed
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        /// <summary>Gets or sets the selected child.</summary>
        internal TextBlock Value
        {
            get;
            set
            {
                field = value;
                _changed?.Invoke(this, EventArgs.Empty);
            }
        } = value;

        /// <summary>Gets the actual producer subscriber count.</summary>
        internal int Subscribers => _changed?.GetInvocationList().Length ?? 0;
    }

    /// <summary>Supplies a descriptor with no matching CLR property and punctuation in its name.</summary>
    private sealed class NodeDescriptor() : PropertyDescriptor("Node.With/Separators", null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(DescriptorNode);

        /// <inheritdoc/>
        public override bool IsReadOnly => false;

        /// <inheritdoc/>
        public override Type PropertyType => typeof(TextBlock);

        /// <inheritdoc/>
        public override bool SupportsChangeEvents => true;

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override object GetValue(object? component) => ((DescriptorNode)component!).Value;

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => ((DescriptorNode)component!).Value = (TextBlock)value!;

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;

        /// <inheritdoc/>
        public override void AddValueChanged(object component, EventHandler handler) => ((DescriptorNode)component).Changed += handler;

        /// <inheritdoc/>
        public override void RemoveValueChanged(object component, EventHandler handler) => ((DescriptorNode)component).Changed -= handler;
    }
}

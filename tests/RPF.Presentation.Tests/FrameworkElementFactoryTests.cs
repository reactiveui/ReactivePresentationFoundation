// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks factory definition validation and independently instantiated trees.</summary>
public sealed class FrameworkElementFactoryTests
{
    /// <summary>The configured width used by factory instances.</summary>
    private const double InitialWidth = 42;

    /// <summary>The width used to show that an instance can change independently.</summary>
    private const double ChangedWidth = 84;

    /// <summary>The explicit child name resolved separately in each template tree.</summary>
    private const string ChildName = "part";

    /// <summary>The root name used by sealing callback assertions.</summary>
    private const string RootName = "root";

    /// <summary>The resource key used by independent instance assertions.</summary>
    private const string HeightResourceKey = "height";

    /// <summary>The registered event used to exercise canonical handler metadata.</summary>
    private static readonly RoutedEvent FactoryEvent = EventManager.RegisterRoutedEvent(
        nameof(FactoryEvent),
        RoutingStrategy.Direct,
        typeof(RoutedEventHandler),
        typeof(FrameworkElementFactoryTests));

    /// <summary>Calls the internal sealing boundary without adding public production API.</summary>
    private static readonly Action<FrameworkElementFactory> SealFactory = typeof(FrameworkElementFactory)
        .GetMethod("Seal", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<FrameworkElementFactory>>();

    /// <summary>Calls the internal construction boundary without adding public production API.</summary>
    private static readonly Func<FrameworkElementFactory, INameScope?, Action<DependencyObject>?, DependencyObject?> CreateFactory = typeof(FrameworkElementFactory)
        .GetMethod("CreateInstance", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Func<FrameworkElementFactory, INameScope?, Action<DependencyObject>?, DependencyObject?>>();

    /// <summary>Grid definitions and visual children attach to their respective collections on each load.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GridFactoryAttachesDefinitionsAndChildren()
    {
        var root = new FrameworkElementFactory(typeof(Grid));
        root.AppendChild(new(typeof(ColumnDefinition)));
        root.AppendChild(new(typeof(RowDefinition)));
        root.AppendChild(new(typeof(Border)));
        var template = new ControlTemplate { VisualTree = root };
        template.Seal();

        var first = (Grid)template.LoadContent();
        var second = (Grid)template.LoadContent();
        await Assert.That(first.ColumnDefinitions.Count).IsEqualTo(1);
        await Assert.That(first.RowDefinitions.Count).IsEqualTo(1);
        await Assert.That(first.Children.Count).IsEqualTo(1);
        await Assert.That(first.Children[0]).IsTypeOf<Border>();
        await Assert.That(second.ColumnDefinitions.Count).IsEqualTo(1);
        await Assert.That(second.RowDefinitions.Count).IsEqualTo(1);
        await Assert.That(second.Children.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(first.ColumnDefinitions[0], second.ColumnDefinitions[0])).IsFalse();
        await Assert.That(ReferenceEquals(first.RowDefinitions[0], second.RowDefinitions[0])).IsFalse();
    }

    /// <summary>The first child of a bullet decorator factory is the bullet, as the Bullet property element of a XAML template, and the second is the child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BulletDecoratorFactoryTakesTheFirstChildAsTheBullet()
    {
        var root = new FrameworkElementFactory(typeof(BulletDecorator));
        root.AppendChild(new(typeof(Border)));
        root.AppendChild(new(typeof(ContentPresenter)));
        var template = new ControlTemplate { VisualTree = root };
        template.Seal();

        var decorator = (BulletDecorator)template.LoadContent();
        await Assert.That(decorator.Bullet).IsTypeOf<Border>();
        await Assert.That(decorator.Child).IsTypeOf<ContentPresenter>();
    }

    /// <summary>A content property alone cannot receive factory children without IAddChild.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealingRequiresIAddChildForSchemaContent()
    {
        var parent = new FrameworkElementFactory(typeof(SchemaOnlyElement), "~ChildID10");
        parent.AppendChild(new(typeof(Border)));
        var template = new FactoryTemplate { VisualTree = parent };
        await Assert.That(() => template.Seal())
            .ThrowsExactly<InvalidOperationException>()
            .WithMessage("'SchemaOnlyElement' type must implement IAddChild to be used in FrameworkElementFactory AppendChild.");
        await Assert.That(parent.IsSealed).IsFalse();

        var leaf = new FrameworkElementFactory(typeof(SchemaOnlyElement));
        SealFactory(leaf);
        await Assert.That(leaf.IsSealed).IsTrue();
    }

    /// <summary>A seal callback can change the parent type after its first receiver check.</summary>
    /// <param name="text">Whether the child is text rather than an object.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConstructionRechecksReceiverAfterSealCallback(bool text)
    {
        var parent = new FrameworkElementFactory(typeof(Border));
        parent.AppendChild(text ? new("text") : new(typeof(Border)));
        var changed = false;
        parent.SetValue(CallbackFreezable.ValueProperty, new CallbackFreezable
        {
            Callback = () =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                parent.Type = typeof(SchemaOnlyElement);
            },
        });
        SealFactory(parent);
        await Assert.That(parent.IsSealed).IsTrue();
        await Assert.That(() => CreateFactory(parent, null, null))
            .ThrowsExactly<InvalidOperationException>()
            .WithMessage("'SchemaOnlyElement' type must implement IAddChild to be used in FrameworkElementFactory AppendChild.");
    }

    /// <summary>Factories retain child order and apply only canonical parent and text admission.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinitionGraphPreservesOrderAndSourceAdmission()
    {
        var root = new FrameworkElementFactory(typeof(StackPanel));
        var first = new FrameworkElementFactory(typeof(Border));
        var second = new FrameworkElementFactory(typeof(Border));
        root.AppendChild(first);
        root.AppendChild(second);
        await Assert.That(ReferenceEquals(root.FirstChild, first)).IsTrue();
        await Assert.That(ReferenceEquals(first.NextSibling, second)).IsTrue();
        await Assert.That(ReferenceEquals(first.Parent, root)).IsTrue();
        await Assert.That(() => new FrameworkElementFactory(typeof(Border)).AppendChild(first)).Throws<ArgumentException>();
        var self = new FrameworkElementFactory(typeof(Border));
        self.AppendChild(self);
        await Assert.That(ReferenceEquals(self.Parent, self)).IsTrue();
        var text = new FrameworkElementFactory("text");
        await Assert.That(() => text.AppendChild(first)).Throws<ArgumentException>();
        await Assert.That(() => text.AppendChild(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Text argument validation follows the source setter ordering.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextAndTypeValidationPreserveSourceAsymmetry()
    {
        var text = new FrameworkElementFactory("hello");
        var typed = new FrameworkElementFactory(typeof(TextBlock));
        typed.Text = "allowed after Type";
        var parent = new FrameworkElementFactory(typeof(Border));
        parent.AppendChild(new(typeof(Border)));
        await Assert.That(typed.Type).IsEqualTo(typeof(TextBlock));
        await Assert.That(() => text.Type = null!).Throws<InvalidOperationException>();
        await Assert.That(() => text.AppendChild(new())).Throws<InvalidOperationException>();
        await Assert.That(() => parent.Text = null!).Throws<InvalidOperationException>();
        await Assert.That(static () => new FrameworkElementFactory((string)null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new FrameworkElementFactory(typeof(object))).Throws<ArgumentException>();
        await Assert.That(() => typed.Name = string.Empty).Throws<ArgumentException>();
    }

    /// <summary>Sealing validates missing type, reserved names, and content receivers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealRejectsInvalidDefinitions()
    {
        var reserved = new FrameworkElementFactory(typeof(Border), "~ChildID5");
        var receiver = new FrameworkElementFactory(typeof(FrameworkElement));
        receiver.AppendChild(new(typeof(Border)));
        await Assert.That(static () => SealFactory(new())).Throws<InvalidOperationException>();
        await Assert.That(() => SealFactory(reserved)).Throws<InvalidOperationException>();
        await Assert.That(() => SealFactory(receiver)).Throws<InvalidOperationException>();
        await Assert.That(reserved.IsSealed).IsFalse();
        await Assert.That(static () => CreateFactory(new(typeof(Border)), null, null)).Throws<InvalidOperationException>();
    }

    /// <summary>Each construction uses actual content ownership and a fresh attached scope.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesFreshOwnedTreesAndNames()
    {
        var factory = new FrameworkElementFactory(typeof(StackPanel));
        var child = new FrameworkElementFactory(typeof(Border), ChildName);
        child.SetValue(FrameworkElement.WidthProperty, InitialWidth);
        factory.AppendChild(child);
        SealFactory(factory);
        SealFactory(factory);
        var first = (StackPanel)CreateFactory(factory, null, null)!;
        var second = (StackPanel)CreateFactory(factory, null, null)!;
        var firstChild = (Border)first.Children[0];
        var secondChild = (Border)second.Children[0];
        firstChild.Width = ChangedWidth;
        await Assert.That(factory.IsSealed && child.IsSealed).IsTrue();
        await Assert.That(ReferenceEquals(firstChild, secondChild)).IsFalse();
        await Assert.That(ReferenceEquals(firstChild.Parent, first)).IsTrue();
        await Assert.That(ReferenceEquals(NameScope.GetNameScope(first).FindName(ChildName), firstChild)).IsTrue();
        await Assert.That(ReferenceEquals(NameScope.GetNameScope(second).FindName(ChildName), secondChild)).IsTrue();
        await Assert.That(secondChild.Width).IsEqualTo(InitialWidth);
        await Assert.That(() => child.Name = "changed").Throws<InvalidOperationException>();
        await Assert.That(() => factory.AppendChild(new(typeof(Border)))).Throws<InvalidOperationException>();
    }

    /// <summary>Text factories feed the actual content and TextBlock APIs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesActualTextContent()
    {
        var content = new FrameworkElementFactory(typeof(ContentControl));
        content.AppendChild(new("content"));
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.AppendChild(new("first"));
        text.AppendChild(new("second"));
        SealFactory(content);
        SealFactory(text);
        await Assert.That(((ContentControl)CreateFactory(content, null, null)!).Content).IsEqualTo("content");
        await Assert.That(((TextBlock)CreateFactory(text, null, null)!).Text).IsEqualTo("firstsecond");
    }

    /// <summary>Binding expressions and resource expressions own separate target state per tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesIndependentBindingAndResourceExpressions()
    {
        var factory = new FrameworkElementFactory(typeof(Border));
        factory.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(WidthSource.Width)) { Source = new WidthSource() });
        factory.SetResourceReference(FrameworkElement.HeightProperty, HeightResourceKey);
        SealFactory(factory);
        var first = (Border)CreateFactory(factory, null, static instance => ((FrameworkElement)instance).Resources[HeightResourceKey] = InitialWidth)!;
        var second = (Border)CreateFactory(factory, null, static instance => ((FrameworkElement)instance).Resources[HeightResourceKey] = ChangedWidth)!;
        var firstExpression = BindingOperations.GetBindingExpression(first, FrameworkElement.WidthProperty);
        var secondExpression = BindingOperations.GetBindingExpression(second, FrameworkElement.WidthProperty);
        await Assert.That(firstExpression is not null && secondExpression is not null).IsTrue();
        await Assert.That(ReferenceEquals(firstExpression, secondExpression)).IsFalse();
        await Assert.That(first.Width).IsEqualTo(InitialWidth);
        await Assert.That(first.Height).IsEqualTo(InitialWidth);
        await Assert.That(second.Height).IsEqualTo(ChangedWidth);
        first.ClearValue(FrameworkElement.WidthProperty);
        first.Resources[HeightResourceKey] = ChangedWidth;
        await Assert.That(BindingOperations.GetBindingExpression(second, FrameworkElement.WidthProperty) is not null).IsTrue();
        await Assert.That(first.Height).IsEqualTo(ChangedWidth);
    }

    /// <summary>Duplicate handlers retain order and removal removes the first occurrence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreatesRealRoutedHandlersWithHandledPolicy()
    {
        const int ExpectedCalls = 2;
        var factory = new FrameworkElementFactory(typeof(Border));
        var calls = 0;
        RoutedEventHandler handler = (_, _) => calls++;
        factory.AddHandler(FactoryEvent, handler, true);
        factory.AddHandler(FactoryEvent, handler, false);
        factory.RemoveHandler(FactoryEvent, handler);
        SealFactory(factory);
        var first = (Border)CreateFactory(factory, null, null)!;
        var second = (Border)CreateFactory(factory, null, null)!;
        first.RaiseEvent(new(FactoryEvent) { Handled = true });
        await Assert.That(calls).IsEqualTo(0);
        first.RaiseEvent(new(FactoryEvent));
        second.RaiseEvent(new(FactoryEvent));
        await Assert.That(calls).IsEqualTo(ExpectedCalls);
        await Assert.That(() => factory.RemoveHandler(FactoryEvent, handler)).Throws<InvalidOperationException>();
    }

    /// <summary>Freeze callbacks see mutable nodes and additions are consumed by live loops.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealConsumesCallbackPropertyAndChildMutationsInOrder()
    {
        var root = new FrameworkElementFactory(typeof(StackPanel), RootName);
        var child = new FrameworkElementFactory(typeof(Border), "before");
        root.AppendChild(child);
        var lateChild = new FrameworkElementFactory(typeof(Border), "late");
        var laterValueCalls = 0;
        var laterValue = new CallbackFreezable { Callback = () => laterValueCalls++ };
        var callback = new CallbackFreezable
        {
            Callback = () =>
            {
                root.Name = "changedRoot";
                child.Name = "changedChild";
                root.AppendChild(lateChild);
                root.SetValue(CallbackFreezable.SecondValueProperty, laterValue);
            },
        };
        root.SetValue(CallbackFreezable.ValueProperty, callback);
        var template = new FactoryTemplate { VisualTree = root };
        template.Seal();
        await Assert.That(root.IsSealed && child.IsSealed && lateChild.IsSealed).IsTrue();
        await Assert.That(root.Name).IsEqualTo("changedRoot");
        await Assert.That(child.Name).IsEqualTo("changedChild");
        await Assert.That(laterValueCalls).IsEqualTo(1);
        var first = template.LoadContent();
        var second = template.LoadContent();
        await Assert.That(ReferenceEquals(first.GetValue(CallbackFreezable.ValueProperty), second.GetValue(CallbackFreezable.ValueProperty))).IsFalse();
    }

    /// <summary>The current value occurrence is written back after its callback, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealWritesBackCurrentPropertyAfterCallbackReplacement()
    {
        var root = new FrameworkElementFactory(typeof(Border), RootName);
        var original = new CallbackFreezable
        {
            Callback = () => root.SetValue(CallbackFreezable.ValueProperty, "replacement"),
        };
        root.SetValue(CallbackFreezable.ValueProperty, original);
        var template = new FactoryTemplate { VisualTree = root };
        template.Seal();
        await Assert.That(template.LoadContent().GetValue(CallbackFreezable.ValueProperty) is CallbackFreezable).IsTrue();
    }

    /// <summary>A child failure leaves the parent and earlier siblings sealed and later nodes mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealPublishesNodesBeforeVisitingChildren()
    {
        var root = new FrameworkElementFactory(typeof(StackPanel), RootName);
        var first = new FrameworkElementFactory(typeof(Border), "first");
        var invalid = new FrameworkElementFactory();
        var later = new FrameworkElementFactory(typeof(Border), "later");
        root.AppendChild(first);
        root.AppendChild(invalid);
        root.AppendChild(later);
        var template = new FactoryTemplate { VisualTree = root };
        await Assert.That(() => template.Seal()).Throws<InvalidOperationException>();
        await Assert.That(root.IsSealed && first.IsSealed).IsTrue();
        await Assert.That(invalid.IsSealed || later.IsSealed || template.IsSealed).IsFalse();
        invalid.Type = typeof(Border);
        later.Name = "stillMutable";
        SealFactory(root);
        await Assert.That(invalid.IsSealed || later.IsSealed).IsFalse();
    }

    /// <summary>A failed value callback retains generated names and prior frozen values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealFailureRetainsEarlierValueEffectsAndName()
    {
        var root = new FrameworkElementFactory(typeof(Border));
        var frozen = new SolidColorBrush(Colors.Red);
        root.SetValue(CallbackFreezable.ValueProperty, frozen);
        root.SetValue(CallbackFreezable.SecondValueProperty, new CallbackFreezable
        {
            Callback = static () => throw new InvalidOperationException("freeze failed"),
        });
        var template = new FactoryTemplate { VisualTree = root };
        await Assert.That(() => template.Seal()).Throws<InvalidOperationException>();
        await Assert.That(root.IsSealed || template.IsSealed).IsFalse();
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(root.Name?.StartsWith("~ChildID", StringComparison.Ordinal) == true).IsTrue();
        root.SetValue(CallbackFreezable.SecondValueProperty, null);
        await Assert.That(() => SealFactory(root)).Throws<InvalidOperationException>();
        root.Name = "retry";
        SealFactory(root);
        await Assert.That(root.IsSealed).IsTrue();
    }

    /// <summary>A child callback observes its sealed parent and can append its own children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildCallbackCanAppendItsOwnChildrenAfterParentPublication()
    {
        var root = new FrameworkElementFactory(typeof(StackPanel), RootName);
        var child = new FrameworkElementFactory(typeof(Border), "child");
        var added = new FrameworkElementFactory(typeof(Border), "added");
        root.AppendChild(child);
        var sawParentSealed = false;
        child.SetValue(CallbackFreezable.ValueProperty, new CallbackFreezable
        {
            Callback = () =>
            {
                sawParentSealed = root.IsSealed;
                child.AppendChild(added);
            },
        });
        new FactoryTemplate { VisualTree = root }.Seal();
        await Assert.That(sawParentSealed && added.IsSealed).IsTrue();
    }

    /// <summary>Reentrant sealing is admitted while the node remains unsealed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealAllowsBoundedCallbackReentry()
    {
        var root = new FrameworkElementFactory(typeof(Border), RootName);
        var entered = false;
        var sealedAfterReentry = false;
        root.SetValue(CallbackFreezable.ValueProperty, new CallbackFreezable
        {
            Callback = () =>
            {
                if (entered)
                {
                    return;
                }

                entered = true;
                SealFactory(root);
                sealedAfterReentry = root.IsSealed;
            },
        });
        new FactoryTemplate { VisualTree = root }.Seal();
        await Assert.That(root.IsSealed).IsTrue();
        await Assert.That(sealedAfterReentry).IsTrue();
    }

    /// <summary>DynamicResource markup stores resource keys and frozen values retain shared identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceMarkupAndFrozenValuesUseActualInstanceStorage()
    {
        var root = new FrameworkElementFactory(typeof(Border));
        var brush = new SolidColorBrush(Colors.Red);
        root.SetValue(CallbackFreezable.ValueProperty, brush);
        root.SetValue(FrameworkElement.HeightProperty, new DynamicResourceExtension(HeightResourceKey));
        SealFactory(root);
        var first = (Border)CreateFactory(root, null, static instance => ((FrameworkElement)instance).Resources[HeightResourceKey] = InitialWidth)!;
        var second = (Border)CreateFactory(root, null, static instance => ((FrameworkElement)instance).Resources[HeightResourceKey] = ChangedWidth)!;
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(ReferenceEquals(first.GetValue(CallbackFreezable.ValueProperty), brush)).IsTrue();
        await Assert.That(ReferenceEquals(second.GetValue(CallbackFreezable.ValueProperty), brush)).IsTrue();
        await Assert.That(first.Height).IsEqualTo(InitialWidth);
        await Assert.That(second.Height).IsEqualTo(ChangedWidth);
    }

    /// <summary>A schema content receiver that does not implement the factory child contract.</summary>
    [ContentProperty(nameof(Child))]
    public sealed class SchemaOnlyElement : FrameworkElement
    {
        /// <summary>Gets or sets the schema content.</summary>
        public UIElement? Child { get; set; }
    }

    /// <summary>Supplies the public template sealing boundary for factory integration assertions.</summary>
    private sealed class FactoryTemplate : FrameworkTemplate;

    /// <summary>Provides a public binding source property for the real reflection binding engine.</summary>
    private sealed class WidthSource
    {
        /// <summary>Gets the configured source width.</summary>
        public double Width => InitialWidth;
    }

    /// <summary>Invokes user code while declining freezing so each tree requires a clone.</summary>
    private sealed class CallbackFreezable : Freezable
    {
        /// <summary>Identifies an attached value that can hold a freezable on any factory node.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
            "Value",
            typeof(object),
            typeof(CallbackFreezable),
            new((object?)null));

        /// <summary>Identifies a second occurrence used to exercise live value ordering.</summary>
        public static readonly DependencyProperty SecondValueProperty = DependencyProperty.RegisterAttached(
            "SecondValue",
            typeof(object),
            typeof(CallbackFreezable),
            new((object?)null));

        /// <summary>Gets or sets the callback exercised during the freeze admission check.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CallbackFreezable();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            Callback?.Invoke();
            return false;
        }
    }
}

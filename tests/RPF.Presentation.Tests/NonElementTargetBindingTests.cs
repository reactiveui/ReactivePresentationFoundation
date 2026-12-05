// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace RPF.Presentation.Tests;

/// <summary>Bindings on targets that are not framework elements: TwoWay on plain objects, the inheritance context of Visual3D and the start of an ancestor search.</summary>
[NotInParallel]
public sealed class NonElementTargetBindingTests
{
    /// <summary>The ancestor level that skips the nearest panel.</summary>
    private const int SecondLevel = 2;

    /// <summary>The name registered for the binding source.</summary>
    private const string SourceName = "contextSource";

    /// <summary>The first number.</summary>
    private const double FirstNumber = 11D;

    /// <summary>The second number.</summary>
    private const double SecondNumber = 23D;

    /// <summary>The third number.</summary>
    private const double ThirdNumber = 37D;

    /// <summary>The opacity written to the ancestor brush.</summary>
    private const double AncestorOpacity = 0.25D;

    /// <summary>The target property that receives the bound value.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "ContextValue",
        typeof(object),
        typeof(NonElementTargetBindingTests),
        new FrameworkPropertyMetadata(null));

    /// <summary>The target property of a binding that writes its source by default.</summary>
    private static readonly DependencyProperty TwoWayProperty = DependencyProperty.RegisterAttached(
        "ContextTwoWay",
        typeof(object),
        typeof(NonElementTargetBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>A plain dependency object takes a TwoWay binding with an explicit source and writes the source (BindingExpressionBase.AttachOverride, no mentor needed).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayOnAPlainDependencyObjectWritesTheSource()
    {
        var source = new Holder(FirstNumber);
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(Holder.Amount)) { Source = source, Mode = BindingMode.TwoWay });
        var initial = target.GetValue(ValueProperty);
        target.SetValue(ValueProperty, SecondNumber);
        var written = source.Amount;
        source.Amount = ThirdNumber;
        var followed = target.GetValue(ValueProperty);
        var status = expression.Status;
        BindingOperations.ClearBinding(target, ValueProperty);

        await Assert.That(initial).IsEqualTo(FirstNumber);
        await Assert.That(written).IsEqualTo(SecondNumber);
        await Assert.That(followed).IsEqualTo(ThirdNumber);
        await Assert.That(status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A property that binds two way by default makes a default-mode binding on a plain dependency object write its source (ResolvePropertyDefaultSettings).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultModeFollowsThePropertyMetadataOnAPlainDependencyObject()
    {
        var source = new Holder(FirstNumber);
        var target = new DependencyObject();
        _ = BindingOperations.SetBinding(target, TwoWayProperty, new Binding(nameof(Holder.Amount)) { Source = source });
        target.SetValue(TwoWayProperty, SecondNumber);
        var written = source.Amount;
        BindingOperations.ClearBinding(target, TwoWayProperty);

        await Assert.That(written).IsEqualTo(SecondNumber);
    }

    /// <summary>OneWayToSource on a plain dependency object pushes the value of the target to the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayToSourceOnAPlainDependencyObjectWritesTheSource()
    {
        var source = new Holder(FirstNumber);
        var target = new DependencyObject();
        _ = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(Holder.Amount)) { Source = source, Mode = BindingMode.OneWayToSource });
        target.SetValue(ValueProperty, SecondNumber);
        var written = source.Amount;
        BindingOperations.ClearBinding(target, ValueProperty);

        await Assert.That(written).IsEqualTo(SecondNumber);
    }

    /// <summary>TwoWay on a Visual3D resolves its source through the viewport and writes it back through the mentor-resolved path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayOnAVisual3DWritesTheDataContextOfTheViewport()
    {
        var holder = new Holder(FirstNumber);
        var viewport = new Viewport3D { DataContext = holder };
        var visual = new ModelVisual3D();
        viewport.Children.Add(visual);
        _ = BindingOperations.SetBinding(visual, ValueProperty, new Binding(nameof(Holder.Amount)) { Mode = BindingMode.TwoWay });
        var initial = visual.GetValue(ValueProperty);
        visual.SetValue(ValueProperty, SecondNumber);
        var written = holder.Amount;
        BindingOperations.ClearBinding(visual, ValueProperty);

        await Assert.That(initial).IsEqualTo(FirstNumber);
        await Assert.That(written).IsEqualTo(SecondNumber);
    }

    /// <summary>A Visual3D under a Viewport3D reads the data context of the viewport and follows its changes (Visual3D.InheritanceContext, AddOrRemoveInheritanceContext).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Visual3DBindingFollowsTheDataContextOfTheViewport()
    {
        var viewport = new Viewport3D { DataContext = new Holder(FirstNumber) };
        var visual = new ModelVisual3D();
        viewport.Children.Add(visual);
        _ = BindingOperations.SetBinding(visual, ValueProperty, new Binding(nameof(Holder.Amount)));
        var first = visual.GetValue(ValueProperty);
        viewport.DataContext = new Holder(SecondNumber);
        var second = visual.GetValue(ValueProperty);

        await Assert.That(first).IsEqualTo(FirstNumber);
        await Assert.That(second).IsEqualTo(SecondNumber);
    }

    /// <summary>A binding on a Visual3D that is not in a viewport yet starts when the visual is added, and a nested visual reaches the viewport through its parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Visual3DBindingStartsWhenTheVisualJoinsAViewport()
    {
        var viewport = new Viewport3D { DataContext = new Holder(FirstNumber) };
        var parent = new ModelVisual3D();
        var child = new ModelVisual3D();
        parent.Children.Add(child);
        _ = BindingOperations.SetBinding(child, ValueProperty, new Binding(nameof(Holder.Amount)));
        var before = child.GetValue(ValueProperty);
        viewport.Children.Add(parent);
        var attached = child.GetValue(ValueProperty);

        await Assert.That(before).IsNull();
        await Assert.That(attached).IsEqualTo(FirstNumber);
    }

    /// <summary>A named element is found through the name scope that holds the viewport of a Visual3D.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Visual3DBindingResolvesElementNameThroughTheViewport()
    {
        var root = CreateScope(FirstNumber);
        var viewport = new Viewport3D();
        _ = root.Children.Add(viewport);
        var visual = new ModelVisual3D();
        viewport.Children.Add(visual);
        _ = BindingOperations.SetBinding(visual, ValueProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
        var first = visual.GetValue(ValueProperty);
        ((FrameworkElement)root.FindName(SourceName)).Width = SecondNumber;
        var second = visual.GetValue(ValueProperty);

        await Assert.That(first).IsEqualTo(FirstNumber);
        await Assert.That(second).IsEqualTo(SecondNumber);
    }

    /// <summary>The model, the material and the transform of a Visual3D resolve a data context through the chain of their owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModelMaterialAndTransformResolveTheDataContext()
    {
        var viewport = new Viewport3D { DataContext = new Holder(FirstNumber) };
        var material = new DiffuseMaterial();
        var model = new GeometryModel3D { Material = material };
        var transform = new TranslateTransform3D();
        var visual = new ModelVisual3D { Content = model, Transform = transform };
        viewport.Children.Add(visual);
        var binding = new Binding(nameof(Holder.Amount));
        _ = BindingOperations.SetBinding(model, ValueProperty, binding);
        _ = BindingOperations.SetBinding(material, ValueProperty, binding);
        _ = BindingOperations.SetBinding(transform, ValueProperty, binding);
        viewport.DataContext = new Holder(SecondNumber);

        await Assert.That(model.GetValue(ValueProperty)).IsEqualTo(SecondNumber);
        await Assert.That(material.GetValue(ValueProperty)).IsEqualTo(SecondNumber);
        await Assert.That(transform.GetValue(ValueProperty)).IsEqualTo(SecondNumber);
    }

    /// <summary>A sub-object that was bound before its owner joined a viewport starts when the owner is attached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubObjectBindingStartsWhenTheOwnerJoinsAViewport()
    {
        var viewport = new Viewport3D { DataContext = new Holder(FirstNumber) };
        var material = new DiffuseMaterial();
        var visual = new ModelVisual3D { Content = new GeometryModel3D { Material = material } };
        _ = BindingOperations.SetBinding(material, ValueProperty, new Binding(nameof(Holder.Amount)));
        var before = material.GetValue(ValueProperty);
        viewport.Children.Add(visual);

        await Assert.That(before).IsNull();
        await Assert.That(material.GetValue(ValueProperty)).IsEqualTo(FirstNumber);
    }

    /// <summary>An ancestor search from a Visual3D finds its parent visual and the viewport element (RelativeObjectRef.FindAncestorOfType over InheritanceContext).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Visual3DFindAncestorWalksTheVisualAndTheViewport()
    {
        var viewport = new Viewport3D { Width = FirstNumber };
        var parent = new ModelVisual3D { Content = new GeometryModel3D() };
        var child = new ModelVisual3D();
        parent.Children.Add(child);
        viewport.Children.Add(parent);
        _ = BindingOperations.SetBinding(
            child,
            ValueProperty,
            new Binding(nameof(ModelVisual3D.Content)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ModelVisual3D) } });
        var visualAncestor = child.GetValue(ValueProperty);
        _ = BindingOperations.SetBinding(
            child,
            TwoWayProperty,
            new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Viewport3D) }, Mode = BindingMode.OneWay });
        var viewportAncestor = child.GetValue(TwoWayProperty);

        await Assert.That(visualAncestor).IsSameReferenceAs(parent.Content);
        await Assert.That(viewportAncestor).IsEqualTo(FirstNumber);
    }

    /// <summary>An ancestor search of a Visual3D needs no viewport: WPF does not use the mentor for FindAncestor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Visual3DFindAncestorNeedsNoMentor()
    {
        var parent = new ModelVisual3D { Content = new GeometryModel3D() };
        var child = new ModelVisual3D();
        parent.Children.Add(child);
        _ = BindingOperations.SetBinding(
            child,
            ValueProperty,
            new Binding(nameof(ModelVisual3D.Content)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ModelVisual3D) } });

        await Assert.That(child.GetValue(ValueProperty)).IsSameReferenceAs(parent.Content);
    }

    /// <summary>An ancestor search from a freezable starts at its inheritance context, so an owning freezable can match before the element does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindAncestorOfAFreezableStartsAtItsInheritanceContext()
    {
        var host = new Border();
        var brush = new SolidColorBrush { Opacity = AncestorOpacity };
        var rotation = new RotateTransform();
        brush.Transform = rotation;
        host.Tag = brush;
        _ = BindingOperations.SetBinding(
            rotation,
            ValueProperty,
            new Binding(nameof(Brush.Opacity)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(SolidColorBrush) } });

        await Assert.That(rotation.GetValue(ValueProperty)).IsEqualTo(AncestorOpacity);
    }

    /// <summary>An ancestor search from a freezable that sits in an element reaches the element and its parents, counting levels as an element does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindAncestorOfAFreezableReachesTheHostAndItsParents()
    {
        var outer = new StackPanel { Width = FirstNumber };
        var inner = new StackPanel { Width = SecondNumber };
        var host = new Border();
        _ = inner.Children.Add(host);
        _ = outer.Children.Add(inner);
        var brush = new SolidColorBrush();
        host.Tag = brush;
        _ = BindingOperations.SetBinding(
            brush,
            ValueProperty,
            new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(StackPanel), SecondLevel) });

        await Assert.That(brush.GetValue(ValueProperty)).IsEqualTo(FirstNumber);
    }

    /// <summary>An ancestor search from a content element starts at its logical parent, which can be another content element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindAncestorOfAContentElementFindsAContentParent()
    {
        var text = new TextBlock();
        var span = new Span { Tag = "span" };
        var run = new Run();
        span.Inlines.Add(run);
        text.Inlines.Add(span);
        _ = BindingOperations.SetBinding(
            run,
            ValueProperty,
            new Binding(nameof(FrameworkContentElement.Tag)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(Span) } });

        await Assert.That(run.GetValue(ValueProperty)).IsEqualTo("span");
    }

    /// <summary>The templated parent of a freezable is the templated parent of its mentor (Helper.GetTemplatedParent).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplatedParentOfAFreezableIsTheTemplatedParentOfItsMentor()
    {
        var template = new ControlTemplate(typeof(Control)) { VisualTree = new(typeof(Border), "part") };
        var control = new Control { Template = template, Width = FirstNumber };
        _ = control.ApplyTemplate();
        var part = (Border)template.FindName("part", control);
        var brush = new SolidColorBrush();
        part.Tag = brush;
        _ = BindingOperations.SetBinding(
            brush,
            ValueProperty,
            new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.TemplatedParent) });

        await Assert.That(brush.GetValue(ValueProperty)).IsEqualTo(FirstNumber);
    }

    /// <summary>Outside generated content a previous-data source of a freezable has no source (RelativeObjectRef.GetPreviousData).</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreviousDataOfAFreezableOutsideGeneratedContentHasNoSource()
    {
        var host = new Border { DataContext = new Holder(FirstNumber) };
        var brush = new SolidColorBrush();
        host.Tag = brush;
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(Holder.Amount)) { RelativeSource = RelativeSource.PreviousData });

        await Assert.That(brush.GetValue(ValueProperty)).IsNull();
    }

    /// <summary>A data grid column has no inheritance context, as in WPF: a binding that needs the data context of the grid stays empty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataGridColumnDoesNotInheritTheDataContextOfItsGrid()
    {
        var holder = new Holder(FirstNumber);
        var grid = new DataGrid { AutoGenerateColumns = false, DataContext = holder };
        var contextColumn = new DataGridTextColumn();
        var sourceColumn = new DataGridTextColumn();
        grid.Columns.Add(contextColumn);
        grid.Columns.Add(sourceColumn);
        _ = BindingOperations.SetBinding(contextColumn, ValueProperty, new Binding(nameof(Holder.Amount)));
        _ = BindingOperations.SetBinding(sourceColumn, ValueProperty, new Binding(nameof(Holder.Amount)) { Source = holder });

        await Assert.That(contextColumn.GetValue(ValueProperty)).IsNull();
        await Assert.That(sourceColumn.GetValue(ValueProperty)).IsEqualTo(FirstNumber);
    }

    /// <summary>Creates a panel that owns a name scope and a named source element.</summary>
    /// <param name="width">The width of the named element.</param>
    /// <returns>The panel.</returns>
    private static StackPanel CreateScope(double width)
    {
        var root = new StackPanel();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        var source = new Border { Width = width };
        _ = root.Children.Add(source);
        scope.RegisterName(SourceName, source);
        return root;
    }

    /// <summary>A source object with one number that reports its changes.</summary>
    private sealed class Holder : INotifyPropertyChanged
    {
        /// <summary>The number.</summary>
        private object? _amount;

        /// <summary>Initializes a new instance of the <see cref="Holder"/> class.</summary>
        /// <param name="amount">The first number.</param>
        internal Holder(double amount) => _amount = amount;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the number.</summary>
        public object? Amount
        {
            get => _amount;
            set
            {
                _amount = value;
                PropertyChanged?.Invoke(this, new(nameof(Amount)));
            }
        }
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Checks data-context state at initialization in native template expansion.</summary>
[STAThreadExecutor]
public sealed class DataContextInitializationTests
{
    /// <summary>Checks custom property setters run before template child initialization.</summary>
    /// <param name="dataTemplate">Whether a content presenter applies a data template.</param>
    /// <param name="adopt">Whether the property setter parents the child.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CustomPropertyAssignmentInitializationOrder(bool dataTemplate, bool adopt)
    {
        var templateName = dataTemplate ? "DataTemplate" : "ControlTemplate";
        var template = (FrameworkTemplate)XamlReader.Parse($"<{templateName} xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='clr-namespace:AdornedElementPlaceholderOracle;assembly=AdornedElementPlaceholderOracle'><local:NativePropertyHost Name='root' Adopt='{adopt}'><local:NativePropertyHost.Hosted><local:NativeContextBorder Name='child'/></local:NativePropertyHost.Hosted></local:NativePropertyHost></{templateName}>");
        FrameworkElement owner;
        if (dataTemplate)
        {
            var presenter = new ContentPresenter { Content = "owner-context", ContentTemplate = (DataTemplate)template };
            presenter.ApplyTemplate();
            owner = presenter;
        }
        else
        {
            var control = new Control { DataContext = "owner-context", Template = (ControlTemplate)template };
            control.ApplyTemplate();
            owner = control;
        }

        var root = (NativePropertyHost)template.FindName("root", owner);
        var child = (NativeContextBorder)template.FindName("child", owner);
        await Assert.That(root.ChildWasInitializedWhenSet).IsFalse();
        await Assert.That(child.InitializedTemplatedParent).IsSameReferenceAs(owner);
        await Assert.That(child.InitializedVisualParent).IsEqualTo(adopt ? root : null);
        await Assert.That(child.InitializedDataContext).IsEqualTo(adopt ? (object)"owner-context" : null);
    }

    /// <summary>Checks specialized item and inline parenting routes during template initialization.</summary>
    /// <param name="dataTemplate">Whether a content presenter applies a data template.</param>
    /// <param name="inline">Whether the child is inside an inline UI container rather than an item collection.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task SpecializedTemplateChildrenInitialization(bool dataTemplate, bool inline)
    {
        var body = inline
            ? "<TextBlock Name='root'><local:NativeContextInline><local:NativeContextBorder Name='child'/></local:NativeContextInline></TextBlock>"
            : "<ItemsControl Name='root'><ItemsControl.Items><local:NativeContextBorder Name='child'/></ItemsControl.Items></ItemsControl>";
        var templateName = dataTemplate ? "DataTemplate" : "ControlTemplate";
        var template = (FrameworkTemplate)XamlReader.Parse($"<{templateName} xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='clr-namespace:AdornedElementPlaceholderOracle;assembly=AdornedElementPlaceholderOracle'>{body}</{templateName}>");
        FrameworkElement owner;
        if (dataTemplate)
        {
            var presenter = new ContentPresenter { Content = "owner-context", ContentTemplate = (DataTemplate)template };
            presenter.ApplyTemplate();
            owner = presenter;
        }
        else
        {
            var control = new Control { DataContext = "owner-context", Template = (ControlTemplate)template };
            control.ApplyTemplate();
            owner = control;
        }

        var child = (NativeContextBorder)template.FindName("child", owner);
        await Assert.That(child.InitializedDataContext).IsEqualTo((object)"owner-context");
        await Assert.That(child.InitializedTemplatedParent).IsSameReferenceAs(owner);
        await Assert.That(child.InitializedVisualParent).IsNull();
        if (inline)
        {
            var container = (NativeContextInline)child.InitializedLogicalParent!;
            await Assert.That(container.InitializedParent).IsSameReferenceAs(template.FindName("root", owner));
            await Assert.That(container.InitializedDataContext).IsEqualTo((object)"owner-context");
            await Assert.That(container.InitializedTemplatedParent).IsSameReferenceAs(owner);
        }
        else
        {
            await Assert.That(child.InitializedLogicalParent?.GetType().FullName).IsEqualTo("System.Windows.Controls.ItemsControl");
        }
    }

    /// <summary>Checks control-template initialization already has visual and template ownership.</summary>
    /// <param name="deferred">Whether parsed deferred XAML rather than a factory creates the tree.</param>
    /// <param name="explicitContext">Whether the root defines a template data context.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ControlTemplateInitializedSeesAttachedOwnerAndContext(bool deferred, bool explicitContext)
    {
        ControlTemplate template;
        if (deferred)
        {
            var attribute = explicitContext ? " DataContext='explicit-root'" : string.Empty;
            template = (ControlTemplate)XamlReader.Parse($"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='clr-namespace:AdornedElementPlaceholderOracle;assembly=AdornedElementPlaceholderOracle'><local:NativeContextBorder Name='root'{attribute}><local:NativeContextBorder Name='child'/></local:NativeContextBorder></ControlTemplate>");
        }
        else
        {
            var rootFactory = new FrameworkElementFactory(typeof(NativeContextBorder), "root");
            if (explicitContext)
            {
                rootFactory.SetValue(FrameworkElement.DataContextProperty, "explicit-root");
            }

            rootFactory.AppendChild(new FrameworkElementFactory(typeof(NativeContextBorder), "child"));
            template = new ControlTemplate { VisualTree = rootFactory };
        }

        var control = new Control { DataContext = "owner-context", Template = template };
        control.ApplyTemplate();
        var root = (NativeContextBorder)template.FindName("root", control);
        var child = (NativeContextBorder)template.FindName("child", control);
        await Assert.That(root.InitializedDataContext).IsEqualTo((object)(explicitContext ? "explicit-root" : "owner-context"));
        await Assert.That(child.InitializedDataContext).IsEqualTo((object)(explicitContext ? "explicit-root" : "owner-context"));
        await Assert.That(root.InitializedValueSource).IsEqualTo(explicitContext ? BaseValueSource.ParentTemplate : BaseValueSource.Inherited);
        await Assert.That(child.InitializedValueSource).IsEqualTo(BaseValueSource.Inherited);
        await Assert.That(root.InitializedLocalValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(child.InitializedLocalValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(root.InitializedTemplatedParent).IsSameReferenceAs(control);
        await Assert.That(child.InitializedTemplatedParent).IsSameReferenceAs(control);
        await Assert.That(root.InitializedVisualParent).IsSameReferenceAs(control);
        await Assert.That(child.InitializedVisualParent).IsSameReferenceAs(root);
        await Assert.That(VisualTreeHelper.GetParent(root)).IsSameReferenceAs(control);
        await Assert.That(VisualTreeHelper.GetParent(child)).IsSameReferenceAs(root);
    }

    /// <summary>Checks root and child data context before template attachment completes.</summary>
    /// <param name="deferred">Whether parsed deferred XAML rather than a factory creates the tree.</param>
    /// <param name="explicitContext">Whether the root has a template-assigned context.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task InitializedSeesContentItemOrExplicitTemplateContext(bool deferred, bool explicitContext)
    {
        DataTemplate template;
        if (deferred)
        {
            var attribute = explicitContext ? " DataContext='explicit-root'" : string.Empty;
            template = (DataTemplate)XamlReader.Parse($"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:local='clr-namespace:AdornedElementPlaceholderOracle;assembly=AdornedElementPlaceholderOracle'><local:NativeContextBorder Name='root'{attribute}><local:NativeContextBorder Name='child'/></local:NativeContextBorder></DataTemplate>");
        }
        else
        {
            var rootFactory = new FrameworkElementFactory(typeof(NativeContextBorder), "root");
            if (explicitContext)
            {
                rootFactory.SetValue(FrameworkElement.DataContextProperty, "explicit-root");
            }

            rootFactory.AppendChild(new FrameworkElementFactory(typeof(NativeContextBorder), "child"));
            template = new DataTemplate { VisualTree = rootFactory };
        }

        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.ApplyTemplate();
        var root = (NativeContextBorder)template.FindName("root", presenter);
        var child = (NativeContextBorder)template.FindName("child", presenter);
        await Assert.That(root.InitializedDataContext).IsEqualTo((object)(explicitContext ? "explicit-root" : "item"));
        await Assert.That(child.InitializedDataContext).IsEqualTo((object)(explicitContext ? "explicit-root" : "item"));
        await Assert.That(root.InitializedLocalValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(child.InitializedLocalValue).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(root.InitializedValueSource).IsEqualTo(explicitContext ? BaseValueSource.ParentTemplate : BaseValueSource.Inherited);
        await Assert.That(child.InitializedValueSource).IsEqualTo(BaseValueSource.Inherited);
        await Assert.That(root.InitializedTemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(child.InitializedTemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(root.InitializedVisualParent).IsSameReferenceAs(presenter);
        await Assert.That(child.InitializedVisualParent).IsSameReferenceAs(root);
    }
}

/// <summary>Captures native initialization state without altering data-context behavior.</summary>
public sealed class NativeContextBorder : Border
{
    /// <summary>Gets the effective context when Initialized is raised.</summary>
    public object? InitializedDataContext { get; private set; }

    /// <summary>Gets the local context slot when Initialized is raised.</summary>
    public object? InitializedLocalValue { get; private set; }

    /// <summary>Gets the context source when Initialized is raised.</summary>
    public BaseValueSource InitializedValueSource { get; private set; }

    /// <summary>Gets the template owner when Initialized is raised.</summary>
    public DependencyObject? InitializedTemplatedParent { get; private set; }

    /// <summary>Gets the visual parent when Initialized is raised.</summary>
    public DependencyObject? InitializedVisualParent { get; private set; }

    /// <summary>Gets the logical parent when Initialized is raised.</summary>
    public DependencyObject? InitializedLogicalParent { get; private set; }

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        InitializedDataContext = DataContext;
        InitializedLocalValue = ReadLocalValue(DataContextProperty);
        InitializedValueSource = DependencyPropertyHelper.GetValueSource(this, DataContextProperty).BaseValueSource;
        InitializedTemplatedParent = TemplatedParent;
        InitializedVisualParent = VisualTreeHelper.GetParent(this);
        InitializedLogicalParent = Parent;
        base.OnInitialized(e);
    }
}

/// <summary>Offers an explicit writable property with optional child adoption.</summary>
public sealed class NativePropertyHost : FrameworkElement
{
    private FrameworkElement? _hosted;

    /// <summary>Gets or sets whether the setter adopts the child.</summary>
    public bool Adopt { get; set; }

    /// <summary>Gets whether the setter received an already initialized child.</summary>
    public bool ChildWasInitializedWhenSet { get; private set; }

    /// <summary>Gets or sets the hosted framework element.</summary>
    public FrameworkElement? Hosted
    {
        get => _hosted;
        set
        {
            _hosted = value;
            ChildWasInitializedWhenSet = value?.IsInitialized == true;
            if (Adopt && value is not null)
            {
                AddVisualChild(value);
                AddLogicalChild(value);
            }
        }
    }
}

/// <summary>Captures framework-content initialization for an inline container.</summary>
public sealed class NativeContextInline : InlineUIContainer
{
    /// <summary>Gets the parent present during initialization.</summary>
    public DependencyObject? InitializedParent { get; private set; }

    /// <summary>Gets the data context present during initialization.</summary>
    public object? InitializedDataContext { get; private set; }

    /// <summary>Gets the template owner present during initialization.</summary>
    public DependencyObject? InitializedTemplatedParent { get; private set; }

    /// <inheritdoc />
    protected override void OnInitialized(EventArgs e)
    {
        InitializedParent = Parent;
        InitializedDataContext = DataContext;
        InitializedTemplatedParent = TemplatedParent;
        base.OnInitialized(e);
    }
}

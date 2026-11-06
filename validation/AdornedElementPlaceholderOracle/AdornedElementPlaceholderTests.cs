using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Observes the genuine WPF placeholder contract without RPF references.</summary>
[STAThreadExecutor]
public sealed class AdornedElementPlaceholderTests
{
    /// <summary>Checks the public type shape and content metadata.</summary>
    [Test]
    public async Task MetadataMatchesWpfContract()
    {
        var type = typeof(AdornedElementPlaceholder);
        await Assert.That(type.BaseType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(type.IsSealed).IsFalse();
        await Assert.That(typeof(IAddChild).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetCustomAttribute<ContentPropertyAttribute>()!.Name).IsEqualTo("Child");
        var child = type.GetProperty("Child")!;
        await Assert.That(child.PropertyType).IsEqualTo(typeof(UIElement));
        await Assert.That(child.GetMethod!.IsVirtual).IsTrue();
        await Assert.That(child.SetMethod!.IsVirtual).IsTrue();
        await Assert.That(child.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsNull();
        await Assert.That(type.GetProperty("AdornedElement")!.CanWrite).IsFalse();
        await Assert.That(type.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Static).Length).IsEqualTo(0);
    }

    /// <summary>Checks default state and logical/visual enumeration.</summary>
    [Test]
    public async Task FreshPlaceholderHasNoChildrenOrAdornedElement()
    {
        var placeholder = new Probe();
        await Assert.That(placeholder.Child).IsNull();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.Count).IsEqualTo(0);
        await Assert.That(placeholder.Children.MoveNext()).IsFalse();
        await Assert.That(() => placeholder.VisualAt(0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks public visual traversal exposes the native invalid-index details.</summary>
    /// <param name="withChild">Whether the placeholder contains a child.</param>
    /// <param name="index">The invalid child index.</param>
    [Test]
    [Arguments(false, 0)]
    [Arguments(false, -1)]
    [Arguments(true, 1)]
    [Arguments(true, -1)]
    public async Task VisualChildIndexExceptionsExposeNativeDetails(bool withChild, int index)
    {
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        if (withChild)
        {
            placeholder.Child = new Border();
        }

        ArgumentOutOfRangeException? error = null;
        try
        {
            VisualTreeHelper.GetChild(placeholder, index);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            error = exception;
        }

        await Assert.That(error).IsNotNull();
        await Assert.That(error!.ParamName).IsEqualTo("index");
        await Assert.That(error.ActualValue).IsEqualTo((object)index);
        var expected = new ArgumentOutOfRangeException("index", index, "Specified index is out of range or child at index is null. Do not call this method if VisualChildrenCount returns zero, indicating that the Visual has no children.");
        await Assert.That(error.Message).IsEqualTo(expected.Message);
    }

    /// <summary>Checks replacement and clearing update both parent trees.</summary>
    [Test]
    public async Task ChildReplacementMaintainsBothTrees()
    {
        var placeholder = new Probe();
        placeholder.BeginInit();
        var first = new Border();
        var second = new Border();
        placeholder.Child = first;
        placeholder.Child = first;
        await Assert.That(placeholder.Count).IsEqualTo(1);
        await Assert.That(placeholder.VisualAt(0)).IsSameReferenceAs(first);
        await Assert.That(first.Parent).IsSameReferenceAs(placeholder);
        var children = placeholder.Children;
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);
        await Assert.That(children.MoveNext()).IsFalse();
        placeholder.Child = second;
        await Assert.That(first.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(first)).IsNull();
        await Assert.That(second.Parent).IsSameReferenceAs(placeholder);
        await Assert.That(VisualTreeHelper.GetParent(second)).IsSameReferenceAs(placeholder);
        placeholder.Child = null!;
        await Assert.That(second.Parent).IsNull();
        await Assert.That(placeholder.Count).IsEqualTo(0);
    }

    /// <summary>Checks parser null, type and duplicate handling.</summary>
    [Test]
    public async Task AddChildChecksTypeBeforeDuplicate()
    {
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        var parser = (IAddChild)placeholder;
        parser.AddChild(null!);
        await Assert.That(placeholder.Child).IsNull();
        await Assert.That(() => parser.AddChild(new object())).Throws<ArgumentException>().WithParameterName("value");
        var child = new Border();
        parser.AddChild(child);
        parser.AddChild(null!);
        await Assert.That(() => parser.AddChild(new object())).Throws<ArgumentException>().WithParameterName("value");
        await Assert.That(() => parser.AddChild(child)).Throws<ArgumentException>();
        await Assert.That(placeholder.Child).IsSameReferenceAs(child);
    }

    /// <summary>Checks parser text handling.</summary>
    [Test]
    public async Task AddTextAcceptsOnlyWhitespace()
    {
        var parser = (IAddChild)new AdornedElementPlaceholder();
        parser.AddText(string.Empty);
        parser.AddText(" \t\r\n");
        await Assert.That(() => parser.AddText("text")).Throws<ArgumentException>();
        parser.AddText(null!);
    }

    /// <summary>Checks parser exception parameter names and messages.</summary>
    [Test]
    public async Task ParserExceptionsExposeNativeParameterDetails()
    {
        var parser = (IAddChild)new AdornedElementPlaceholder();
        ArgumentException? textError = null;
        ArgumentException? childError = null;
        try
        {
            parser.AddText("text");
        }
        catch (ArgumentException exception)
        {
            textError = exception;
        }

        try
        {
            parser.AddChild(new object());
        }
        catch (ArgumentException exception)
        {
            childError = exception;
        }

        await Assert.That(textError!.ParamName).IsNull();
        await Assert.That(textError.Message).IsEqualTo("'text' text cannot be added because text is not valid in this element.");
        await Assert.That(childError!.ParamName).IsEqualTo("value");
        await Assert.That(childError.Message).IsEqualTo("Parameter is unexpected type 'System.Object'. Expected type is 'System.Windows.UIElement'. (Parameter 'value')");
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        placeholder.Child = new Border();
        ArgumentException? duplicateError = null;
        try
        {
            ((IAddChild)placeholder).AddChild(new Border());
        }
        catch (ArgumentException exception)
        {
            duplicateError = exception;
        }

        await Assert.That(duplicateError!.ParamName).IsNull();
        await Assert.That(duplicateError.Message).IsEqualTo("'System.Windows.Controls.AdornedElementPlaceholder' already has a child and cannot add 'System.Windows.Controls.Border'. 'System.Windows.Controls.AdornedElementPlaceholder' can accept only one child.");
    }

    /// <summary>Checks initialization requires a template parent.</summary>
    [Test]
    public async Task StandaloneInitializationThrows()
    {
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        await Assert.That(() => placeholder.EndInit()).Throws<InvalidOperationException>();
        await Assert.That(placeholder.IsInitialized).IsTrue();
    }

    /// <summary>Checks child assignment retains tree changes when implicit initialization fails.</summary>
    [Test]
    public async Task StandaloneChildAssignmentThrowsAfterAttachingChild()
    {
        var placeholder = new AdornedElementPlaceholder();
        var child = new Border();
        await Assert.That(() => placeholder.Child = child).Throws<InvalidOperationException>();
        await Assert.That(placeholder.Child).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(child)).IsSameReferenceAs(placeholder);
        await Assert.That(placeholder.IsInitialized).IsTrue();
    }

    /// <summary>Checks measure requires a template parent, even without children.</summary>
    [Test]
    public async Task StandaloneMeasureThrows()
    {
        var placeholder = new Probe();
        await Assert.That(() => placeholder.InvokeMeasure(new Size(100, 100))).Throws<InvalidOperationException>();
    }

    /// <summary>Checks arrange forwards the full bounds to the child.</summary>
    [Test]
    public async Task ArrangeOverrideReturnsBounds()
    {
        var placeholder = new Probe();
        await Assert.That(placeholder.InvokeArrange(new Size(70, 40))).IsEqualTo(new Size(70, 40));
    }

    /// <summary>Checks a normal control template has no associated adorned element.</summary>
    [Test]
    public async Task OrdinaryTemplateMeasuresToZero()
    {
        var template = (ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder Name='placeholder'><Border Width='80' Height='30'/></AdornedElementPlaceholder></ControlTemplate>");
        var control = new Control { Template = template };
        control.ApplyTemplate();
        var placeholder = (AdornedElementPlaceholder)template.FindName("placeholder", control);
        await Assert.That(placeholder.Child.IsMeasureValid).IsFalse();
        control.Measure(new Size(200, 200));
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(new Size());
        await Assert.That(placeholder.Child.IsMeasureValid).IsFalse();
    }

    /// <summary>Checks child measurement validity through explicit placeholder construction.</summary>
    [Test]
    public async Task ExplicitChildConstructionInvalidatesMeasure()
    {
        var child = new Border();
        await Assert.That(child.IsMeasureValid).IsTrue();
        child.Width = 80;
        await Assert.That(child.IsMeasureValid).IsFalse();
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        var cleanChild = new Border();
        await Assert.That(cleanChild.IsMeasureValid).IsTrue();
        placeholder.Child = cleanChild;
        await Assert.That(cleanChild.IsMeasureValid).IsTrue();
    }

    /// <summary>Checks factory child validity is governed by size-property assignment.</summary>
    /// <param name="sized">Whether the child factory assigns width and height.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactoryTemplateChildValidityMatchesExplicitProperties(bool sized)
    {
        var rootFactory = new FrameworkElementFactory(typeof(AdornedElementPlaceholder));
        var childFactory = new FrameworkElementFactory(typeof(Border));
        if (sized)
        {
            childFactory.SetValue(FrameworkElement.WidthProperty, 80.0);
            childFactory.SetValue(FrameworkElement.HeightProperty, 30.0);
        }

        rootFactory.AppendChild(childFactory);
        var template = new ControlTemplate { VisualTree = rootFactory };
        var control = new Control { Template = template };
        control.ApplyTemplate();
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(placeholder.Child.IsMeasureValid).IsEqualTo(!sized);
        control.Measure(new Size(200, 200));
        await Assert.That(placeholder.Child.IsMeasureValid).IsEqualTo(!sized);
        await Assert.That(placeholder.DesiredSize).IsEqualTo(new Size());
    }

    /// <summary>Checks parsed child validity is governed by size-property assignment.</summary>
    /// <param name="sized">Whether parsed child markup assigns width and height.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParsedTemplateChildValidityMatchesExplicitProperties(bool sized)
    {
        var properties = sized ? " Width='80' Height='30'" : string.Empty;
        var template = (ControlTemplate)XamlReader.Parse($"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder><Border{properties}/></AdornedElementPlaceholder></ControlTemplate>");
        var control = new Control { Template = template };
        control.ApplyTemplate();
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(control, 0);
        await Assert.That(placeholder.Child.IsMeasureValid).IsEqualTo(!sized);
        control.Measure(new Size(200, 200));
        await Assert.That(placeholder.Child.IsMeasureValid).IsEqualTo(!sized);
    }

    /// <summary>Checks detached data-template loading reports the placeholder initialization failure.</summary>
    [Test]
    public async Task DetachedDataTemplateLoadThrowsXamlParseExceptionWithInitializationCause()
    {
        var template = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder><Border Width='80' Height='30'/></AdornedElementPlaceholder></DataTemplate>");
        Exception? failure = null;
        try
        {
            template.LoadContent();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure!.GetType()).IsEqualTo(typeof(XamlParseException));
        await Assert.That(failure.InnerException!.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure.InnerException.Message).IsEqualTo("Can only use AdornedElementPlaceholder as part of Template.");
    }

    /// <summary>Checks data-template application supplies the presenter before initialization.</summary>
    [Test]
    public async Task AppliedDataTemplateInitializesWithPresenterAndMeasuresZero()
    {
        var template = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder Name='placeholder'><Border Width='80' Height='30'/></AdornedElementPlaceholder></DataTemplate>");
        var presenter = new ContentPresenter { Content = "content", ContentTemplate = template };
        presenter.ApplyTemplate();
        var placeholder = (AdornedElementPlaceholder)template.FindName("placeholder", presenter);
        await Assert.That(placeholder).IsNotNull();
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.AdornedElement).IsNull();
        presenter.Measure(new Size(200, 200));
        await Assert.That(placeholder.DesiredSize).IsEqualTo(new Size());
        await Assert.That(presenter.DesiredSize).IsEqualTo(new Size());
        await Assert.That(placeholder.Child.IsMeasureValid).IsFalse();
    }

    /// <summary>Checks a plain content control applies its data template through a presenter.</summary>
    [Test]
    public async Task PlainContentControlAppliesPlaceholderDataTemplate()
    {
        var template = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><AdornedElementPlaceholder><Border/></AdornedElementPlaceholder></DataTemplate>");
        var control = new ContentControl { Content = "content", ContentTemplate = template };
        control.Measure(new Size(200, 200));
        var presenter = FindDescendant<ContentPresenter>(control);
        await Assert.That(presenter).IsNotNull();
        var placeholder = FindDescendant<AdornedElementPlaceholder>(control);
        await Assert.That(placeholder).IsNotNull();
        await Assert.That(placeholder!.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(new Size());
    }

    private static T? FindDescendant<T>(DependencyObject parent)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T result)
            {
                return result;
            }

            if (FindDescendant<T>(child) is { } descendant)
            {
                return descendant;
            }
        }

        return null;
    }

    /// <summary>Checks retiring a data template clears ownership throughout its old tree.</summary>
    /// <param name="replace">Whether another explicit template replaces the retired template.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetiringDataTemplateClearsOldTemplatedParents(bool replace)
    {
        var template = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border Name='root'><AdornedElementPlaceholder Name='placeholder'><Border Name='child'/></AdornedElementPlaceholder></Border></DataTemplate>");
        var presenter = new ContentPresenter { Content = "content", ContentTemplate = template };
        presenter.ApplyTemplate();
        var root = (Border)template.FindName("root", presenter);
        var placeholder = (AdornedElementPlaceholder)template.FindName("placeholder", presenter);
        var child = (Border)template.FindName("child", presenter);
        await Assert.That(root.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(presenter);
        await Assert.That(child.TemplatedParent).IsSameReferenceAs(presenter);
        presenter.ContentTemplate = replace
            ? (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border/></DataTemplate>")
            : null;
        presenter.Measure(new Size(200, 200));
        await Assert.That(root.TemplatedParent).IsNull();
        await Assert.That(placeholder.TemplatedParent).IsNull();
        await Assert.That(child.TemplatedParent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(root)).IsNull();
        await Assert.That(placeholder.Parent).IsSameReferenceAs(root);
        await Assert.That(child.Parent).IsSameReferenceAs(placeholder);
    }

    /// <summary>Checks the captured single-child enumerator outside its active position.</summary>
    [Test]
    public async Task LogicalEnumeratorCapturesChildAndReturnsNullOutsidePosition()
    {
        var placeholder = new Probe();
        placeholder.BeginInit();
        var first = new Border();
        placeholder.Child = first;
        var children = placeholder.Children;
        await Assert.That(children.Current).IsNull();
        placeholder.Child = new Border();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);
        await Assert.That(children.MoveNext()).IsFalse();
        await Assert.That(children.Current).IsNull();
        children.Reset();
        await Assert.That(children.Current).IsNull();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);
    }

    private sealed class Probe : AdornedElementPlaceholder
    {
        public int Count => VisualChildrenCount;

        public IEnumerator Children => LogicalChildren;

        public Visual VisualAt(int index) => GetVisualChild(index);

        public Size InvokeMeasure(Size constraint) => MeasureOverride(constraint);

        public Size InvokeArrange(Size bounds) => ArrangeOverride(bounds);
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using TUnit.Core.Executors;

namespace AdornedElementPlaceholderOracle;

/// <summary>Records genuine WPF public detached control-template loading.</summary>
[STAThreadExecutor]
public sealed class DetachedControlTemplateTests
{
    /// <summary>Checks factory templates require explicit sealing before detached loading.</summary>
    /// <param name="dataTemplate">Whether a data template supplies the factory tree.</param>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactoryTemplateLoadContentRequiresSealThenCreatesFreshInstances(bool dataTemplate)
    {
        var rootFactory = new FrameworkElementFactory(typeof(Border), "root");
        rootFactory.AppendChild(new FrameworkElementFactory(typeof(Border), "child"));
        FrameworkTemplate template = dataTemplate ? new DataTemplate { VisualTree = rootFactory } : new ControlTemplate { VisualTree = rootFactory };
        await Assert.That(template.IsSealed).IsFalse();
        await Assert.That(() => template.LoadContent()).Throws<InvalidOperationException>();
        await Assert.That(template.IsSealed).IsFalse();
        template.Seal();
        var first = (Border)template.LoadContent();
        await Assert.That(template.IsSealed).IsTrue();
        var second = (Border)template.LoadContent();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first.Child, second.Child)).IsFalse();
        await Assert.That(first.IsInitialized).IsTrue();
        await Assert.That(((FrameworkElement)first.Child).IsInitialized).IsTrue();
        await Assert.That(first.TemplatedParent).IsNull();
        await Assert.That(((FrameworkElement)first.Child).TemplatedParent).IsNull();
    }

    /// <summary>Checks detached ordinary template roots are initialized without an owner.</summary>
    [Test]
    public async Task OrdinaryDetachedRootHasNoTemplatedParent()
    {
        var template = Parse("<Border/>");
        var root = (Border)template.LoadContent();
        await Assert.That(root.IsInitialized).IsTrue();
        await Assert.That(root.TemplatedParent).IsNull();
        await Assert.That(root.Parent).IsNull();
    }

    /// <summary>Checks ownerless template bindings retain target property defaults.</summary>
    [Test]
    public async Task OwnerlessTemplateBindingsUseDefaultValues()
    {
        var template = Parse("<Border Width='{TemplateBinding Width}' Tag='{TemplateBinding Tag}' Background='{TemplateBinding Background}'/>");
        var root = (Border)template.LoadContent();
        await Assert.That(root.IsInitialized).IsTrue();
        await Assert.That(root.TemplatedParent).IsNull();
        await Assert.That(double.IsNaN(root.Width)).IsTrue();
        await Assert.That(root.Tag).IsNull();
        await Assert.That(root.Background).IsNull();
    }

    /// <summary>Checks detached placeholder roots fail with the native parse wrapper.</summary>
    [Test]
    public async Task DetachedPlaceholderFailsWithTemplateRequirement()
    {
        var template = Parse("<AdornedElementPlaceholder/>");
        Exception? failure = null;
        try
        {
            template.LoadContent();
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure!.GetType()).IsEqualTo(typeof(XamlParseException));
        await Assert.That(failure.InnerException!.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure.InnerException.Message).IsEqualTo("Can only use AdornedElementPlaceholder as part of Template.");
    }

    /// <summary>Checks public detached loading and application seal control templates.</summary>
    [Test]
    public async Task ControlTemplateSealingFollowsLoadAndApplication()
    {
        var detached = Parse("<Border/>");
        await Assert.That(detached.IsSealed).IsFalse();
        detached.LoadContent();
        await Assert.That(detached.IsSealed).IsTrue();
        var applied = Parse("<Border/>");
        var control = new Control { Template = applied };
        await Assert.That(applied.IsSealed).IsTrue();
        control.ApplyTemplate();
        await Assert.That(applied.IsSealed).IsTrue();
    }

    /// <summary>Checks public detached loading and application seal data templates.</summary>
    [Test]
    public async Task DataTemplateSealingFollowsLoadAndApplication()
    {
        var detached = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border/></DataTemplate>");
        await Assert.That(detached.IsSealed).IsFalse();
        detached.LoadContent();
        await Assert.That(detached.IsSealed).IsTrue();
        var applied = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Border/></DataTemplate>");
        var presenter = new ContentPresenter { Content = "content", ContentTemplate = applied };
        await Assert.That(applied.IsSealed).IsFalse();
        presenter.ApplyTemplate();
        await Assert.That(applied.IsSealed).IsTrue();
    }

    /// <summary>Checks an explicit template-root data context overrides the presenter's content item.</summary>
    /// <param name="placeholderRoot">Whether the template root is an adorned-element placeholder.</param>
    /// <param name="explicitContext">Whether the template root defines a local data context.</param>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DataTemplateRootLocalContextOverridesContentItem(bool placeholderRoot, bool explicitContext)
    {
        var type = placeholderRoot ? "AdornedElementPlaceholder" : "Border";
        var dataContext = explicitContext ? " DataContext='explicit-root'" : string.Empty;
        var template = (DataTemplate)XamlReader.Parse($"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><{type} Name='root'{dataContext}><Border Name='child'/></{type}></DataTemplate>");
        var item = new object();
        var presenter = new ContentPresenter { Content = item, ContentTemplate = template, DataContext = "outer-context" };
        presenter.ApplyTemplate();
        var root = (FrameworkElement)template.FindName("root", presenter);
        var child = (FrameworkElement)template.FindName("child", presenter);
        await Assert.That(presenter.DataContext).IsSameReferenceAs(item);
        await Assert.That(root.TemplatedParent).IsSameReferenceAs(presenter);
        if (explicitContext)
        {
            await Assert.That(root.ReadLocalValue(FrameworkElement.DataContextProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(DependencyPropertyHelper.GetValueSource(root, FrameworkElement.DataContextProperty).BaseValueSource).IsEqualTo(BaseValueSource.ParentTemplate);
            await Assert.That(root.DataContext).IsEqualTo((object)"explicit-root");
            await Assert.That(child.DataContext).IsEqualTo((object)"explicit-root");
        }
        else
        {
            await Assert.That(root.ReadLocalValue(FrameworkElement.DataContextProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(root.DataContext).IsSameReferenceAs(item);
            await Assert.That(child.DataContext).IsSameReferenceAs(item);
        }

        await Assert.That(child.ReadLocalValue(FrameworkElement.DataContextProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        root.DataContext = "runtime-local";
        await Assert.That(root.ReadLocalValue(FrameworkElement.DataContextProperty)).IsEqualTo((object)"runtime-local");
        await Assert.That(DependencyPropertyHelper.GetValueSource(root, FrameworkElement.DataContextProperty).BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(child.DataContext).IsEqualTo((object)"runtime-local");
        await Assert.That(presenter.DataContext).IsSameReferenceAs(item);
        root.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(root.DataContext).IsEqualTo(explicitContext ? (object)"explicit-root" : item);
    }

    private static ControlTemplate Parse(string body) =>
        (ControlTemplate)XamlReader.Parse($"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>{body}</ControlTemplate>");
}

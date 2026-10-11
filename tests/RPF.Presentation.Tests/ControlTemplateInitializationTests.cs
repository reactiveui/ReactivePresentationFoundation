// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises ownership during control-template factory initialization.</summary>
public sealed class ControlTemplateInitializationTests
{
    /// <summary>The named root in each test template.</summary>
    private const string RootName = "root";

    /// <summary>The named child in each test template.</summary>
    private const string ChildName = "child";

    /// <summary>Applied factory nodes see their owner during initialization, while standalone nodes do not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryNodesObserveOwnerDuringInitialization()
    {
        var rootFactory = new FrameworkElementFactory(typeof(InitializationPanel), RootName);
        rootFactory.AppendChild(new(typeof(InitializationElement), ChildName));
        var template = new ControlTemplate(typeof(Button)) { VisualTree = rootFactory };
        var button = new Button { Template = template };
        await Assert.That(button.ApplyTemplate()).IsTrue();
        var root = (InitializationPanel)template.FindName(RootName, button);
        var child = (InitializationElement)template.FindName(ChildName, button);
        await Assert.That(root.OwnerAtInitialization).IsSameReferenceAs(button);
        await Assert.That(child.OwnerAtInitialization).IsSameReferenceAs(button);
        var standalone = (InitializationPanel)template.LoadContent();
        await Assert.That(standalone.OwnerAtInitialization).IsNull();
        await Assert.That(((InitializationElement)standalone.Children[0]).OwnerAtInitialization).IsNull();
    }

    /// <summary>An obsolete construction releases its owner when initialization replaces the template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantReplacementDoesNotRetainObsoleteOwner()
    {
        var replacement = new ControlTemplate(typeof(Button)) { VisualTree = new(typeof(Border)) };
        InitializationElement? obsolete = null;
        var factory = new FrameworkElementFactory(typeof(InitializationElement));
        factory.SetValue(InitializationElement.CallbackProperty, (Action<InitializationElement>)(element =>
        {
            obsolete = element;
            ((Button)element.TemplatedParent).Template = replacement;
        }));
        var button = new Button { Template = new(typeof(Button)) { VisualTree = factory } };
        await Assert.That(button.ApplyTemplate()).IsFalse();
        await Assert.That(obsolete).IsNotNull();
        await Assert.That(obsolete!.OwnerAtInitialization).IsSameReferenceAs(button);
        await Assert.That(obsolete.TemplatedParent).IsNull();
        await Assert.That(button.ApplyTemplate()).IsTrue();
    }

    /// <summary>Deferred trees initialize their own elements without capturing resources or nested loads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeferredContentRespectsTemplateAndResourceScopes()
    {
        const string markup = "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' " +
            "xmlns:local='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'>" +
            "<Grid x:Name='root'><Grid.Resources>" +
            "<local:ControlTemplateInitializationProbe x:Key='resource'/>" +
            "<ControlTemplate x:Key='nested'><local:ControlTemplateInitializationProbe/></ControlTemplate>" +
            "</Grid.Resources><local:ControlTemplateInitializationProbe x:Name='child'/></Grid></ControlTemplate>";
        var template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse(markup);
        var button = new Button { Template = template };
        await Assert.That(button.ApplyTemplate()).IsTrue();
        var root = (Grid)template.FindName(RootName, button);
        var child = (ControlTemplateInitializationProbe)template.FindName(ChildName, button);
        var resource = (ControlTemplateInitializationProbe)root.Resources["resource"];
        var nested = (ControlTemplate)root.Resources["nested"];
        var nestedStandalone = (ControlTemplateInitializationProbe)nested.LoadContent();
        var standalone = (Grid)template.LoadContent();
        await Assert.That(child.OwnerAtInitialization).IsSameReferenceAs(button);
        await Assert.That(resource.OwnerAtInitialization).IsNull();
        await Assert.That(nestedStandalone.OwnerAtInitialization).IsNull();
        await Assert.That(((ControlTemplateInitializationProbe)standalone.Children[0]).OwnerAtInitialization).IsNull();
    }

    /// <summary>A factory root that records its owner when initialization completes.</summary>
    public sealed class InitializationPanel : StackPanel
    {
        /// <summary>Gets the observed owner.</summary>
        public DependencyObject? OwnerAtInitialization { get; private set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            OwnerAtInitialization = TemplatedParent;
            base.OnInitialized(e);
        }
    }

    /// <summary>A factory child that records its owner and can reenter template selection.</summary>
    public sealed class InitializationElement : Border
    {
        /// <summary>Identifies an optional initialization callback.</summary>
        public static readonly DependencyProperty CallbackProperty = DependencyProperty.Register(
            "Callback",
            typeof(Action<InitializationElement>),
            typeof(InitializationElement),
            new((object?)null));

        /// <summary>Gets the observed owner.</summary>
        public DependencyObject? OwnerAtInitialization { get; private set; }

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            OwnerAtInitialization = TemplatedParent;
            ((Action<InitializationElement>?)GetValue(CallbackProperty))?.Invoke(this);
            base.OnInitialized(e);
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Exercises generated template ownership before node initialization completes.</summary>
public sealed partial class FrameworkInitializationCompilerTests
{
    /// <summary>Compiled data templates create the same presenter-owned placeholder tree as deferred XAML.</summary>
    /// <returns>The real compiled construction assertions.</returns>
    [Test]
    public async Task CompiledDataTemplateAssignsPresenterBeforePlaceholderInitialization()
    {
        const string markup = """
            <UserControl Name="root">
              <UserControl.Resources>
                <DataTemplate x:Key="Row">
                  <AdornedElementPlaceholder><Border Name="child" /></AdornedElementPlaceholder>
                </DataTemplate>
              </UserControl.Resources>
              <ContentControl x:Name="Host" Content="item" ContentTemplate="{StaticResource Row}" />
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            view.Host.Measure(new global::System.Windows.Size(100, 100));
            var presenter = (global::System.Windows.Controls.ContentPresenter)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            var placeholder = (global::System.Windows.Controls.AdornedElementPlaceholder)global::System.Windows.Media.VisualTreeHelper.GetChild(presenter, 0);
            return placeholder.IsInitialized && ReferenceEquals(placeholder.TemplatedParent, presenter) &&
                ReferenceEquals(((global::System.Windows.FrameworkElement)placeholder.Child).TemplatedParent, presenter) && placeholder.AdornedElement is null &&
                placeholder.DesiredSize == default(global::System.Windows.Size);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Compiled control templates assign owner identity while the placeholder is still initializing.</summary>
    /// <returns>The real compiled construction assertions.</returns>
    [Test]
    public async Task CompiledControlTemplateAssignsOwnerBeforePlaceholderInitialization()
    {
        const string markup = """
            <UserControl Name="root">
              <Control x:Name="Host">
                <Control.Template>
                  <ControlTemplate TargetType="Control">
                    <AdornedElementPlaceholder><Border Name="child" /></AdornedElementPlaceholder>
                  </ControlTemplate>
                </Control.Template>
              </Control>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (!view.Host.ApplyTemplate()) return false;
            var placeholder = (global::System.Windows.Controls.AdornedElementPlaceholder)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            return placeholder.IsInitialized && ReferenceEquals(placeholder.TemplatedParent, view.Host) &&
                ReferenceEquals(((global::System.Windows.FrameworkElement)placeholder.Child).TemplatedParent, view.Host);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Visual resources retain their independent ownership while generated template nodes receive theirs.</summary>
    /// <returns>The real compiled resource and visual-tree assertions.</returns>
    [Test]
    public async Task CompiledTemplateDoesNotAssignOwnerToVisualResources()
    {
        const string markup = """
            <UserControl Name="root">
              <Control x:Name="Host">
                <Control.Template>
                  <ControlTemplate TargetType="Control">
                    <Border>
                      <Border.Resources><Border x:Key="Detached" /></Border.Resources>
                      <AdornedElementPlaceholder />
                    </Border>
                  </ControlTemplate>
                </Control.Template>
              </Control>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            if (!view.Host.ApplyTemplate()) return false;
            var root = (global::System.Windows.Controls.Border)global::System.Windows.Media.VisualTreeHelper.GetChild(view.Host, 0);
            var resource = (global::System.Windows.Controls.Border)root.Resources["Detached"];
            var child = (global::System.Windows.FrameworkElement)root.Child;
            return resource.TemplatedParent is null && resource.IsInitialized &&
                child.IsInitialized && ReferenceEquals(child.TemplatedParent, view.Host);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Replacing generated construction through the public extension restores its direct-content contract.</summary>
    /// <returns>The real generated template and replacement-factory observations.</returns>
    [Test]
    public async Task CompiledFactoryReplacementRestoresPortableFactoryBehavior()
    {
        const string markup = """
            <UserControl Name="root">
              <UserControl.Resources><DataTemplate x:Key="Row"><Border /></DataTemplate></UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = (global::System.Windows.DataTemplate)view.Resources["Row"];
            var expected = new global::System.Windows.Controls.Border();
            template.Factory = _ => expected;
            var host = new global::System.Windows.Controls.ContentControl { Content = new object(), ContentTemplate = template };
            host.Measure(new global::System.Windows.Size(100, 100));
            template.Factory = _ => new global::System.Windows.Controls.Border();
            return ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetChild(host, 0), expected) &&
                expected.TemplatedParent is null && !template.IsSealed;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Handwritten template factories do not capture already-realized nested content into the outer scope.</summary>
    /// <returns>The real portable factory ownership observations.</returns>
    [Test]
    public async Task CompiledConsumerPortableFactoryPreservesNestedContentOwnership()
    {
        const string markup = "<UserControl Name=\"root\" />";
        const string verify = """
            var nestedRoot = new global::System.Windows.Controls.Border();
            var nested = new global::System.Windows.Controls.ContentControl
            {
                Content = new object(),
                ContentTemplate = new global::System.Windows.DataTemplate { Factory = _ => nestedRoot }
            };
            var size = new global::System.Windows.Size(100, 100);
            nested.Measure(size);
            if (nestedRoot.TemplatedParent is not null) return false;
            var outer = new global::System.Windows.Controls.ContentPresenter
            {
                Content = new object(),
                ContentTemplate = new global::System.Windows.DataTemplate { Factory = _ => nested }
            };
            outer.Measure(size);
            return ReferenceEquals(nested.TemplatedParent, outer) && nestedRoot.TemplatedParent is null &&
                ReferenceEquals(global::System.Windows.Media.VisualTreeHelper.GetChild(nested, 0), nestedRoot);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Compiler callbacks cannot steal an existing scope or outlive their construction call.</summary>
    /// <param name="controlTemplate">Whether to exercise control-template construction.</param>
    /// <returns>The real consumer ownership assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CompiledFactoryCallbacksStayWithinFreshConstruction(bool controlTemplate)
    {
        const string markup = "<UserControl Name=\"root\" />";
        var controlPath = controlTemplate ? "true" : "false";
        var verify = $$"""
            var foreign = new global::System.Windows.Controls.Border();
            var original = new global::System.Windows.Controls.Control
            {
                Template = new global::System.Windows.Controls.ControlTemplate { Factory = _ => foreign }
            };
            if (!original.ApplyTemplate()) return false;
            var ordinary = new global::System.Windows.Controls.Border();
            var ordinaryOwner = new global::System.Windows.Controls.Grid(); ordinaryOwner.Children.Add(ordinary);
            Action<global::System.Windows.DependencyObject>? retained = null;
            var fresh = new global::System.Windows.Controls.Border();
            Func<object?, Action<global::System.Windows.DependencyObject>, global::System.Windows.FrameworkElement> factory = (_, initialize) =>
            {
                retained = initialize; initialize(foreign); initialize(ordinary); initialize(fresh); return fresh;
            };
            global::System.Windows.FrameworkElement owner;
            if ({{controlPath}})
            {
                var template = new global::System.Windows.Controls.ControlTemplate();
                global::System.Windows.Markup.CompiledTemplate.SetFactory(template, factory);
                var host = new global::System.Windows.Controls.Control { Template = template };
                if (!host.ApplyTemplate()) return false;
                owner = host;
            }
            else
            {
                var template = new global::System.Windows.DataTemplate();
                global::System.Windows.Markup.CompiledTemplate.SetFactory(template, factory);
                var host = new global::System.Windows.Controls.ContentPresenter { Content = new object(), ContentTemplate = template };
                host.Measure(new global::System.Windows.Size(100, 100)); owner = host;
            }
            var unrelated = new global::System.Windows.Controls.Border();
            retained!(unrelated);
            return ReferenceEquals(foreign.TemplatedParent, original) && ReferenceEquals(fresh.TemplatedParent, owner) &&
                unrelated.TemplatedParent is null && ordinary.TemplatedParent is null && ReferenceEquals(ordinary.Parent, ordinaryOwner);
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>A failed generated construction also retires its escaped initialization callback.</summary>
    /// <returns>The real consumer failure and ownership assertions.</returns>
    [Test]
    public async Task CompiledFactoryFailureRetiresInitializationCallback()
    {
        const string markup = "<UserControl Name=\"root\" />";
        const string verify = """
            Action<global::System.Windows.DependencyObject>? retained = null;
            var expected = new InvalidOperationException("factory failure");
            var template = new global::System.Windows.Controls.ControlTemplate();
            global::System.Windows.Markup.CompiledTemplate.SetFactory(template, (_, initialize) =>
            {
                retained = initialize; throw expected;
            });
            var control = new global::System.Windows.Controls.Control { Template = template };
            try { control.ApplyTemplate(); return false; }
            catch (InvalidOperationException exception)
            {
                if (!ReferenceEquals(exception, expected)) return false;
            }
            var unrelated = new global::System.Windows.Controls.Border();
            retained!(unrelated);
            return unrelated.TemplatedParent is null;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Detached compiled control templates initialize ordinary roots and leave template bindings unresolved.</summary>
    /// <returns>The native-matched standalone construction assertions.</returns>
    [Test]
    public async Task CompiledControlTemplateStandaloneContentUsesUnownedDefaults()
    {
        const string markup = """
            <UserControl Name="root">
              <UserControl.Resources>
                <ControlTemplate x:Key="Row" TargetType="Control">
                  <Border Width="{TemplateBinding Width}" Tag="{TemplateBinding Tag}" Background="{TemplateBinding Background}" />
                </ControlTemplate>
              </UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = (global::System.Windows.Controls.ControlTemplate)view.Resources["Row"];
            if (template.IsSealed) return false;
            var root = (global::System.Windows.Controls.Border)template.LoadContent();
            return root.IsInitialized && root.TemplatedParent is null && root.Parent is null && template.IsSealed &&
                double.IsNaN(root.Width) && root.Tag is null && root.Background is null;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Detached compiled templates preserve the canonical placeholder parse-error boundary.</summary>
    /// <param name="templateType">The actual compiled template declaration.</param>
    /// <returns>The native-matched exception assertions.</returns>
    [Test]
    [Arguments("ControlTemplate")]
    [Arguments("DataTemplate")]
    public async Task CompiledStandalonePlaceholderUsesCanonicalParseException(string templateType)
    {
        var markup = $$"""
            <UserControl Name="root">
              <UserControl.Resources>
                <{{templateType}} x:Key="Row"><AdornedElementPlaceholder /></{{templateType}}>
              </UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var template = (global::System.Windows.FrameworkTemplate)view.Resources["Row"];
            try { template.LoadContent(); return false; }
            catch (global::System.Windows.Markup.XamlParseException exception)
            {
                return template.IsSealed && exception.InnerException is InvalidOperationException inner &&
                    inner.Message == "Can only use AdornedElementPlaceholder as part of Template.";
            }
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }

    /// <summary>Generated template definitions seal at the native assignment and presentation boundaries.</summary>
    /// <returns>The native-matched lifecycle and immutability assertions.</returns>
    [Test]
    public async Task CompiledTemplateSealingFollowsCanonicalLifecycle()
    {
        const string markup = """
            <UserControl Name="root">
              <UserControl.Resources>
                <ControlTemplate x:Key="Control"><Border /></ControlTemplate>
                <DataTemplate x:Key="Data"><Border /></DataTemplate>
              </UserControl.Resources>
            </UserControl>
            """;
        const string verify = """
            var view = new View(); view.InitializeComponent();
            var controlTemplate = (global::System.Windows.Controls.ControlTemplate)view.Resources["Control"];
            var dataTemplate = (global::System.Windows.DataTemplate)view.Resources["Data"];
            if (controlTemplate.IsSealed || dataTemplate.IsSealed) return false;
            var control = new global::System.Windows.Controls.Control { Template = controlTemplate };
            if (!controlTemplate.IsSealed) return false;
            var presenter = new global::System.Windows.Controls.ContentPresenter { Content = new object(), ContentTemplate = dataTemplate };
            if (dataTemplate.IsSealed || !presenter.ApplyTemplate() || !dataTemplate.IsSealed) return false;
            try { controlTemplate.Factory = _ => new global::System.Windows.Controls.Border(); return false; }
            catch (InvalidOperationException) { }
            try { dataTemplate.Factory = _ => new global::System.Windows.Controls.Border(); return false; }
            catch (InvalidOperationException) { }
            return true;
            """;
        await Assert.That(await ExecuteAsync(markup, verify)).IsTrue();
    }
}

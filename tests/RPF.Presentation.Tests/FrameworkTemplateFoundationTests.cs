// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the canonical template base against actual factory construction and admission.</summary>
public sealed class FrameworkTemplateFoundationTests
{
    /// <summary>The standard available size used by the visual-tree tests.</summary>
    private const double AvailableSize = 100;

    /// <summary>The opacity applied by the template trigger.</summary>
    private const double TriggerOpacity = 0.5;

    /// <summary>The canonical data factory root name.</summary>
    private const string DataRootName = "dataRoot";

    /// <summary>The reused data root name.</summary>
    private const string RetainedName = "retained";

    /// <summary>The shared data root name.</summary>
    private const string SharedName = "shared";

    /// <summary>Factory trees create independent roots while deferred-content flags retain their canonical meaning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisualTreeCreatesFreshScopedInstancesWithoutDeferredContent()
    {
        var factory = new FrameworkElementFactory(typeof(Border), "part");
        var template = new ControlTemplate { VisualTree = factory };
        await Assert.That(template.IsSealed).IsFalse();
        await Assert.That(() => template.LoadContent()).Throws<InvalidOperationException>();
        template.Seal();
        var first = (Border)template.LoadContent();
        var second = (Border)template.LoadContent();
        await Assert.That(first).IsNotSameReferenceAs(second);
        await Assert.That(NameScope.GetNameScope(first)!.FindName("part")).IsSameReferenceAs(first);
        await Assert.That(NameScope.GetNameScope(second)!.FindName("part")).IsSameReferenceAs(second);
        await Assert.That(template.HasContent).IsFalse();
        await Assert.That(template.ShouldSerializeVisualTree()).IsTrue();
        await Assert.That(template.IsSealed).IsTrue();
    }

    /// <summary>Applying a factory tree uses the normal control ownership, names and trigger lifecycle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlAppliesCanonicalTreeAndSeparatesDefinitionNames()
    {
        var definition = new object();
        var template = new ControlTemplate(typeof(Control))
        {
            VisualTree = new(typeof(Border), "part"),
        };
        template.RegisterName("part", definition);
        template.Resources["template-resource"] = definition;
        var trigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = true };
        trigger.Setters.Add(new Setter(UIElement.OpacityProperty, TriggerOpacity));
        template.Triggers.Add(trigger);
        var control = new Control { Template = template };
        var applied = control.ApplyTemplate();
        var root = (Border)template.FindName("part", control);
        await Assert.That(applied).IsTrue();
        await Assert.That(root.TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(((INameScope)template).FindName("part")).IsSameReferenceAs(definition);
        await Assert.That(root.FindResource("template-resource")).IsSameReferenceAs(definition);
        await Assert.That(control.Opacity).IsEqualTo(TriggerOpacity);
        await Assert.That(template.IsSealed).IsTrue();
        await Assert.That(template.Resources.IsReadOnly).IsTrue();
        await Assert.That(CaptureFailure(() => template.VisualTree = new(typeof(Border)))).IsTypeOf<InvalidOperationException>();
        await Assert.That(CaptureFailure(() => template.Factory = static _ => new Border())).IsTypeOf<InvalidOperationException>();
        await Assert.That(CaptureFailure(() => template.Triggers.Clear())).IsTypeOf<InvalidOperationException>();
        await Assert.That(CaptureFailure(() => template.FindName("part", new Control()))).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Independent data loads use the base contract and preserve item-aware portable construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataTemplateInheritsLoadAndPreservesItemFactory()
    {
        var empty = new DataTemplate();
        await Assert.That(empty.LoadContent()).IsNull();
        var item = new object();
        object? observed = null;
        var template = new DataTemplate(typeof(string))
        {
            Factory = value =>
            {
                observed = value;
                return new Border();
            },
        };
        var control = new ContentControl { Content = item, ContentTemplate = template };
        control.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(observed).IsSameReferenceAs(item);
        await Assert.That(template.DataTemplateKey).IsEqualTo(new DataTemplateKey(typeof(string)));
        template.Seal();
        await Assert.That(CaptureFailure(() => template.DataType = typeof(int))).IsTypeOf<InvalidOperationException>();
        await Assert.That(CaptureFailure(() => template.Factory = static _ => new Border())).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Canonical data trees retain the actual presenter scope and resources across replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataTemplateNamesAndResourcesFollowRetainedPresentation()
    {
        var marker = new object();
        var template = new DataTemplate
        {
            VisualTree = new(typeof(Border), DataRootName),
        };
        template.Resources["data-resource"] = marker;
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(AvailableSize, AvailableSize));
        var root = (Border)template.FindName(DataRootName, presenter);
        await Assert.That(root.DataContext).IsEqualTo("item");
        await Assert.That(root.FindResource("data-resource")).IsSameReferenceAs(marker);
        await Assert.That(template.IsSealed).IsTrue();
        presenter.ContentTemplate = new DataTemplate { VisualTree = new(typeof(Border), "replacement") };
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(CaptureFailure(() => template.FindName(DataRootName, presenter))).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Template changes during a portable factory invalidate its pending result before admission.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingVisualDefinitionDuringFactoryRejectsPendingRoot()
    {
        var obsolete = new Border();
        var template = new ControlTemplate();
        template.Factory = _ =>
        {
            template.VisualTree = new(typeof(Border));
            template.Factory = null;
            return obsolete;
        };
        var control = new Control { Template = template };
        await Assert.That(control.ApplyTemplate()).IsFalse();
        await Assert.That(obsolete.VisualParent).IsNull();
        await Assert.That(obsolete.TemplatedParent).IsNull();
        await Assert.That(control.ApplyTemplate()).IsTrue();
    }

    /// <summary>Sealing resources seals contained template definitions and lazily requested trigger collections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SealingResourcesSealsContainedTemplatesAndLateTriggers()
    {
        var inner = new DataTemplate { VisualTree = new(typeof(Border)) };
        var outer = new ControlTemplate();
        outer.Resources["inner"] = inner;
        outer.Seal();
        await Assert.That(inner.IsSealed).IsTrue();
        await Assert.That(inner.VisualTree.IsSealed).IsTrue();
        await Assert.That(CaptureFailure(() => inner.Triggers.Add(new Trigger()))).IsTypeOf<InvalidOperationException>();
        await Assert.That(CaptureFailure(() => inner.Resources["late"] = new())).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Implicit data selection consumes the actual canonical resource key before the portable type-key fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitDataTemplateUsesTemplateKey()
    {
        var root = new Border();
        var template = new DataTemplate(typeof(string)) { Factory = _ => root };
        var presenter = new ContentPresenter { Content = "item" };
        presenter.Resources[template.DataTemplateKey] = template;
        presenter.Resources[typeof(string)] = new DataTemplate { Factory = static _ => throw new InvalidOperationException("Wrong resource key.") };
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(root.VisualParent).IsSameReferenceAs(presenter);
        await Assert.That(root.DataContext).IsEqualTo("item");
    }

    /// <summary>Retiring data presentation clears resource ownership even when the root is reused directly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetiredDataRootDoesNotClaimDirectPresentation()
    {
        var root = new Border { Name = RetainedName };
        var template = new DataTemplate { Factory = _ => root };
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(template.FindName(RetainedName, presenter)).IsSameReferenceAs(root);
        presenter.ContentTemplate = null;
        presenter.Content = root;
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(CaptureFailure(() => template.FindName(RetainedName, presenter))).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A rejected shared data root preserves its existing owner's context and name association.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataFactoryCannotClaimAnotherPresentersRoot()
    {
        var root = new Border { Name = SharedName };
        var firstTemplate = new DataTemplate { Factory = _ => root };
        var first = new ContentPresenter { Content = "first", ContentTemplate = firstTemplate };
        first.Measure(new(AvailableSize, AvailableSize));
        var secondTemplate = new DataTemplate { Factory = _ => root };
        var second = new ContentPresenter { Content = "second", ContentTemplate = secondTemplate };
        await Assert.That(CaptureFailure(() => second.Measure(new(AvailableSize, AvailableSize)))).IsTypeOf<InvalidOperationException>();
        await Assert.That(root.DataContext).IsEqualTo("first");
        await Assert.That(firstTemplate.FindName(SharedName, first)).IsSameReferenceAs(root);
        await Assert.That(CaptureFailure(() => secondTemplate.FindName(SharedName, second))).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A definition edited by a data factory leaves its obsolete result unadmitted and retries next measure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChangingDataFactoryRejectsPendingRoot()
    {
        var obsolete = new Border();
        var current = new Border();
        var template = new DataTemplate();
        template.Factory = _ =>
        {
            template.Factory = _ => current;
            return obsolete;
        };
        var presenter = new ContentPresenter { Content = "item", ContentTemplate = template };
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(obsolete.VisualParent).IsNull();
        presenter.InvalidateMeasure();
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(current.VisualParent).IsSameReferenceAs(presenter);
    }

    /// <summary>Base ownership and canonical serialization attributes remain observable through reflection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataDeclaresCanonicalOwnersAndAmbientFlags()
    {
        var load = typeof(DataTemplate).GetMethod(nameof(DataTemplate.LoadContent))!;
        var find = typeof(ControlTemplate).GetMethod(nameof(ControlTemplate.FindName))!;
        var resources = typeof(FrameworkTemplate).GetProperty(nameof(FrameworkTemplate.Resources))!;
        await Assert.That(load.DeclaringType).IsEqualTo(typeof(FrameworkTemplate));
        await Assert.That(load.ReturnType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(find.DeclaringType).IsEqualTo(typeof(FrameworkTemplate));
        await Assert.That(typeof(FrameworkTemplate).IsAbstract).IsTrue();
        await Assert.That(resources.GetCustomAttribute<AmbientAttribute>()).IsNotNull();
        await Assert.That(resources.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()!.Visibility).IsEqualTo(DesignerSerializationVisibility.Content);
        var ambient = (IQueryAmbient)new ControlTemplate();
        await Assert.That(ambient.IsAmbientPropertyAvailable("Resources")).IsFalse();
        await Assert.That(ambient.IsAmbientPropertyAvailable("Template")).IsFalse();
        await Assert.That(ambient.IsAmbientPropertyAvailable("VisualTree")).IsTrue();
    }

    /// <summary>Captures an observable synchronous mutation failure.</summary>
    /// <param name="action">The operation under test.</param>
    /// <returns>The thrown failure, or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}

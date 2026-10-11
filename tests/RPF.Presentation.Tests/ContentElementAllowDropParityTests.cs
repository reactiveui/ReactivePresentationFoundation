// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks AllowDrop ownership and framework inheritance.</summary>
public sealed class ContentElementAllowDropParityTests
{
    /// <summary>Bounds the sequential foreign-thread probe.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>Framework metadata inherits while the two core owners use plain metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnersSharePropertyAndFrameworkTypesOverrideMetadata()
    {
        _ = new FrameworkElement();
        _ = new FrameworkContentElement();
        var property = UIElement.AllowDropProperty;
        var contentProperty = ContentElement.AllowDropProperty;
        var visualMetadata = property.GetMetadata(typeof(UIElement));
        var contentMetadata = property.GetMetadata(typeof(ContentElement));
        var frameworkMetadata = property.GetMetadata(typeof(FrameworkElement));
        var frameworkContentMetadata = property.GetMetadata(typeof(FrameworkContentElement));
        var field = typeof(ContentElement).GetField(nameof(ContentElement.AllowDropProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var accessor = typeof(ContentElement).GetProperty(nameof(ContentElement.AllowDrop), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        await Assert.That(contentProperty).IsSameReferenceAs(property);
        await Assert.That(field).IsNotNull();
        await Assert.That(field!.IsInitOnly && field.FieldType == typeof(DependencyProperty)).IsTrue();
        await Assert.That(accessor).IsNotNull();
        await Assert.That(accessor!.PropertyType == typeof(bool) && accessor.GetMethod!.IsPublic && accessor.SetMethod!.IsPublic).IsTrue();
        await Assert.That(visualMetadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That(contentMetadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That((bool)visualMetadata.DefaultValue!).IsFalse();
        await Assert.That((bool)contentMetadata.DefaultValue!).IsFalse();
        await Assert.That(frameworkMetadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(frameworkContentMetadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(((FrameworkPropertyMetadata)frameworkMetadata).Inherits).IsTrue();
        await Assert.That(((FrameworkPropertyMetadata)frameworkContentMetadata).Inherits).IsTrue();
        await Assert.That((bool)frameworkMetadata.DefaultValue!).IsFalse();
        await Assert.That((bool)frameworkContentMetadata.DefaultValue!).IsFalse();
    }

    /// <summary>Plain content stores a local Boolean and preserves dispatcher access checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainContentUsesLocalValueAndOwnerThread()
    {
        var element = new ContentElement();
        var initial = element.AllowDrop;
        var initialLocal = element.ReadLocalValue(ContentElement.AllowDropProperty);
        element.AllowDrop = true;
        var set = element.AllowDrop;
        var local = element.ReadLocalValue(ContentElement.AllowDropProperty);
        var nullFailure = CaptureFailure(() => element.SetValue(ContentElement.AllowDropProperty, null!));
        var typeFailure = CaptureFailure(() => element.SetValue(ContentElement.AllowDropProperty, "true"));
        Exception? readFailure = null;
        Exception? writeFailure = null;
        var worker = new Thread(() =>
        {
            readFailure = CaptureFailure(() => _ = element.AllowDrop);
            writeFailure = CaptureFailure(() => element.AllowDrop = false);
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
        if (!joined)
        {
            throw new TimeoutException("The foreign-thread AllowDrop probe did not finish.");
        }

        var afterWorker = element.AllowDrop;
        element.ClearValue(ContentElement.AllowDropProperty);
        var cleared = element.AllowDrop;
        var clearedLocal = element.ReadLocalValue(ContentElement.AllowDropProperty);

        await Assert.That(initial).IsFalse();
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(set && (bool)local).IsTrue();
        await Assert.That(nullFailure).IsTypeOf<ArgumentException>();
        await Assert.That(typeFailure).IsTypeOf<ArgumentException>();
        await Assert.That(joined).IsTrue();
        await Assert.That(readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(afterWorker).IsTrue();
        await Assert.That(cleared).IsFalse();
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>A visual child tracks inherited changes and its own local override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkVisualChildInheritsAndClearingRestoresParentValue()
    {
        var child = new Border();
        var parent = new Border { AllowDrop = true, Child = child };
        var inherited = child.AllowDrop;
        var inheritedLocal = child.ReadLocalValue(UIElement.AllowDropProperty);
        child.AllowDrop = false;
        var overridden = child.AllowDrop;
        parent.AllowDrop = false;
        parent.AllowDrop = true;
        var retainedOverride = child.AllowDrop;
        child.ClearValue(UIElement.AllowDropProperty);
        var restored = child.AllowDrop;
        parent.AllowDrop = false;
        var changed = child.AllowDrop;

        await Assert.That(inherited).IsTrue();
        await Assert.That(inheritedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(overridden || retainedOverride).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That(changed).IsFalse();
    }

    /// <summary>A content child follows its containing framework content element across reparenting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentChildInheritsLocalOverridesAndReparenting()
    {
        var first = new Span { AllowDrop = true };
        var second = new Span();
        var child = new Run();
        first.Inlines.Add(child);
        var inherited = child.AllowDrop;
        var localBefore = child.ReadLocalValue(ContentElement.AllowDropProperty);
        child.AllowDrop = false;
        var overridden = child.AllowDrop;
        child.ClearValue(ContentElement.AllowDropProperty);
        var restored = child.AllowDrop;
        _ = first.Inlines.Remove(child);
        var detached = child.AllowDrop;
        second.Inlines.Add(child);
        var reparented = child.AllowDrop;
        second.AllowDrop = true;
        var changed = child.AllowDrop;

        await Assert.That(inherited).IsTrue();
        await Assert.That(localBefore).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(overridden).IsFalse();
        await Assert.That(restored).IsTrue();
        await Assert.That(detached || reparented).IsFalse();
        await Assert.That(changed).IsTrue();
    }

    /// <summary>Logical content inherits from its framework visual owner and follows a new owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentControlToRunInheritsAcrossOwnerChanges()
    {
        var child = new Run();
        var first = new ContentControl { AllowDrop = true, Content = child };
        var second = new ContentControl();
        var inherited = child.AllowDrop;
        first.Content = null;
        var detached = child.AllowDrop;
        second.Content = child;
        var reparented = child.AllowDrop;
        second.AllowDrop = true;
        var changed = child.AllowDrop;
        child.AllowDrop = false;
        var overridden = child.AllowDrop;
        child.ClearValue(ContentElement.AllowDropProperty);
        var restored = child.AllowDrop;

        await Assert.That(inherited).IsTrue();
        await Assert.That(detached || reparented).IsFalse();
        await Assert.That(changed).IsTrue();
        await Assert.That(overridden).IsFalse();
        await Assert.That(restored).IsTrue();
    }

    /// <summary>Captures a synchronous dependency-property failure.</summary>
    /// <param name="action">The operation to attempt.</param>
    /// <returns>The original exception, or null.</returns>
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

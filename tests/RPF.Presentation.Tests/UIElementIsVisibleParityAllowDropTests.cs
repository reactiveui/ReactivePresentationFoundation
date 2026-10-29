// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF AllowDrop API and dependency-property contract.</summary>
public sealed class UIElementIsVisibleParityAllowDropTests
{
    /// <summary>The maximum wait for a foreign-thread access probe.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The declared public field, CLR accessors and metadata match the WPF owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllowDropApiAndMetadataMatchWpf()
    {
        var type = typeof(UIElement);
        var field = type.GetField(nameof(UIElement.AllowDropProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var property = type.GetProperty(nameof(UIElement.AllowDrop), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var dependencyProperty = UIElement.AllowDropProperty;
        var metadata = dependencyProperty.GetMetadata(type);
        var fieldState = new NullabilityInfoContext().Create(field!).ReadState;
        var trueIsValid = dependencyProperty.IsValidValue(true);
        var falseIsValid = dependencyProperty.IsValidValue(false);
        var nullIsValid = dependencyProperty.IsValidValue(null!);
        var stringIsValid = dependencyProperty.IsValidValue("true");

        await Assert.That(field).IsNotNull();
        await Assert.That(field!.IsInitOnly).IsTrue();
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(fieldState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod!.IsPublic).IsTrue();
        await Assert.That(dependencyProperty.Name).IsEqualTo(nameof(UIElement.AllowDrop));
        await Assert.That(dependencyProperty.OwnerType).IsEqualTo(type);
        await Assert.That(dependencyProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(dependencyProperty.ReadOnly).IsFalse();
        await Assert.That(dependencyProperty.ValidateValueCallback).IsNull();
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue!).IsFalse();
        await Assert.That(metadata.PropertyChangedCallback).IsNull();
        await Assert.That(metadata.CoerceValueCallback).IsNull();
        await Assert.That(trueIsValid).IsTrue();
        await Assert.That(falseIsValid).IsTrue();
        await Assert.That(nullIsValid).IsFalse();
        await Assert.That(stringIsValid).IsFalse();
    }

    /// <summary>Local CLR and dependency-property writes work identically on the owner and a derived element.</summary>
    /// <param name="derived">Whether to use a derived element.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AssignmentsRejectInvalidValuesAndClearToDefault(bool derived)
    {
        UIElement element = derived ? new DerivedElement() : new UIElement();
        var initial = element.AllowDrop;
        var initialLocal = element.ReadLocalValue(UIElement.AllowDropProperty);
        element.AllowDrop = true;
        var clrValue = element.AllowDrop;
        var clrLocal = (bool)element.ReadLocalValue(UIElement.AllowDropProperty);
        var nullFailure = CaptureFailure(() => element.SetValue(UIElement.AllowDropProperty, null!));
        var stringFailure = CaptureFailure(() => element.SetValue(UIElement.AllowDropProperty, "true"));
        var afterInvalid = element.AllowDrop;
        var afterInvalidLocal = (bool)element.ReadLocalValue(UIElement.AllowDropProperty);
        element.SetValue(UIElement.AllowDropProperty, false);
        var directValue = element.AllowDrop;
        var directLocal = (bool)element.ReadLocalValue(UIElement.AllowDropProperty);
        element.ClearValue(UIElement.AllowDropProperty);
        var cleared = element.AllowDrop;
        var clearedLocal = element.ReadLocalValue(UIElement.AllowDropProperty);

        await Assert.That(initial).IsFalse();
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(clrValue).IsTrue();
        await Assert.That(clrLocal).IsTrue();
        await Assert.That(nullFailure).IsTypeOf<ArgumentException>();
        await Assert.That(stringFailure).IsTypeOf<ArgumentException>();
        await Assert.That(afterInvalid).IsTrue();
        await Assert.That(afterInvalidLocal).IsTrue();
        await Assert.That(directValue).IsFalse();
        await Assert.That(directLocal).IsFalse();
        await Assert.That(cleared).IsFalse();
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Framework metadata enables inheritance while the UIElement owner retains its original metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkElementMetadataEnablesInheritance()
    {
        _ = new FrameworkElement();
        _ = new Border();
        var dependencyProperty = UIElement.AllowDropProperty;
        var ownerMetadata = dependencyProperty.GetMetadata(typeof(UIElement));
        var frameworkMetadata = dependencyProperty.GetMetadata(typeof(FrameworkElement));
        var borderMetadata = dependencyProperty.GetMetadata(typeof(Border));

        await Assert.That(ownerMetadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That((bool)ownerMetadata.DefaultValue!).IsFalse();
        await Assert.That(frameworkMetadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(((FrameworkPropertyMetadata)frameworkMetadata).Inherits).IsTrue();
        await Assert.That((bool)frameworkMetadata.DefaultValue!).IsFalse();
        await Assert.That(frameworkMetadata.PropertyChangedCallback).IsNull();
        await Assert.That(frameworkMetadata.CoerceValueCallback).IsNull();
        await Assert.That(borderMetadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(((FrameworkPropertyMetadata)borderMetadata).Inherits).IsTrue();
    }

    /// <summary>Framework descendants inherit and restore the current value across local overrides and reparenting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkChildInheritsUpdatesOverridesAndReparents()
    {
        var child = new Border();
        var parent = new Border { Child = child, AllowDrop = true };
        var initialChild = child.AllowDrop;
        var initialChildLocal = child.ReadLocalValue(UIElement.AllowDropProperty);
        parent.AllowDrop = false;
        var updated = child.AllowDrop;
        child.AllowDrop = true;
        parent.AllowDrop = true;
        parent.AllowDrop = false;
        var overridden = child.AllowDrop;
        var childLocal = (bool)child.ReadLocalValue(UIElement.AllowDropProperty);
        child.ClearValue(UIElement.AllowDropProperty);
        var afterClear = child.AllowDrop;
        var clearedLocal = child.ReadLocalValue(UIElement.AllowDropProperty);
        parent.AllowDrop = true;
        var restored = child.AllowDrop;
        parent.Child = null;
        var detached = child.AllowDrop;
        var replacement = new Border { Child = child, AllowDrop = true };
        var reparented = child.AllowDrop;
        replacement.AllowDrop = false;
        var reparentedUpdated = child.AllowDrop;

        await Assert.That(initialChild).IsTrue();
        await Assert.That(initialChildLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(updated).IsFalse();
        await Assert.That(overridden).IsTrue();
        await Assert.That(childLocal).IsTrue();
        await Assert.That(afterClear).IsFalse();
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(restored).IsTrue();
        await Assert.That(detached).IsFalse();
        await Assert.That(reparented).IsTrue();
        await Assert.That(reparentedUpdated).IsFalse();
    }

    /// <summary>Plain UIElements retain non-inheriting owner metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainUIElementDoesNotInheritAllowDrop()
    {
        var parent = new VisualParent { AllowDrop = true };
        var child = new UIElement();
        parent.Add(child);
        var initial = child.AllowDrop;
        var local = child.ReadLocalValue(UIElement.AllowDropProperty);
        parent.AllowDrop = false;
        parent.AllowDrop = true;
        var afterChanges = child.AllowDrop;

        await Assert.That(initial).IsFalse();
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(afterChanges).IsFalse();
    }

    /// <summary>CLR access retains dependency-object dispatcher affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadCannotReadOrWriteAllowDrop()
    {
        var element = new UIElement();
        Exception? readFailure = null;
        Exception? writeFailure = null;
        var worker = new Thread(() =>
        {
            readFailure = CaptureFailure(() => _ = element.AllowDrop);
            writeFailure = CaptureFailure(() => element.AllowDrop = true);
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
        var value = element.AllowDrop;
        var local = element.ReadLocalValue(UIElement.AllowDropProperty);

        await Assert.That(joined).IsTrue();
        await Assert.That(readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(value).IsFalse();
        await Assert.That(local).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Captures a synchronous assignment failure on the owner thread.</summary>
    /// <param name="action">The property assignment.</param>
    /// <returns>The exception, or null if the assignment succeeded.</returns>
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

    /// <summary>Uses inherited owner metadata without overriding the property.</summary>
    private sealed class DerivedElement : UIElement;

    /// <summary>Exposes visual attachment without introducing framework metadata.</summary>
    private sealed class VisualParent : UIElement
    {
        /// <summary>Attaches a child visual.</summary>
        /// <param name="child">The visual child.</param>
        internal void Add(UIElement child) => AddVisualChild(child);
    }
}

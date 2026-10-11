// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the nonvisual Tag and ToolTip contracts against native WPF.</summary>
public sealed class FrameworkContentElementTagToolTipParityTests
{
    /// <summary>The initial binding source value.</summary>
    private const string InitialValue = "first";

    /// <summary>The updated binding source value.</summary>
    private const string UpdatedValue = "second";

    /// <summary>Both properties retain their native public shape and dependency-property identity.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PublicApiAndMetadataMatchNative()
    {
        var type = typeof(FrameworkContentElement);
        var tag = type.GetProperty(nameof(FrameworkContentElement.Tag), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var toolTip = type.GetProperty(nameof(FrameworkContentElement.ToolTip), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var tagField = type.GetField(nameof(FrameworkContentElement.TagProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var toolTipField = type.GetField(nameof(FrameworkContentElement.ToolTipProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var tagProperty = FrameworkContentElement.TagProperty;
        var toolTipProperty = FrameworkContentElement.ToolTipProperty;
        var tagMetadata = (FrameworkPropertyMetadata)tagProperty.GetMetadata(typeof(Run));
        var toolTipMetadata = (FrameworkPropertyMetadata)toolTipProperty.GetMetadata(typeof(Run));
        var bindable = toolTip?.GetCustomAttribute<BindableAttribute>();
        var category = toolTip?.GetCustomAttribute<System.ComponentModel.CategoryAttribute>();

        await Assert.That(tag).IsNotNull();
        await Assert.That(toolTip).IsNotNull();
        await Assert.That(tag!.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(toolTip!.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(tag.GetMethod!.IsPublic).IsTrue();
        await Assert.That(tag.SetMethod!.IsPublic).IsTrue();
        await Assert.That(tag.GetMethod.IsVirtual).IsFalse();
        await Assert.That(tag.SetMethod.IsVirtual).IsFalse();
        await Assert.That(toolTip.GetMethod!.IsPublic).IsTrue();
        await Assert.That(toolTip.SetMethod!.IsPublic).IsTrue();
        await Assert.That(toolTip.GetMethod.IsVirtual).IsFalse();
        await Assert.That(toolTip.SetMethod.IsVirtual).IsFalse();
        await Assert.That(tagField!.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(toolTipField!.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(tagField.IsInitOnly).IsTrue();
        await Assert.That(toolTipField.IsInitOnly).IsTrue();
        await Assert.That(tagProperty).IsSameReferenceAs(FrameworkElement.TagProperty);
        await Assert.That(toolTipProperty).IsSameReferenceAs(FrameworkElement.ToolTipProperty);
        await Assert.That(toolTipProperty).IsSameReferenceAs(ToolTipService.ToolTipProperty);
        await Assert.That(tagProperty.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(toolTipProperty.OwnerType).IsEqualTo(typeof(ToolTipService));
        await Assert.That(tagProperty.Name).IsEqualTo("Tag");
        await Assert.That(toolTipProperty.Name).IsEqualTo("ToolTip");
        await Assert.That(tagProperty.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(toolTipProperty.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(tagProperty.ReadOnly).IsFalse();
        await Assert.That(toolTipProperty.ReadOnly).IsFalse();
        await Assert.That(bindable?.Bindable).IsTrue();
        await Assert.That(category?.Category).IsEqualTo("Appearance");
        await AssertMetadata(tagMetadata);
        await AssertMetadata(toolTipMetadata);
    }

    /// <summary>Wrappers, raw property access, explicit null and clearing agree on a Run.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LocalValuesAndClearUseTheSharedProperties()
    {
        var run = new Run();
        var first = new object();
        var second = new object();
        var initialTag = run.Tag;
        var initialTip = run.ToolTip;
        var initialLocalTag = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var initialLocalTip = run.ReadLocalValue(FrameworkContentElement.ToolTipProperty);
        run.Tag = first;
        run.SetValue(FrameworkContentElement.ToolTipProperty, second);
        var setTag = run.GetValue(FrameworkContentElement.TagProperty);
        var setLocalTag = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var setTip = run.ToolTip;
        var setServiceTip = ToolTipService.GetToolTip(run);
        run.Tag = null;
        ToolTipService.SetToolTip(run, null);
        var nullTag = run.Tag;
        var nullTip = run.ToolTip;
        var nullLocalTag = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var nullLocalTip = run.ReadLocalValue(FrameworkContentElement.ToolTipProperty);
        run.ClearValue(FrameworkContentElement.TagProperty);
        run.ClearValue(FrameworkContentElement.ToolTipProperty);
        var clearedTag = run.Tag;
        var clearedTip = run.ToolTip;
        var clearedLocalTag = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var clearedLocalTip = run.ReadLocalValue(FrameworkContentElement.ToolTipProperty);
        await Assert.That(initialTag).IsNull();
        await Assert.That(initialTip).IsNull();
        await Assert.That(initialLocalTag).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(initialLocalTip).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(setTag).IsSameReferenceAs(first);
        await Assert.That(setLocalTag).IsSameReferenceAs(first);
        await Assert.That(setTip).IsSameReferenceAs(second);
        await Assert.That(setServiceTip).IsSameReferenceAs(second);
        await Assert.That(nullTag).IsNull();
        await Assert.That(nullTip).IsNull();
        await Assert.That(nullLocalTag).IsNull();
        await Assert.That(nullLocalTip).IsNull();
        await Assert.That(clearedTag).IsNull();
        await Assert.That(clearedTip).IsNull();
        await Assert.That(clearedLocalTag).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(clearedLocalTip).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Style values resume after local overrides and explicit null are cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleValuesResumeAfterLocalValuesAreCleared()
    {
        var styledTag = new object();
        var styledTip = new object();
        var localTag = new object();
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, styledTag));
        style.Setters.Add(new Setter(FrameworkContentElement.ToolTipProperty, styledTip));
        var run = new Run { Style = style };
        var styled = ReferenceEquals(run.Tag, styledTag) && ReferenceEquals(run.ToolTip, styledTip);
        run.Tag = localTag;
        run.ToolTip = null;
        var overridden = ReferenceEquals(run.Tag, localTag) && run.ToolTip is null;
        run.ClearValue(FrameworkContentElement.TagProperty);
        run.ClearValue(FrameworkContentElement.ToolTipProperty);
        var restored = ReferenceEquals(run.Tag, styledTag) && ReferenceEquals(run.ToolTip, styledTip);
        run.Style = null;
        var defaults = run.Tag is null && run.ToolTip is null;
        await Assert.That(styled).IsTrue();
        await Assert.That(overridden).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(defaults).IsTrue();
    }

    /// <summary>Both properties admit bindings on content elements.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task BindingsTrackSourceUpdates()
    {
        var source = new Run { Text = InitialValue };
        var run = new Run();
        _ = BindingOperations.SetBinding(run, FrameworkContentElement.TagProperty, new Binding(nameof(Run.Text)) { Source = source });
        _ = BindingOperations.SetBinding(run, FrameworkContentElement.ToolTipProperty, new Binding(nameof(Run.Text)) { Source = source });
        var initial = Equals(run.Tag, InitialValue) && Equals(run.ToolTip, InitialValue);
        source.Text = UpdatedValue;
        var updated = Equals(run.Tag, UpdatedValue) && Equals(run.ToolTip, UpdatedValue);
        BindingOperations.ClearBinding(run, FrameworkContentElement.TagProperty);
        BindingOperations.ClearBinding(run, FrameworkContentElement.ToolTipProperty);
        var cleared = run.Tag is null && run.ToolTip is null;
        await Assert.That(initial).IsTrue();
        await Assert.That(updated).IsTrue();
        await Assert.That(cleared).IsTrue();
    }

    /// <summary>Asserts the native metadata defaults and flags.</summary>
    /// <param name="metadata">The metadata for the property on a run.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertMetadata(FrameworkPropertyMetadata metadata)
    {
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender
            || metadata.AffectsParentMeasure || metadata.AffectsParentArrange || metadata.Inherits
            || metadata.BindsTwoWayByDefault || metadata.SubPropertiesDoNotAffectRender || metadata.IsAnimationProhibited).IsFalse();
    }
}

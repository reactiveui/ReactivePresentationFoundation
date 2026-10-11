// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Presentation.Tests;

/// <summary>Checks ownership of application-supplied calendar template parts against WPF.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class CalendarTemplateOwnershipTests
{
    /// <summary>The calendar's named month control.</summary>
    private const string PartName = "PART_CalendarItem";

    /// <summary>A custom template assigns its correctly named item only when applied.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ApplyAttachesNamedItemAndRepeatedApplyRetainsIt()
    {
        var calendar = new Calendar { Template = CreateTemplate(typeof(CalendarItem), PartName) };
        var applied = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        var owner = GetOwner(item);
        var repeated = calendar.ApplyTemplate();
        var repeatedItem = calendar.Template.FindName(PartName, calendar);
        await Assert.That(applied).IsTrue();
        await Assert.That(owner).IsSameReferenceAs(calendar);
        await Assert.That(repeated).IsFalse();
        await Assert.That(repeatedItem).IsSameReferenceAs(item);
        await Assert.That(GetOwner(item)).IsSameReferenceAs(calendar);
    }

    /// <summary>Replacing a template releases the old item during the next application.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementDetachesOldOwnerWhenNewTemplateIsApplied()
    {
        var calendar = new Calendar { Template = CreateTemplate(typeof(CalendarItem), PartName) };
        _ = calendar.ApplyTemplate();
        var oldItem = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        calendar.Template = CreateTemplate(typeof(CalendarItem), PartName);
        var ownerBeforeApply = GetOwner(oldItem);
        var applied = calendar.ApplyTemplate();
        var newItem = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        await Assert.That(ownerBeforeApply).IsSameReferenceAs(calendar);
        await Assert.That(applied).IsTrue();
        await Assert.That(GetOwner(oldItem)).IsNull();
        await Assert.That(GetOwner(newItem)).IsSameReferenceAs(calendar);
        await Assert.That(ReferenceEquals(oldItem, newItem)).IsFalse();
    }

    /// <summary>Wrongly named items and non-item named parts do not become owned.</summary>
    /// <param name="wrongType">Whether to use a Border at the expected name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingOrWrongPartDetachesPreviousOwner(bool wrongType)
    {
        var calendar = new Calendar { Template = CreateTemplate(typeof(CalendarItem), PartName) };
        _ = calendar.ApplyTemplate();
        var oldItem = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        var name = wrongType ? PartName : "OtherItem";
        calendar.Template = CreateTemplate(wrongType ? typeof(Border) : typeof(CalendarItem), name);
        var applied = calendar.ApplyTemplate();
        var replacement = calendar.Template.FindName(name, calendar);
        await Assert.That(applied).IsTrue();
        await Assert.That(GetOwner(oldItem)).IsNull();
        await Assert.That(replacement).IsNotNull();
        if (replacement is not CalendarItem item)
        {
            return;
        }

        await Assert.That(GetOwner(item)).IsNull();
    }

    /// <summary>Clearing the template retains ownership until the template callback runs.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingTemplateReleasesOwnerOnExplicitTemplateCallback()
    {
        var calendar = new Calendar { Template = CreateTemplate(typeof(CalendarItem), PartName) };
        _ = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        calendar.Template = null;
        var applied = calendar.ApplyTemplate();
        var retainedOwner = GetOwner(item);
        calendar.OnApplyTemplate();
        await Assert.That(applied).IsFalse();
        await Assert.That(retainedOwner).IsSameReferenceAs(calendar);
        await Assert.That(GetOwner(item)).IsNull();
    }

    /// <summary>Custom templates control style bindings themselves.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomPartDoesNotImplicitlyReceiveCalendarItemStyle()
    {
        var style = new Style(typeof(CalendarItem));
        var calendar = new Calendar
        {
            CalendarItemStyle = style,
            Template = CreateTemplate(typeof(CalendarItem), PartName)
        };
        _ = calendar.ApplyTemplate();
        var item = (CalendarItem)calendar.Template.FindName(PartName, calendar)!;
        var partStyle = item.Style;
        var localStyle = item.ReadLocalValue(FrameworkElement.StyleProperty);
        await Assert.That(partStyle).IsNull();
        await Assert.That(localStyle).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(GetOwner(item)).IsSameReferenceAs(calendar);
    }

    /// <summary>Creates an application-controlled visual tree without a default theme.</summary>
    /// <param name="partType">The root type.</param>
    /// <param name="name">The root name.</param>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate(Type partType, string name) => new(typeof(Calendar))
    {
        VisualTree = new(partType, name)
    };

    /// <summary>Observes the same internal owner used by genuine WPF's template lifecycle.</summary>
    /// <param name="item">The item to inspect.</param>
    /// <returns>The owning calendar.</returns>
    private static object? GetOwner(CalendarItem item) => typeof(CalendarItem).GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(item);
}

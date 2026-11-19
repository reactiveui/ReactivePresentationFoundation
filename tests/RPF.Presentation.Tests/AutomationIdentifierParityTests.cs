// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Presentation.Tests;

/// <summary>Tests for the UI Automation identifiers, event data and provider entry points.</summary>
public class AutomationIdentifierParityTests
{
    /// <summary>The UI Automation identifier of the Invoke control pattern.</summary>
    private const int InvokePatternId = 10_000;

    /// <summary>The UI Automation identifier of the asynchronous content loaded event.</summary>
    private const int AsyncContentLoadedEventId = 20_006;

    /// <summary>The UI Automation identifier of the range value minimum property.</summary>
    private const int RangeValueMinimumPropertyId = 30_049;

    /// <summary>The UI Automation identifier of the range value maximum property.</summary>
    private const int RangeValueMaximumPropertyId = 30_050;

    /// <summary>The UI Automation identifier of the font name text attribute.</summary>
    private const int FontNameAttributeId = 40_005;

    /// <summary>The UI Automation identifier of the button control type.</summary>
    private const int ButtonControlTypeId = 50_000;

    /// <summary>The number of alternative pattern sets a menu item may support.</summary>
    private const int MenuItemPatternSetCount = 3;

    /// <summary>A runtime identifier component used by event data.</summary>
    private const int RuntimeIdComponent = 7;

    /// <summary>Verifies identifiers carry the UI Automation numeric identifiers and WPF programmatic names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentifiersUseUiAutomationIdsAndProgrammaticNames()
    {
        await Assert.That(InvokePatternIdentifiers.Pattern.Id).IsEqualTo(InvokePatternId);
        await Assert.That(InvokePatternIdentifiers.Pattern.ProgrammaticName).IsEqualTo("InvokePatternIdentifiers.Pattern");
        await Assert.That(AutomationElementIdentifiers.AsyncContentLoadedEvent.Id).IsEqualTo(AsyncContentLoadedEventId);
        await Assert.That(AutomationElementIdentifiers.NameProperty.ProgrammaticName).IsEqualTo("AutomationElementIdentifiers.NameProperty");
        await Assert.That(RangeValuePatternIdentifiers.MinimumProperty.Id).IsEqualTo(RangeValueMinimumPropertyId);
        await Assert.That(RangeValuePatternIdentifiers.MaximumProperty.Id).IsEqualTo(RangeValueMaximumPropertyId);
        await Assert.That(TextPatternIdentifiers.FontNameAttribute.Id).IsEqualTo(FontNameAttributeId);
        await Assert.That(AutomationElementIdentifiers.NotSupported).IsNotSameReferenceAs(TextPatternIdentifiers.MixedAttributeValue);
    }

    /// <summary>Verifies each identifier kind is found by its numeric identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentifiersAreFoundById()
    {
        await Assert.That(AutomationPattern.LookupById(InvokePatternId)).IsSameReferenceAs(InvokePatternIdentifiers.Pattern);
        await Assert.That(AutomationTextAttribute.LookupById(FontNameAttributeId)).IsSameReferenceAs(TextPatternIdentifiers.FontNameAttribute);
        await Assert.That(AutomationEvent.LookupById(AsyncContentLoadedEventId)).IsSameReferenceAs(AutomationElementIdentifiers.AsyncContentLoadedEvent);
        await Assert.That(ControlType.LookupById(ButtonControlTypeId)).IsSameReferenceAs(ControlType.Button);
        await Assert.That(ControlType.LookupById(0)).IsNull();
        await Assert.That(AutomationElementIdentifiers.InputDiscardedEvent).IsSameReferenceAs(SynchronizedInputPatternIdentifiers.InputDiscardedEvent);
    }

    /// <summary>Verifies control types describe themselves and return copies of their pattern metadata.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlTypesDescribeTheirPatterns()
    {
        var sets = ControlType.MenuItem.GetRequiredPatternSets();
        sets[0][0] = TextPatternIdentifiers.Pattern;

        await Assert.That(ControlType.CheckBox.LocalizedControlType).IsEqualTo("check box");
        await Assert.That(ControlType.CheckBox.ProgrammaticName).IsEqualTo("ControlType.CheckBox");
        await Assert.That(sets.Length).IsEqualTo(MenuItemPatternSetCount);
        await Assert.That(ControlType.MenuItem.GetRequiredPatternSets()[0][0]).IsSameReferenceAs(InvokePatternIdentifiers.Pattern);
        await Assert.That(ControlType.Document.GetNeverSupportedPatterns()[0]).IsSameReferenceAs(ValuePatternIdentifiers.Pattern);
        await Assert.That(ControlType.Button.GetRequiredProperties().Length).IsEqualTo(0);
        await Assert.That(typeof(IComparable).IsAssignableFrom(typeof(ControlType))).IsTrue();
        await Assert.That(ControlType.Button.CompareTo(ControlType.Calendar)).IsLessThan(0);
    }

    /// <summary>WPF exposes no required scroll-bar patterns and returns independent property arrays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollBarPatternSetsAndRequiredPropertyCopiesMatchWpf()
    {
        await Assert.That(ControlType.ScrollBar.GetRequiredPatternSets().Length).IsEqualTo(0);
        var first = ControlType.ScrollBar.GetRequiredProperties();
        var second = ControlType.ScrollBar.GetRequiredProperties();
        await Assert.That(first.Length).IsEqualTo(0);
        await Assert.That(second.Length).IsEqualTo(0);
        await Assert.That(first).IsNotSameReferenceAs(second);
    }

    /// <summary>Verifies event data carries its values and the event it reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventDataCarriesValues()
    {
        int[] runtimeId = [RuntimeIdComponent];
        var structure = new StructureChangedEventArgs(StructureChangeType.ChildAdded, runtimeId);
        var closed = new WindowClosedEventArgs(runtimeId);
        runtimeId[0] = 0;
        var property = new AutomationPropertyChangedEventArgs(AutomationElementIdentifiers.NameProperty, "old", "new");
        var notification = new NotificationEventArgs(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.All, "done", "activity");
        var position = new ActiveTextPositionChangedEventArgs(null!);

        await Assert.That(structure.GetRuntimeId()[0]).IsEqualTo(RuntimeIdComponent);
        await Assert.That(structure.StructureChangeType).IsEqualTo(StructureChangeType.ChildAdded);
        await Assert.That(structure.EventId).IsSameReferenceAs(AutomationElementIdentifiers.StructureChangedEvent);
        await Assert.That(closed.GetRuntimeId()[0]).IsEqualTo(RuntimeIdComponent);
        await Assert.That(closed.EventId).IsSameReferenceAs(WindowPatternIdentifiers.WindowClosedEvent);
        await Assert.That(property.Property).IsSameReferenceAs(AutomationElementIdentifiers.NameProperty);
        await Assert.That(property.OldValue).IsEqualTo("old");
        await Assert.That(property.NewValue).IsEqualTo("new");
        await Assert.That(notification.DisplayString).IsEqualTo("done");
        await Assert.That(notification.ActivityId).IsEqualTo("activity");
        await Assert.That(notification.EventId).IsSameReferenceAs(AutomationElementIdentifiers.NotificationEvent);
        await Assert.That(position.TextRange).IsNull();
    }

    /// <summary>Verifies the automation exceptions keep the WPF base types and constructors.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExceptionsKeepWpfShapes()
    {
        var inner = new InvalidOperationException("inner");
        var unavailable = new ElementNotAvailableException(inner);

        await Assert.That(typeof(ElementNotAvailableException).BaseType).IsEqualTo(typeof(SystemException));
        await Assert.That(unavailable.InnerException).IsSameReferenceAs(inner);
        await Assert.That(new NoClickablePointException("point").Message).IsEqualTo("point");
        await Assert.That(new ProxyAssemblyNotLoadedException("proxy", inner).InnerException).IsSameReferenceAs(inner);
        await Assert.That(new ElementNotEnabledException().Message).IsNotEmpty();
    }

    /// <summary>Verifies the provider entry points validate arguments and report no clients without a bridge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InteropProviderValidatesArguments()
    {
        var structure = new StructureChangedEventArgs(StructureChangeType.ChildAdded, [RuntimeIdComponent]);

        await Assert.That(AutomationInteropProvider.ClientsAreListening).IsFalse();
        await Assert.That(static () => AutomationInteropProvider.HostProviderFromHandle(IntPtr.Zero)).Throws<ArgumentNullException>();
        await Assert.That(() => AutomationInteropProvider.RaiseStructureChangedEvent(null!, structure)).Throws<ArgumentNullException>();
        await Assert.That(() => AutomationInteropProvider.RaiseAutomationEvent(null!, null!, structure)).Throws<ArgumentNullException>();
    }
}

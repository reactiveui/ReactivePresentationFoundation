// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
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
        await Assert.That(ControlType.Button.CompareTo(ControlType.Calendar)).IsEqualTo(unchecked(ControlType.Button.GetHashCode() - ControlType.Calendar.GetHashCode()));
    }

    /// <summary>WPF identifiers compare by identity hashes and reject a null comparison target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentifiersUseIdentityAndWpfComparison()
    {
        var identifier = ControlType.Button;
        object other = new();
        await Assert.That(identifier.Equals(identifier)).IsTrue();
        await Assert.That(identifier.Equals(other)).IsFalse();
        await Assert.That(identifier.GetHashCode()).IsEqualTo(RuntimeHelpers.GetHashCode(identifier));
        await Assert.That(identifier.CompareTo(identifier)).IsEqualTo(0);
        await Assert.That(identifier.CompareTo(other)).IsEqualTo(unchecked(identifier.GetHashCode() - other.GetHashCode()));
        var exception = await Assert.That(() => identifier.CompareTo(null)).Throws<ArgumentNullException>();
        await Assert.That(exception!.ParamName).IsEqualTo("obj");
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

    /// <summary>Checks every built-in control against the WPF 11 pattern alternatives in declaration order.</summary>
    /// <param name="id">The UI Automation control identifier.</param>
    /// <param name="name">The programmatic name.</param>
    /// <param name="required">Comma-separated patterns grouped by semicolon-separated alternatives.</param>
    /// <param name="never">The patterns excluded by this control.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(50_000, "ControlType.Button", "10000", "")]
    [Arguments(50_001, "ControlType.Calendar", "10006,10002,10001", "")]
    [Arguments(50_002, "ControlType.CheckBox", "10015", "")]
    [Arguments(50_003, "ControlType.ComboBox", "10001,10005", "")]
    [Arguments(50_004, "ControlType.Edit", "10002", "")]
    [Arguments(50_005, "ControlType.Hyperlink", "10000", "")]
    [Arguments(50_006, "ControlType.Image", "", "")]
    [Arguments(50_007, "ControlType.ListItem", "10010", "")]
    [Arguments(50_008, "ControlType.List", "10001,10012,10006,10008", "")]
    [Arguments(50_009, "ControlType.Menu", "", "")]
    [Arguments(50_010, "ControlType.MenuBar", "", "")]
    [Arguments(50_011, "ControlType.MenuItem", "10000;10005;10015", "")]
    [Arguments(50_012, "ControlType.ProgressBar", "10002", "")]
    [Arguments(50_013, "ControlType.RadioButton", "", "")]
    [Arguments(50_014, "ControlType.ScrollBar", "", "")]
    [Arguments(50_015, "ControlType.Slider", "10003;10001", "")]
    [Arguments(50_016, "ControlType.Spinner", "10003;10001", "")]
    [Arguments(50_017, "ControlType.StatusBar", "", "")]
    [Arguments(50_018, "ControlType.Tab", "", "")]
    [Arguments(50_019, "ControlType.TabItem", "", "")]
    [Arguments(50_020, "ControlType.Text", "", "")]
    [Arguments(50_021, "ControlType.ToolBar", "", "")]
    [Arguments(50_022, "ControlType.ToolTip", "", "")]
    [Arguments(50_023, "ControlType.Tree", "", "")]
    [Arguments(50_024, "ControlType.TreeItem", "", "")]
    [Arguments(50_025, "ControlType.Custom", "", "")]
    [Arguments(50_026, "ControlType.Group", "", "")]
    [Arguments(50_027, "ControlType.Thumb", "", "")]
    [Arguments(50_028, "ControlType.DataGrid", "10006;10001;10012", "")]
    [Arguments(50_029, "ControlType.DataItem", "10010", "")]
    [Arguments(50_030, "ControlType.Document", "10004;10014", "10002")]
    [Arguments(50_031, "ControlType.SplitButton", "10000;10005", "")]
    [Arguments(50_032, "ControlType.Window", "10016;10009", "")]
    [Arguments(50_033, "ControlType.Pane", "10016", "")]
    [Arguments(50_034, "ControlType.Header", "", "")]
    [Arguments(50_035, "ControlType.HeaderItem", "", "")]
    [Arguments(50_036, "ControlType.Table", "10006;10001;10012", "")]
    [Arguments(50_037, "ControlType.TitleBar", "", "")]
    [Arguments(50_038, "ControlType.Separator", "", "")]
    public async Task BuiltInControlPatternSetsMatchWpf(int id, string name, string required, string never)
    {
        var control = ControlType.LookupById(id);
        await Assert.That(control.ProgrammaticName).IsEqualTo(name);
        var sets = control.GetRequiredPatternSets();
        var alternatives = new string[sets.Length];
        for (var index = 0; index < sets.Length; index++)
        {
            alternatives[index] = FormatPatterns(sets[index]);
        }

        await Assert.That(string.Join(";", alternatives)).IsEqualTo(required);
        await Assert.That(FormatPatterns(control.GetNeverSupportedPatterns())).IsEqualTo(never);
        await Assert.That(control.GetRequiredProperties()).IsEmpty();
    }

    /// <summary>WPF control-type resource descriptions follow the current UI culture.</summary>
    /// <param name="cultureName">The WPF resource culture.</param>
    /// <param name="expected">The localized button description.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("cs", "tlačítko")]
    [Arguments("de", "Schaltfläche")]
    [Arguments("es", "botón")]
    [Arguments("fr", "bouton")]
    [Arguments("fr-CA", "bouton")]
    [Arguments("fi-FI", "button")]
    [Arguments("it", "pulsante")]
    [Arguments("ja", "ボタン")]
    [Arguments("ko", "단추를 선택합니다")]
    [Arguments("pl", "przycisk")]
    [Arguments("pt-BR", "botão")]
    [Arguments("ru", "кнопка")]
    [Arguments("tr", "düğme")]
    [Arguments("zh-Hans", "按钮")]
    [Arguments("zh-Hant", "按鈕")]
    public async Task ControlTypeDescriptionsFollowUiCulture(string cultureName, string expected)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            await Assert.That(ControlType.Button.LocalizedControlType).IsEqualTo(expected);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            await Assert.That(ControlType.Button.LocalizedControlType).IsEqualTo("button");
            await Assert.That(ControlType.List.LocalizedControlType).IsEqualTo("list view");
            await Assert.That(ControlType.Tree.LocalizedControlType).IsEqualTo("tree view");
            await Assert.That(ControlType.TreeItem.LocalizedControlType).IsEqualTo("tree view item");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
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
        await Assert.That(static () => AutomationInteropProvider.HostProviderFromHandle(IntPtr.Zero)).Throws<ArgumentException>();
        await Assert.That(() => AutomationInteropProvider.RaiseStructureChangedEvent(null!, structure)).Throws<ArgumentNullException>();
        await Assert.That(() => AutomationInteropProvider.RaiseAutomationEvent(null!, null!, structure)).Throws<ArgumentNullException>();
    }

    /// <summary>WPF checks the event data's identifier and rejects mismatched specialized payloads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InteropProviderRejectsMismatchedSpecializedEventData()
    {
        var provider = new DiagnosticProvider();
        AutomationEvent[] specialized =
        [
            AutomationElementIdentifiers.AsyncContentLoadedEvent,
            AutomationElementIdentifiers.NotificationEvent,
            AutomationElementIdentifiers.ActiveTextPositionChangedEvent,
            WindowPatternIdentifiers.WindowClosedEvent,
        ];
        foreach (var eventId in specialized)
        {
            var args = new AutomationEventArgs(eventId);
            var error = await Assert.That(() => AutomationInteropProvider.RaiseAutomationEvent(AutomationElementIdentifiers.AutomationFocusChangedEvent, provider, args))
                .Throws<ArgumentException>();
            await Assert.That(error!.ParamName).IsNull();
            await Assert.That(error.Message).IsEqualTo("The argument 'e' was of an invalid type or had an invalid value.");
        }

        var handleError = await Assert.That(static () => AutomationInteropProvider.ReturnRawElementProvider(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, null!)).Throws<ArgumentException>();
        await Assert.That(handleError!.ParamName).IsNull();
        await Assert.That(handleError.Message).IsEqualTo("hwnd must not be IntPtr.Zero (0) or null.");
    }

    /// <summary>Formats the ordered UI Automation identifiers in a single pattern set.</summary>
    /// <param name="patterns">The identifiers exposed by the control type.</param>
    /// <returns>The comma-separated invariant identifiers.</returns>
    private static string FormatPatterns(AutomationPattern[] patterns)
    {
        var identifiers = new string[patterns.Length];
        for (var index = 0; index < patterns.Length; index++)
        {
            identifiers[index] = patterns[index].Id.ToString(CultureInfo.InvariantCulture);
        }

        return string.Join(",", identifiers);
    }

    /// <summary>A provider used for argument validation before any platform call.</summary>
    private sealed class DiagnosticProvider : IRawElementProviderSimple
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => GetPatternProvider(propertyId);
    }
}

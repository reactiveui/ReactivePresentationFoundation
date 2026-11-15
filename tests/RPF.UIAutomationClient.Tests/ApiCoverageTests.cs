// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using Condition = System.Windows.Automation.Condition;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the members of the client that the other tests reach only indirectly.</summary>
[NotInParallel]
public sealed class ApiCoverageTests
{
    /// <summary>The number of conditions the combining conditions of the test hold.</summary>
    private const int ConditionCount = 3;

    /// <summary>The object identifier of the test event.</summary>
    private const int ObjectNumber = 1;

    /// <summary>The child identifier of the test event.</summary>
    private const int ChildNumber = 2;

    /// <summary>The properties of the information of an element.</summary>
    private static readonly AutomationProperty[] InformationProperties =
    [
        AutomationElement.AcceleratorKeyProperty,
        AutomationElement.AccessKeyProperty,
        AutomationElement.AutomationIdProperty,
        AutomationElement.BoundingRectangleProperty,
        AutomationElement.ClassNameProperty,
        AutomationElement.ControlTypeProperty,
        AutomationElement.FrameworkIdProperty,
        AutomationElement.HasKeyboardFocusProperty,
        AutomationElement.HelpTextProperty,
        AutomationElement.IsContentElementProperty,
        AutomationElement.IsControlElementProperty,
        AutomationElement.IsEnabledProperty,
        AutomationElement.IsKeyboardFocusableProperty,
        AutomationElement.IsOffscreenProperty,
        AutomationElement.IsPasswordProperty,
        AutomationElement.IsRequiredForFormProperty,
        AutomationElement.ItemStatusProperty,
        AutomationElement.ItemTypeProperty,
        AutomationElement.LabeledByProperty,
        AutomationElement.LocalizedControlTypeProperty,
        AutomationElement.NameProperty,
        AutomationElement.NativeWindowHandleProperty,
        AutomationElement.OrientationProperty,
        AutomationElement.ProcessIdProperty,
    ];

    /// <summary>Verifies the combining conditions hand out copies of what they were given, and the constants answer as named.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DescribesTheConditions()
    {
        var name = new PropertyCondition(AutomationElement.NameProperty, "x", PropertyConditionFlags.IgnoreCase);
        var many = new Condition[] { Condition.TrueCondition, Condition.FalseCondition, name };
        var and = new AndCondition(many);
        var or = new OrCondition(many);
        var copy = and.GetConditions();
        copy[0] = null!;
        var not = new NotCondition(name);
        var result = UiaFind.Join(
            and.GetConditions().Length == ConditionCount,
            and.GetConditions()[0] == Condition.TrueCondition,
            or.GetConditions().Length == ConditionCount,
            ReferenceEquals(not.Condition, name),
            name.Flags,
            name.Property.Id == AutomationElement.NameProperty.Id,
            name.Value);

        await Assert.That(result).IsEqualTo("True|True|True|True|IgnoreCase|True|x");
    }

    /// <summary>Verifies the collection of found elements counts, indexes, enumerates and copies.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EnumeratesAndCopiesFoundElements()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var items = UiaFind.WindowOf(scene).FindAll(TreeScope.Descendants, UiaFind.OfType(ControlType.ListItem));
            var typed = new AutomationElement[items.Count];
            items.CopyTo(typed, 0);
            var untyped = new object[items.Count];
            items.CopyTo(untyped, 0);
            var enumerated = 0;
            foreach (AutomationElement item in (IEnumerable)items)
            {
                enumerated += item == typed[enumerated] ? 1 : 0;
            }

            var sameElements = typed[1] == items[1] && (AutomationElement)untyped[ChildNumber] == items[ChildNumber];
            return UiaFind.Join(items.Count, enumerated, sameElements, items.IsSynchronized, items.SyncRoot is not null);
        });

        await Assert.That(result).IsEqualTo("3|3|True|False|True");
    }

    /// <summary>Verifies every property of the current and the cached information of an element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsAllInformationProperties()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var request = new CacheRequest();
            foreach (var property in InformationProperties)
            {
                request.Add(property);
            }

            var button = UiaFind.ById(scene, UiaFind.ButtonId).GetUpdatedCache(request);
            return UiaFind.Join(Describe(button.Current), Describe(button.Cached));
        });

        var parts = result.Split('|');
        await Assert.That(parts[0]).IsEqualTo(parts[1]);
        await Assert.That(parts[0]).Contains("okButton");
    }

    /// <summary>Verifies setting the focus, and that an element that cannot have it refuses.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SetsTheFocus()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            UiaFind.ById(scene, UiaFind.EditId).SetFocus();
            UiaScene.Pump();
            scene.Button.Focusable = false;
            var refused = UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => e.SetFocus(), UiaFind.ById(scene, UiaFind.ButtonId));
            return UiaFind.Join(scene.TextBox.IsKeyboardFocused, AutomationElement.FocusedElement.Current.AutomationId, refused);
        });

        await Assert.That(result).IsEqualTo("True|edit|True");
    }

    /// <summary>Verifies the cached information of the toggle and range value patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CachesTheInformationOfPatterns()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var request = new CacheRequest();
            request.Add(TogglePattern.Pattern);
            request.Add(RangeValuePattern.Pattern);
            var toggle = (TogglePattern)UiaFind.ById(scene, UiaFind.CheckBoxId).GetUpdatedCache(request).GetCachedPattern(TogglePattern.Pattern);
            var range = (RangeValuePattern)UiaFind.ById(scene, UiaFind.SliderId).GetUpdatedCache(request).GetCachedPattern(RangeValuePattern.Pattern);
            var live = (RangeValuePattern)UiaFind.ById(scene, UiaFind.SliderId).GetCurrentPattern(RangeValuePattern.Pattern);
            var cachedRefused = UiaFind.Throws<InvalidOperationException, RangeValuePattern>(static p => _ = p.Cached, live);
            var currentRefused = UiaFind.Throws<InvalidOperationException, TogglePattern>(static p => _ = p.Current, toggle);
            return UiaFind.Join(
                toggle.Cached.ToggleState,
                range.Cached.Value,
                range.Cached.Minimum,
                range.Cached.Maximum,
                range.Cached.IsReadOnly,
                range.Cached.LargeChange > 0,
                range.Cached.SmallChange > 0,
                live.Current.LargeChange > 0,
                currentRefused,
                cachedRefused);
        });

        await Assert.That(result).IsEqualTo("Off|3|0|10|False|True|True|True|True|True");
    }

    /// <summary>Verifies the handlers that are removed individually, and the focus event arguments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RemovesHandlersOneByOne()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            StructureChangedEventHandler structure = static (_, _) => { };
            AutomationPropertyChangedEventHandler property = static (_, _) => { };
            Automation.AddStructureChangedEventHandler(window, TreeScope.Element, structure);
            Automation.AddAutomationPropertyChangedEventHandler(window, TreeScope.Element, property, AutomationElement.NameProperty);
            var first = AutomationInteropProvider.ClientsAreListening;
            Automation.RemoveStructureChangedEventHandler(window, structure);
            var second = AutomationInteropProvider.ClientsAreListening;
            Automation.RemoveAutomationPropertyChangedEventHandler(window, property);
            AutomationFocusChangedEventArgs args = new(ObjectNumber, ChildNumber);
            return UiaFind.Join(first, second, AutomationInteropProvider.ClientsAreListening, args.ObjectId, args.ChildId, args.EventId.Id == AutomationElement.AutomationFocusChangedEvent.Id);
        });

        await Assert.That(result).IsEqualTo("True|True|False|1|2|True");
    }

    /// <summary>Verifies the members of text ranges the text tests do not reach.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExercisesTheRemainingRangeMembers()
    {
        var element = AutomationElement.FromLocalProvider(new FakeTextProvider());
        var pattern = (TextPattern)element.GetCurrentPattern(TextPattern.Pattern);
        var first = pattern.DocumentRange;
        var second = pattern.DocumentRange.Clone();
        _ = second.Move(TextUnit.Character, 0);
        second.MoveEndpointByRange(TextPatternRangeEndpoint.Start, first, TextPatternRangeEndpoint.End);
        first.AddToSelection();
        first.RemoveFromSelection();
        first.ScrollIntoView(true);
        var result = UiaFind.Join(
            second.GetText(-1).Length,
            first.FindAttribute(TextPattern.FontNameAttribute, "Arial", false) is null,
            pattern.RangeFromChild(element).GetText(-1).Length,
            first.CompareEndpoints(TextPatternRangeEndpoint.End, second, TextPatternRangeEndpoint.Start),
            TextPattern.MixedAttributeValue is not null,
            TextPattern.TextChangedEvent.Id == TextPatternIdentifiers.TextChangedEvent.Id);

        await Assert.That(result).IsEqualTo("0|True|0|0|True|True");
    }

    /// <summary>Formats the properties of the information of an element.</summary>
    /// <param name="info">The information.</param>
    /// <returns>The properties separated by commas.</returns>
    private static string Describe(AutomationElement.AutomationElementInformation info) => string.Join(
        ',',
        info.AcceleratorKey,
        info.AccessKey,
        info.AutomationId,
        info.BoundingRectangle.Width > 0,
        info.ClassName,
        info.ControlType.Id,
        info.FrameworkId,
        info.HasKeyboardFocus,
        info.HelpText,
        info.IsContentElement,
        info.IsControlElement,
        info.IsEnabled,
        info.IsKeyboardFocusable,
        info.IsOffscreen,
        info.IsPassword,
        info.IsRequiredForForm,
        info.ItemStatus,
        info.ItemType,
        info.LabeledBy is null,
        info.LocalizedControlType,
        info.Name,
        info.NativeWindowHandle,
        info.Orientation,
        info.ProcessId == Environment.ProcessId);
}

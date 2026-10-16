// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Checks complete enum contracts against data frozen from the public reference assemblies.</summary>
public class AutomationEnumContractTests
{
    /// <summary>Contains the public reference names and literal values for AutomationHeadingLevel.</summary>
    private const string AutomationHeadingLevelValues =
        "Level1=1," +
        "Level2=2," +
        "Level3=3," +
        "Level4=4," +
        "Level5=5," +
        "Level6=6," +
        "Level7=7," +
        "Level8=8," +
        "Level9=9," +
        "None=0";

    /// <summary>Contains the public reference names and literal values for AutomationLiveSetting.</summary>
    private const string AutomationLiveSettingValues =
        "Assertive=2," +
        "Off=0," +
        "Polite=1";

    /// <summary>Contains the public reference names and literal values for AutomationControlType.</summary>
    private const string AutomationControlTypeValues =
        "Button=0," +
        "Calendar=1," +
        "CheckBox=2," +
        "ComboBox=3," +
        "Custom=25," +
        "DataGrid=28," +
        "DataItem=29," +
        "Document=30," +
        "Edit=4," +
        "Group=26," +
        "Header=34," +
        "HeaderItem=35," +
        "Hyperlink=5," +
        "Image=6," +
        "List=8," +
        "ListItem=7," +
        "Menu=9," +
        "MenuBar=10," +
        "MenuItem=11," +
        "Pane=33," +
        "ProgressBar=12," +
        "RadioButton=13," +
        "ScrollBar=14," +
        "Separator=38," +
        "Slider=15," +
        "Spinner=16," +
        "SplitButton=31," +
        "StatusBar=17," +
        "Tab=18," +
        "TabItem=19," +
        "Table=36," +
        "Text=20," +
        "Thumb=27," +
        "TitleBar=37," +
        "ToolBar=21," +
        "ToolTip=22," +
        "Tree=23," +
        "TreeItem=24," +
        "Window=32";

    /// <summary>Contains the public reference names and literal values for AutomationEvents.</summary>
    private const string AutomationEventsValues =
        "ActiveTextPositionChanged=20," +
        "AsyncContentLoaded=12," +
        "AutomationFocusChanged=4," +
        "InputDiscarded=17," +
        "InputReachedOtherElement=16," +
        "InputReachedTarget=15," +
        "InvokePatternOnInvoked=5," +
        "LiveRegionChanged=18," +
        "MenuClosed=3," +
        "MenuOpened=2," +
        "Notification=19," +
        "PropertyChanged=13," +
        "SelectionItemPatternOnElementAddedToSelection=6," +
        "SelectionItemPatternOnElementRemovedFromSelection=7," +
        "SelectionItemPatternOnElementSelected=8," +
        "SelectionPatternOnInvalidated=9," +
        "StructureChanged=14," +
        "TextPatternOnTextChanged=11," +
        "TextPatternOnTextSelectionChanged=10," +
        "ToolTipClosed=1," +
        "ToolTipOpened=0";

    /// <summary>Contains the public reference names and literal values for AutomationOrientation.</summary>
    private const string AutomationOrientationValues =
        "Horizontal=1," +
        "None=0," +
        "Vertical=2";

    /// <summary>Contains the public reference names and literal values for PatternInterface.</summary>
    private const string PatternInterfaceValues =
        "Dock=12," +
        "ExpandCollapse=6," +
        "Grid=7," +
        "GridItem=8," +
        "Invoke=0," +
        "ItemContainer=18," +
        "MultipleView=9," +
        "RangeValue=3," +
        "Scroll=4," +
        "ScrollItem=5," +
        "Selection=1," +
        "SelectionItem=11," +
        "SynchronizedInput=20," +
        "Table=13," +
        "TableItem=14," +
        "Text=17," +
        "Toggle=15," +
        "Transform=16," +
        "Value=2," +
        "VirtualizedItem=19," +
        "Window=10";

    /// <summary>Checks every literal and the complete public shape without inferring accessibility behavior.</summary>
    /// <param name="enumType">The actual runtime enum type.</param>
    /// <param name="expected">All names and integer values from the pinned public reference.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(typeof(AutomationHeadingLevel), AutomationHeadingLevelValues)]
    [Arguments(typeof(AutomationLiveSetting), AutomationLiveSettingValues)]
    [Arguments(typeof(AutomationControlType), AutomationControlTypeValues)]
    [Arguments(typeof(AutomationEvents), AutomationEventsValues)]
    [Arguments(typeof(AutomationOrientation), AutomationOrientationValues)]
    [Arguments(typeof(PatternInterface), PatternInterfaceValues)]
    public async Task CompleteNamesValuesAndFlagsMatchPublicReferences(Type enumType, string expected)
    {
        await Assert.That(enumType.Assembly.GetName().Name).IsEqualTo("PresentationCore");
        await Assert.That(enumType.IsEnum && enumType.IsPublic && enumType.IsSealed).IsTrue();
        await Assert.That(Enum.GetUnderlyingType(enumType)).IsEqualTo(typeof(int));
        await Assert.That(enumType.GetCustomAttributesData()).IsEmpty();
        var fields = enumType.GetFields(BindingFlags.Public | BindingFlags.Static);
        Array.Sort(fields, static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        var entries = new string[fields.Length];
        var allFieldsValid = true;
        for (var index = 0; index < fields.Length; index++)
        {
            var field = fields[index];
            entries[index] = $"{field.Name}={((int)field.GetRawConstantValue()!).ToString(CultureInfo.InvariantCulture)}";
            allFieldsValid &= field.IsLiteral && field.IsStatic && field.GetCustomAttributesData().Count == 0;
        }

        var actual = string.Join(',', entries);
        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(allFieldsValid).IsTrue();
        await Assert.That(Enum.GetValues(enumType).Length).IsEqualTo(fields.Length);
    }
}

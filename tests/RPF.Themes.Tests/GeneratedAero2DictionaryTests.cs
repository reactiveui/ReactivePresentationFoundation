// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using RPF.Themes.Tests.GeneratedAero2;

namespace RPF.Themes.Tests;

/// <summary>
/// Compares the Aero2 theme dictionary that tools/ThemeDictionaryGenerator generates from Aero2.NormalColor.xaml with the hand-written
/// one of PresentationFramework.Aero2, to show that the generator reads the theme XAML the way the hand-written code does.
/// </summary>
public sealed class GeneratedAero2DictionaryTests
{
    /// <summary>The name of the assembly of the hand-written dictionary.</summary>
    private const string ThemeAssembly = "PresentationFramework.Aero2";

    /// <summary>The type of the hand-written dictionary.</summary>
    private const string DictionaryType = "Microsoft.Windows.Themes.Aero2NormalColorDictionary";

    /// <summary>The name of the method that builds the hand-written dictionary.</summary>
    private const string FactoryName = "Create";

    /// <summary>The environment variable that names a directory to write the descriptions to, for finding the difference of two styles.</summary>
    private const string DumpVariable = "THEME_DESCRIBE_DIR";

    /// <summary>The number of entries the generated dictionary has at least.</summary>
    private const int MinimumEntries = 300;

    /// <summary>The keys of the entries that the hand-written dictionary writes differently from the XAML.</summary>
    private static readonly string[] KnownDeviations =
    [
        "GridViewResourceKey:GridViewItemContainerStyleKey",
        "GridViewResourceKey:GridViewScrollViewerStyleKey",
        "component:MenuItem.SubmenuHeaderTemplateKey",
        "component:MenuItem.TopLevelHeaderTemplateKey",
        "type:DataGrid",
        "type:DataGridCell",
        "type:DatePicker",
        "type:DatePickerTextBox",
        "type:Frame",
        "type:NavigationWindow",
        "type:Slider",
        "\u0138",
        "\u013B",
        "\u0176",
        "\u01A9",
        "\u01AD",
    ];

    /// <summary>The lines of the description of the data grid style that only the generated dictionary has: the grid with two columns.</summary>
    private static readonly string[] GeneratedOnly =
    [
        "ColumnDefinition.Width = *",
        "ColumnDefinition.Width = binding path=NonFrozenColumnsViewportHorizontalOffset element= relative=FindAncestor ancestor=DataGrid source=",
        "Grid.Column = 1",
        "element ColumnDefinition name=",
        "element ColumnDefinition name=",
        "element Grid name=",
    ];

    /// <summary>The lines of the description of the data grid style that only the hand-written dictionary has: the dock panel with the spacer.</summary>
    private static readonly string[] HandWrittenOnly =
    [
        "DockPanel.Dock = Left",
        "FrameworkElement.Width = binding path=NonFrozenColumnsViewportHorizontalOffset element= relative=FindAncestor ancestor=DataGrid source=",
        "element Border name=",
        "element DockPanel name=",
    ];

    /// <summary>The generated dictionary has entries, and its styles are the ones the XAML names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeneratedDictionaryHoldsTheStylesOfTheXaml()
    {
        await Assert.That(Aero2NormalColorDictionary.Create().Count).IsGreaterThan(MinimumEntries);
        await Assert.That(Aero2NormalColorDictionary.Create()[typeof(Button)] is Style).IsTrue();
    }

    /// <summary>Every key of the hand-written dictionary is a key of the generated one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeneratedDictionaryHasEveryKeyOfTheHandWrittenDictionary()
    {
        var generated = Keys(Aero2NormalColorDictionary.Create());
        List<string> missing = [];
        foreach (var key in Keys(CreateHandWritten()))
        {
            if (!generated.Contains(key))
            {
                missing.Add(key);
            }
        }

        await Assert.That(string.Join(", ", missing)).IsEmpty();
    }

    /// <summary>The style of a control has the same setters, template parts and triggers in both dictionaries.</summary>
    /// <param name="controlType">The control type, which is the key of its style.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(typeof(Button))]
    [Arguments(typeof(CheckBox))]
    [Arguments(typeof(ComboBox))]
    [Arguments(typeof(ListBox))]
    [Arguments(typeof(System.Windows.Controls.Primitives.ScrollBar))]
    [Arguments(typeof(TabControl))]
    [Arguments(typeof(TextBox))]
    [Arguments(typeof(Menu))]
    public async Task StyleMatchesTheHandWrittenStyle(Type controlType)
    {
        var generated = ThemeDictionaryDescriber.Describe(Aero2NormalColorDictionary.Create()[controlType]);
        var handWritten = ThemeDictionaryDescriber.Describe(CreateHandWritten()[controlType]);
        Dump(controlType.Name, generated, handWritten);
        await Assert.That(generated).IsEqualTo(handWritten);
    }

    /// <summary>
    /// The data grid differs from the XAML in one place of the hand-written dictionary: the grid that holds the horizontal scroll bar has a first
    /// column as wide as the frozen columns, which the hand-written code writes as a dock panel with a spacer, because RPF does not evaluate bindings
    /// of an ancestor for a column definition. The generator keeps the XAML.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DataGridDiffersOnlyInTheContainerOfTheHorizontalScrollBar()
    {
        var generated = ThemeDictionaryDescriber.Describe(Aero2NormalColorDictionary.Create()[typeof(DataGrid)]);
        var handWritten = ThemeDictionaryDescriber.Describe(CreateHandWritten()[typeof(DataGrid)]);
        await Assert.That(string.Join("|", OnlyIn(generated, handWritten))).IsEqualTo(string.Join("|", GeneratedOnly));
        await Assert.That(string.Join("|", OnlyIn(handWritten, generated))).IsEqualTo(string.Join("|", HandWrittenOnly));
    }

    /// <summary>Every entry that both dictionaries have is the same, except for the entries where the hand-written code differs from the XAML on purpose.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedEntriesMatchExceptTheKnownDeviations()
    {
        var generated = Aero2NormalColorDictionary.Create();
        var handWritten = CreateHandWritten();
        List<string> different = [];
        foreach (var key in handWritten.Keys)
        {
            if (!generated.Contains(key))
            {
                continue;
            }

            if (!string.Equals(ThemeDictionaryDescriber.Describe(generated[key]), ThemeDictionaryDescriber.Describe(handWritten[key]), StringComparison.Ordinal))
            {
                different.Add(ThemeDictionaryDescriber.DescribeKey(key));
            }
        }

        different.Sort(StringComparer.Ordinal);
        await Assert.That(string.Join(", ", different)).IsEqualTo(string.Join(", ", KnownDeviations));
    }

    /// <summary>Gets the lines of one description that the other one does not have, as a multiset, in sorted order and without indentation.</summary>
    /// <param name="description">The description to take the lines from.</param>
    /// <param name="other">The description whose lines are taken away.</param>
    /// <returns>The lines.</returns>
    private static List<string> OnlyIn(string description, string other)
    {
        Dictionary<string, int> counts = [];
        foreach (var line in other.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            counts[line] = counts.GetValueOrDefault(line) + 1;
        }

        List<string> only = [];
        foreach (var line in description.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (counts.GetValueOrDefault(line) > 0)
            {
                counts[line]--;
            }
            else
            {
                only.Add(line);
            }
        }

        only.Sort(StringComparer.Ordinal);
        return only;
    }

    /// <summary>Builds the hand-written dictionary through its internal factory.</summary>
    /// <returns>The dictionary.</returns>
    private static ResourceDictionary CreateHandWritten() => (ResourceDictionary)System.Reflection.Assembly.Load(ThemeAssembly).GetType(DictionaryType, throwOnError: true)!
        .GetMethod(FactoryName, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!;

    /// <summary>Gets the keys of a dictionary as text.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <returns>The keys.</returns>
    private static HashSet<string> Keys(ResourceDictionary dictionary)
    {
        HashSet<string> keys = [];
        foreach (var key in dictionary.Keys)
        {
            _ = keys.Add(ThemeDictionaryDescriber.DescribeKey(key));
        }

        return keys;
    }

    /// <summary>Writes the two descriptions to files when the environment names a directory, to find where they differ.</summary>
    /// <param name="name">The name of the style.</param>
    /// <param name="generated">The description of the generated style.</param>
    /// <param name="handWritten">The description of the hand-written style.</param>
    private static void Dump(string name, string generated, string handWritten)
    {
        var directory = Environment.GetEnvironmentVariable(DumpVariable);
        if (string.IsNullOrEmpty(directory))
        {
            return;
        }

        File.WriteAllText(Path.Combine(directory, $"{name}.generated.txt"), generated);
        File.WriteAllText(Path.Combine(directory, $"{name}.handwritten.txt"), handWritten);
    }
}

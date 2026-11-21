// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;

namespace RPF.Themes.Tests;

/// <summary>Verifies that the combo box templates of Classic, Luna and Royale trigger on the highlight of the selection box, as the XAML of WPF does.</summary>
[NotInParallel]
public sealed class ComboBoxHighlightTriggerTests
{
    /// <summary>The source of the Classic dictionary.</summary>
    private const string ClassicSource = "/PresentationFramework.Classic;component/themes/Classic.xaml";

    /// <summary>The source of the Luna dictionary of the normal color.</summary>
    private const string LunaNormalSource = "/PresentationFramework.Luna;component/themes/Luna.NormalColor.xaml";

    /// <summary>The source of the Luna dictionary of the home stead color.</summary>
    private const string LunaHomesteadSource = "/PresentationFramework.Luna;component/themes/Luna.HomeStead.xaml";

    /// <summary>The source of the Luna dictionary of the metallic color.</summary>
    private const string LunaMetallicSource = "/PresentationFramework.Luna;component/themes/Luna.Metallic.xaml";

    /// <summary>The source of the Royale dictionary.</summary>
    private const string RoyaleSource = "/PresentationFramework.Royale;component/themes/Royale.NormalColor.xaml";

    /// <summary>The combo box template of every dictionary has a trigger on the highlight of the selection box, alone and together with a closed drop-down.</summary>
    /// <param name="source">The relative source of the dictionary.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ClassicSource)]
    [Arguments(LunaNormalSource)]
    [Arguments(LunaHomesteadSource)]
    [Arguments(LunaMetallicSource)]
    [Arguments(RoyaleSource)]
    public async Task TheTemplateTriggersOnTheHighlight(string source)
    {
        var highlight = (DependencyProperty)typeof(ComboBox).GetField("IsSelectionBoxHighlightedProperty", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var combo = new ComboBox();
        combo.Resources.MergedDictionaries.Add(new() { Source = new(source, UriKind.Relative) });
        var host = new StackPanel();
        _ = host.Children.Add(combo);
        _ = combo.ApplyTemplate();
        var alone = 0;
        var together = 0;
        var triggers = combo.Template?.Triggers;
        await Assert.That(triggers).IsNotNull();
        foreach (var trigger in triggers!)
        {
            if (trigger is Trigger single && ReferenceEquals(single.Property, highlight))
            {
                alone++;
            }
            else if (trigger is MultiTrigger multi && multi.Conditions.Count > 0 && ReferenceEquals(multi.Conditions[0].Property, highlight))
            {
                together++;
            }
        }

        await Assert.That(alone).IsGreaterThan(0);
        await Assert.That(together).IsGreaterThan(0);
    }
}

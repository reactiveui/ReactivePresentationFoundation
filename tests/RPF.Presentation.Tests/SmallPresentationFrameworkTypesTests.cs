// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the window system commands, the localization and design-mode attached values, the compatibility switches, and the hierarchical data template.</summary>
[NotInParallel]
public sealed class SmallPresentationFrameworkTypesTests
{
    /// <summary>The localization attributes used by the attached-value checks.</summary>
    private const string Attributes = "Readable";

    /// <summary>The localization comments used by the attached-value checks.</summary>
    private const string Comments = "Shown in the title bar";

    /// <summary>The alternation group size used by the template checks.</summary>
    private const int AlternationGroupSize = 2;

    /// <summary>The item format used by the template checks.</summary>
    private const string ItemFormat = "{0:N}";

    /// <summary>Maximizing, minimizing and restoring a window changes its window state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCommandsChangeTheWindowState()
    {
        var window = new Window();
        SystemCommands.MaximizeWindow(window);
        await Assert.That(window.WindowState).IsEqualTo(WindowState.Maximized);

        SystemCommands.MinimizeWindow(window);
        await Assert.That(window.WindowState).IsEqualTo(WindowState.Minimized);

        SystemCommands.RestoreWindow(window);
        await Assert.That(window.WindowState).IsEqualTo(WindowState.Normal);
    }

    /// <summary>A window that is not shown has no system menu, so asking for it does nothing, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowingTheSystemMenuOfAWindowThatIsNotShownDoesNothing()
    {
        var window = new Window();
        SystemCommands.ShowSystemMenu(window, default);

        await Assert.That(window.OwnedWindows.Count).IsEqualTo(0);
        await Assert.That(static () => SystemCommands.ShowSystemMenu(null!, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Each window command is named after its property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowCommandsAreNamedAfterTheirProperties()
    {
        await Assert.That(SystemCommands.CloseWindowCommand.Name).IsEqualTo(nameof(SystemCommands.CloseWindowCommand));
        await Assert.That(SystemCommands.ShowSystemMenuCommand.Name).IsEqualTo(nameof(SystemCommands.ShowSystemMenuCommand));
    }

    /// <summary>The localization attributes and comments round trip on a dependency object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalizationValuesRoundTrip()
    {
        var border = new Border();
        Localization.SetAttributes(border, Attributes);
        Localization.SetComments(border, Comments);
        await Assert.That(Localization.GetAttributes(border)).IsEqualTo(Attributes);
        await Assert.That(Localization.GetComments(border)).IsEqualTo(Comments);
    }

    /// <summary>An element is not in design mode until it is set to be.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesignModeIsOffUntilSet()
    {
        var border = new Border();
        await Assert.That(DesignerProperties.GetIsInDesignMode(border)).IsFalse();
        DesignerProperties.SetIsInDesignMode(border, true);
        await Assert.That(DesignerProperties.GetIsInDesignMode(border)).IsTrue();
    }

    /// <summary>The compatibility switches have their defaults and accept new values until the framework has read one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task CompatibilitySwitchesHaveDefaultsAndAcceptValues()
    {
        // Reading a switch seals them all, so clear the seal that earlier tests may have caused.
        var seal = typeof(FrameworkCompatibilityPreferences).GetField("_isSealed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        seal.SetValue(null, false);
        var keys = FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported;
        var keepSynchronized = FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty;
        var throwOnFailure = FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure;
        try
        {
            await Assert.That(keys).IsTrue();
            await Assert.That(keepSynchronized).IsFalse();
            await Assert.That(throwOnFailure).IsFalse();

            FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = true;
            await Assert.That(FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure).IsTrue();
        }
        finally
        {
            seal.SetValue(null, false);
            FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported = keys;
            FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty = keepSynchronized;
            FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure = throwOnFailure;
        }
    }

    /// <summary>A hierarchical data template keeps the data type it was created for and the item settings set on it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HierarchicalTemplateKeepsItsSettings()
    {
        var template = new HierarchicalDataTemplate(typeof(string));
        await Assert.That(template.DataType).IsEqualTo(typeof(string));
        await Assert.That(template.AlternationCount).IsEqualTo(0);
        await Assert.That(template.ItemsSource).IsNull();

        template.ItemStringFormat = ItemFormat;
        template.AlternationCount = AlternationGroupSize;
        await Assert.That(template.ItemStringFormat).IsEqualTo(ItemFormat);
        await Assert.That(template.AlternationCount).IsEqualTo(AlternationGroupSize);
    }
}

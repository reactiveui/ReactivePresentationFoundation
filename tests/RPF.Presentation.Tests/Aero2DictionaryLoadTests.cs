// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks how the Aero2 theme dictionary is built when the theme is first used or selected again.</summary>
public sealed class Aero2DictionaryLoadTests
{
    /// <summary>The name of the assembly that holds the Aero2 theme.</summary>
    private const string ThemeAssembly = "PresentationFramework.Aero2";

    /// <summary>The type that builds the Aero2 theme dictionary.</summary>
    private const string DictionaryType = "Microsoft.Windows.Themes.Aero2NormalColorDictionary";

    /// <summary>The name of the factory method.</summary>
    private const string FactoryName = "Create";

    /// <summary>The name of the internal static event that tells resource consumers about dictionary changes.</summary>
    private const string ChangedEventName = "Changed";

    /// <summary>
    /// As when BAML loads a theme dictionary, the entries are added in one initialization phase: resource consumers hear about the new
    /// dictionary once, not once per entry, which made every element refresh its resources for each entry whenever the theme changed.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildingTheDictionaryNotifiesResourceConsumersOnce()
    {
        var factory = System.Reflection.Assembly.Load(ThemeAssembly).GetType(DictionaryType, throwOnError: true)!
            .GetMethod(FactoryName, BindingFlags.Static | BindingFlags.NonPublic)!
            .CreateDelegate<Func<ResourceDictionary>>();
        var changed = typeof(ResourceDictionary).GetEvent(ChangedEventName, BindingFlags.Static | BindingFlags.NonPublic)!;
        var thread = Environment.CurrentManagedThreadId;
        List<object?> senders = [];
        EventHandler record = (sender, _) =>
        {
            if (Environment.CurrentManagedThreadId != thread)
            {
                return;
            }

            senders.Add(sender);
        };

        ResourceDictionary dictionary;
        _ = changed.GetAddMethod(nonPublic: true)!.Invoke(null, [record]);
        try
        {
            dictionary = factory();
        }
        finally
        {
            _ = changed.GetRemoveMethod(nonPublic: true)!.Invoke(null, [record]);
        }

        var notifications = 0;
        foreach (var sender in senders)
        {
            if (ReferenceEquals(sender, dictionary))
            {
                notifications++;
            }
        }

        await Assert.That(dictionary.Count).IsGreaterThan(1);
        await Assert.That(notifications).IsEqualTo(1);
    }
}
#endif

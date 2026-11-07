// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF;

namespace RPF.FrameworkElementFactoryLateSwitch.Tests;

/// <summary>Checks generated registrations when reflection is disabled after startup.</summary>
public sealed class LateSwitchTests
{
    /// <summary>A directly named factory type remains available after changing the switch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedTypeSurvivesLateSwitch()
    {
        const string name = "RPF.ReflectionFallbackEnabled";
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsTrue();
        var template = new DataTemplate { VisualTree = new(typeof(Element)) };
        template.Seal();
        AppContext.SetSwitch(name, false);
        try
        {
            await Assert.That(template.LoadContent()).IsTypeOf<Element>();
        }
        finally
        {
            AppContext.SetSwitch(name, true);
        }
    }

    /// <summary>The factory element discovered at compile time.</summary>
    public sealed class Element : FrameworkElement;
}

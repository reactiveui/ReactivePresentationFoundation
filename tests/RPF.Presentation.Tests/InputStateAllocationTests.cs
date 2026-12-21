// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the pointer state flags change without allocating.</summary>
[NotInParallel]
public sealed class InputStateAllocationTests
{
    /// <summary>The toggles made before measuring.</summary>
    private const int WarmUp = 64;

    /// <summary>The toggles measured in each round.</summary>
    private const int Toggles = 256;

    /// <summary>The measured rounds; the smallest is kept so that a one-off cache fill does not count.</summary>
    private const int Rounds = 5;

    /// <summary>Sets the IsMouseOver flag of an element.</summary>
    private static readonly Action<UIElement, bool> MouseOver = Setter<UIElement>("SetMouseOver");

    /// <summary>Sets the IsMouseDirectlyOver flag of an element.</summary>
    private static readonly Action<UIElement, bool> MouseDirectlyOver = Setter<UIElement>("SetMouseDirectlyOver");

    /// <summary>Sets the IsMouseOver flag of a content element.</summary>
    private static readonly Action<ContentElement, bool> ContentMouseOver = Setter<ContentElement>("SetMouseOver");

    /// <summary>Moving the pointer onto and off an element sets its pointer flags without allocating.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TogglingThePointerFlagsOfAnElementAllocatesNothing()
    {
        var element = new Border();
        for (var i = 0; i < WarmUp; i++)
        {
            Toggle(element);
        }

        var smallest = long.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < Toggles; i++)
            {
                Toggle(element);
            }

            smallest = Math.Min(smallest, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        await TestContext.Current!.OutputWriter.WriteLineAsync($"Pointer flags: {smallest} bytes in {Toggles} toggles");
        await Assert.That(element.IsMouseOver).IsFalse();
        await Assert.That(smallest).IsEqualTo(0L);
    }

    /// <summary>The pointer flags keep their values after the change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePointerFlagsReadBackTheValueThatWasSet()
    {
        var element = new Border();
        var content = new Run();
        MouseOver(element, true);
        MouseDirectlyOver(element, true);
        ContentMouseOver(content, true);
        var over = element.IsMouseOver;
        var directly = element.IsMouseDirectlyOver;
        var contentOver = content.IsMouseOver;
        MouseOver(element, false);
        MouseDirectlyOver(element, false);
        ContentMouseOver(content, false);

        await Assert.That(over).IsTrue();
        await Assert.That(directly).IsTrue();
        await Assert.That(contentOver).IsTrue();
        await Assert.That(element.IsMouseOver).IsFalse();
        await Assert.That(element.IsMouseDirectlyOver).IsFalse();
        await Assert.That(content.IsMouseOver).IsFalse();
    }

    /// <summary>Binds an internal flag setter of the framework once, so that a call allocates nothing.</summary>
    /// <typeparam name="T">The type that declares the setter.</typeparam>
    /// <param name="name">The name of the setter.</param>
    /// <returns>The setter.</returns>
    private static Action<T, bool> Setter<T>(string name) =>
        typeof(T).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance, [typeof(bool)])!.CreateDelegate<Action<T, bool>>();

    /// <summary>Moves the pointer onto the element and off it again.</summary>
    /// <param name="element">The element.</param>
    private static void Toggle(UIElement element)
    {
        MouseOver(element, true);
        MouseDirectlyOver(element, true);
        MouseDirectlyOver(element, false);
        MouseOver(element, false);
    }
}

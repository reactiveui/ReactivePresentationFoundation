// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the enabled state reaches the bottom of a deep visual tree in a time that grows with its size, not with two to the power of its depth.</summary>
[NotInParallel]
public sealed class EnabledDeepTreeTests
{
    /// <summary>The depth of the tree. Before the fix each further level doubled the time, and this depth took several seconds.</summary>
    private const int Depth = 22;

    /// <summary>The number of children at the widest level of the wide tree.</summary>
    private const int Width = 40;

    /// <summary>The time the change may take, far above what a linear walk needs and far below what the doubling took.</summary>
    private const double LimitMilliseconds = 1500;

    /// <summary>The number of changes of the enabled state: disabled, then enabled.</summary>
    private const int Transitions = 2;

    /// <summary>Verifies disabling and enabling the root of a deep chain reaches the innermost element quickly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepChainFollowsItsRootQuickly()
    {
        var root = new Border();
        var innermost = root;
        for (var level = 0; level < Depth; level++)
        {
            var child = new Border();
            innermost.Child = child;
            innermost = child;
        }

        var changes = 0;
        innermost.IsEnabledChanged += (_, _) => changes++;
        var started = Stopwatch.GetTimestamp();
        root.IsEnabled = false;
        var disabled = innermost.IsEnabled;
        root.IsEnabled = true;
        var enabled = innermost.IsEnabled;
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        await Assert.That(disabled).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(changes).IsEqualTo(Transitions);
        await Assert.That(elapsed).IsLessThan(LimitMilliseconds);
    }

    /// <summary>Verifies every element of a deep and wide tree follows its root, and an element disabled itself stays disabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepAndWideTreeFollowsItsRoot()
    {
        var root = new Border();
        var holder = root;
        for (var level = 0; level < Depth; level++)
        {
            var child = new Border();
            holder.Child = child;
            holder = child;
        }

        var panel = new StackPanel();
        holder.Child = panel;
        var leaves = new Border[Width];
        for (var index = 0; index < Width; index++)
        {
            leaves[index] = new();
            _ = panel.Children.Add(leaves[index]);
        }

        leaves[0].IsEnabled = false;
        var started = Stopwatch.GetTimestamp();
        root.IsEnabled = false;
        var disabled = CountEnabled(leaves);
        root.IsEnabled = true;
        var enabled = CountEnabled(leaves);
        var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

        await Assert.That(disabled).IsEqualTo(0);
        await Assert.That(enabled).IsEqualTo(Width - 1);
        await Assert.That(leaves[0].IsEnabled).IsFalse();
        await Assert.That(elapsed).IsLessThan(LimitMilliseconds);
    }

    /// <summary>Counts the enabled elements.</summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The number of enabled elements.</returns>
    private static int CountEnabled(Border[] elements)
    {
        var count = 0;
        foreach (var element in elements)
        {
            if (element.IsEnabled)
            {
                count++;
            }
        }

        return count;
    }
}

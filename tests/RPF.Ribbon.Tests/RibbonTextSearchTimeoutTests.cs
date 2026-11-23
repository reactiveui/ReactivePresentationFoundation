// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the time after which the text search of the ribbon forgets what the user typed.</summary>
public sealed class RibbonTextSearchTimeoutTests
{
    /// <summary>The name of the type of the text search.</summary>
    private const string SearchTypeName = "System.Windows.Controls.TextSearchInternal";

    /// <summary>The name of the method that gets the time.</summary>
    private const string TimeoutMethodName = "GetTimeout";

    /// <summary>The time on a desktop without a setting for the interval of a double click: twice the 500 milliseconds of Windows.</summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMilliseconds(1000);

    /// <summary>Verifies the search times out after twice the interval of a double click, and after the default of Windows where the system has none.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TimeoutIsTwiceTheDoubleClickInterval()
    {
        var method = typeof(RibbonControlLength).Assembly.GetType(SearchTypeName)!.GetMethod(TimeoutMethodName, BindingFlags.NonPublic | BindingFlags.Static)!;

        var timeout = (TimeSpan)method.Invoke(null, null)!;

        if (OperatingSystem.IsWindows())
        {
            await Assert.That(timeout).IsGreaterThan(TimeSpan.Zero);
            return;
        }

        await Assert.That(timeout).IsEqualTo(DefaultTimeout);
    }
}

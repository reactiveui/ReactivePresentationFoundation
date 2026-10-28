// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native layout lifecycle of an already disposed browser host.</summary>
[NotInParallel]
public sealed class BrowserLayoutDisposalTests
{
    /// <summary>The accepted initial viewport.</summary>
    private static readonly Size Constraint = new(100, 80);

    /// <summary>The accepted initial layout slot.</summary>
    private static readonly Rect InitialSlot = new(default(Point), Constraint);

    /// <summary>The smaller explicit slot requested after disposal.</summary>
    private static readonly Rect DisposedSlot = new(0, 0, 70, 60);

    /// <summary>Verifies queued and explicit UIElement layout remains valid after the hosted view is disposed.</summary>
    /// <param name="attached">Whether a retained parent still owns the disposed visual.</param>
    /// <returns>The exact native layout trace assertion.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisposedHostStillAcceptsNativeElementLayout(bool attached)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                completion.SetResult(Run(attached));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        await Assert.That(await completion.Task).IsEqualTo("ready:True/False:100,80;disposed;update:ok;arrange:ok;after:True/True:100,80");
    }

    /// <summary>Runs actual public layout operations without suppressing a disposal or callback exception.</summary>
    /// <param name="attached">Whether a parent continues to hold the browser.</param>
    /// <returns>The complete accepted-operation trace.</returns>
    private static string Run(bool attached)
    {
        using var browser = new WebBrowser();
        FrameworkElement root = attached ? new Border { Child = browser } : browser;
        root.Measure(Constraint);
        root.Arrange(InitialSlot);
        browser.InvalidateArrange();
        var ready = $"ready:{browser.IsMeasureValid}/{browser.IsArrangeValid}:{browser.RenderSize}";
        browser.Dispose();
        root.UpdateLayout();
        browser.Arrange(DisposedSlot);
        return $"{ready};disposed;update:ok;arrange:ok;after:{browser.IsMeasureValid}/{browser.IsArrangeValid}:{browser.RenderSize}";
    }
}

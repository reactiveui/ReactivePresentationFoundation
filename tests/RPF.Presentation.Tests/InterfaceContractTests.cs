// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the shape of the scroll, error and progress page contracts: their property and method counts.</summary>
public sealed class InterfaceContractTests
{
    /// <summary>The number of properties declared by the scroll info contract.</summary>
    private const int ScrollInfoProperties = 9;

    /// <summary>The number of methods declared by the scroll info contract.</summary>
    private const int ScrollInfoMethods = 15;

    /// <summary>The number of properties declared by the error page contract.</summary>
    private const int ErrorPageProperties = 8;

    /// <summary>The number of properties declared by the progress page contract.</summary>
    private const int ProgressPageProperties = 5;

    /// <summary>The number of methods declared by the progress page contract.</summary>
    private const int ProgressPageMethods = 1;

    /// <summary>The scroll info contract declares the scrolling properties and commands.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollInfoDeclaresItsPropertiesAndCommands()
    {
        await Assert.That(typeof(IScrollInfo).GetProperties().Length).IsEqualTo(ScrollInfoProperties);
        await Assert.That(CountMethods(typeof(IScrollInfo))).IsEqualTo(ScrollInfoMethods);
    }

    /// <summary>The error page contract declares its message, flags and callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ErrorPageDeclaresItsProperties()
    {
        await Assert.That(typeof(IErrorPage).GetProperties().Length).IsEqualTo(ErrorPageProperties);
        await Assert.That(CountMethods(typeof(IErrorPage))).IsEqualTo(0);
    }

    /// <summary>The progress page contract declares its identity, callbacks and progress report.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProgressPageDeclaresItsPropertiesAndProgressReport()
    {
        await Assert.That(typeof(IProgressPage).GetProperties().Length).IsEqualTo(ProgressPageProperties);
        await Assert.That(CountMethods(typeof(IProgressPage))).IsEqualTo(ProgressPageMethods);
    }

    /// <summary>Counts the methods of an interface, leaving out the property accessors.</summary>
    /// <param name="type">The interface to count.</param>
    /// <returns>The number of methods that are not property accessors.</returns>
    private static int CountMethods(Type type)
    {
        var count = 0;
        foreach (var method in type.GetMethods())
        {
            if (!method.IsSpecialName)
            {
                count++;
            }
        }

        return count;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace DeferredFixture;

/// <summary>Observes a recursive lookup of its own compiled resource entry.</summary>
public sealed class RecursivePayload
{
    /// <summary>The dictionary selected for the recursive callback.</summary>
    private static ResourceDictionary? _dictionary;

    /// <summary>Initializes a new instance of the <see cref="RecursivePayload"/> class.</summary>
    public RecursivePayload()
    {
        Attempts++;
        if (Attempts != 1)
        {
            return;
        }

        NestedContains = _dictionary!.Contains("recursive");
        NestedValue = _dictionary["recursive"];
    }

    /// <summary>Gets or sets the number of construction attempts.</summary>
    public static int Attempts { get; set; }

    /// <summary>Gets or sets whether the active recursive key was visible.</summary>
    public static bool NestedContains { get; set; }

    /// <summary>Gets or sets the result of recursive lookup.</summary>
    public static object? NestedValue { get; set; }

    /// <summary>Selects the resource dictionary used by the callback.</summary>
    /// <param name="dictionary">The dictionary, or null to clear it.</param>
    public static void SetDictionary(ResourceDictionary? dictionary) => _dictionary = dictionary;
}

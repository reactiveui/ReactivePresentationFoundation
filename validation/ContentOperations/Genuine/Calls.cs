// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Validation.ContentOperations.Genuine;

/// <summary>A caller compiled solely against genuine 10.0.13 reference declarations.</summary>
public static class Calls
{
    /// <summary>Exercises parent association through the canonical API.</summary>
    /// <returns>Whether all observed identities match.</returns>
    public static bool Run()
    {
        var child = new ContentElement();
        var parent = new ContentElement();
        if (System.Windows.ContentOperations.GetParent(child) is not null)
        {
            return false;
        }

        System.Windows.ContentOperations.SetParent(child, parent);
        var attached = ReferenceEquals(System.Windows.ContentOperations.GetParent(child), parent);
        System.Windows.ContentOperations.SetParent(child, null);
        return attached && System.Windows.ContentOperations.GetParent(child) is null;
    }
}

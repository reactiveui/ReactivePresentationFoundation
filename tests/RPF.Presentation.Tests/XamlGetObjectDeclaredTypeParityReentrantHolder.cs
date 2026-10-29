// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Allows a retrieval getter to reenter the writer before returning a value.</summary>
public sealed class XamlGetObjectDeclaredTypeParityReentrantHolder
{
    /// <summary>Gets or sets the action invoked by the getter.</summary>
    public Action? OnGet { get; set; }

    /// <summary>Gets or sets the value returned after invoking the action.</summary>
    public object? ReturnedValue { get; set; }

    /// <summary>Gets the value after invoking the action.</summary>
    public object? Value
    {
        get
        {
            OnGet?.Invoke();
            return ReturnedValue;
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Runs a test-owned callback from inside the synchronous XAML constructor.</summary>
public sealed class DictionarySourceConstructorCallback
{
    /// <summary>Initializes a new instance of the <see cref="DictionarySourceConstructorCallback"/> class.</summary>
    public DictionarySourceConstructorCallback() => OnConstructed.Value?.Invoke();

    /// <summary>Gets the callback isolated to this test's captured execution context.</summary>
    public static AsyncLocal<Action?> OnConstructed { get; } = new();
}

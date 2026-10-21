// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Stores a phrase suggested to an input method.</summary>
[ContentProperty(nameof(Name))]
public class InputScopePhrase : IAddChild
{
    /// <summary>Initializes a new instance of the <see cref="InputScopePhrase"/> class.</summary>
    public InputScopePhrase()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InputScopePhrase"/> class.</summary>
    /// <param name="name">The nonnull phrase.</param>
    public InputScopePhrase(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }

    /// <summary>Gets or sets the phrase, including a null value.</summary>
    public string Name { get; set; }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1079", Justification = "WPF requires AddChild to throw NotImplementedException for this text-only carrier.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF requires AddChild to throw NotImplementedException for this text-only carrier.")]
    public void AddChild(object value) => throw new NotImplementedException();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter name.")]
    public void AddText(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }
}

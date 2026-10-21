// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Stores a suggested input category.</summary>
[ContentProperty(nameof(NameValue))]
[TypeConverter("System.Windows.Input.InputScopeNameConverter, PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
public class InputScopeName : IAddChild
{
    /// <summary>Stores the input category.</summary>
    private InputScopeNameValue _nameValue;

    /// <summary>Initializes a new instance of the <see cref="InputScopeName"/> class.</summary>
    public InputScopeName()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InputScopeName"/> class with the supplied value.</summary>
    /// <param name="nameValue">The initial category, stored without validation as in WPF.</param>
    public InputScopeName(InputScopeNameValue nameValue)
    {
        _nameValue = nameValue;
    }

    /// <summary>Gets or sets a defined input category.</summary>
    public InputScopeNameValue NameValue
    {
        get => _nameValue;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentException("'value' is not a valid InputScopeName.");
            }

            _nameValue = value;
        }
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Roslynator", "RCS1079", Justification = "WPF requires AddChild to throw NotImplementedException for this text-only carrier.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF requires AddChild to throw NotImplementedException for this text-only carrier.")]
    public void AddChild(object value) => throw new NotImplementedException();

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter name.")]
    public void AddText(string name)
    {
    }
}

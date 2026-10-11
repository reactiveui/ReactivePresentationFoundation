// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MultiBindingParitySample;

/// <summary>Provides live names for editors and independent item-template instances.</summary>
/// <param name="firstName">The given name.</param>
/// <param name="lastName">The family name.</param>
public sealed class Person(string firstName, string lastName) : INotifyPropertyChanged
{
    /// <summary>The stable sample score.</summary>
    private const decimal DefaultScore = 12.5M;

    /// <summary>Notifies bindings of changed source properties.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets or sets the given name.</summary>
    public string FirstName { get; set => Set(ref field, value); } = firstName;

    /// <summary>Gets or sets the family name.</summary>
    public string LastName { get; set => Set(ref field, value); } = lastName;

    /// <summary>Gets or sets the nullable alias used by the parent null policy.</summary>
    public string? Nickname { get; set => Set(ref field, value); }

    /// <summary>Gets the stable decimal value used to demonstrate converter culture.</summary>
    public decimal Score => DefaultScore;

    /// <summary>Gets or sets the attached-layout offset.</summary>
    public int RowOffset { get; set => Set(ref field, value); }

    /// <summary>Gets the base row used by the attached-property converter.</summary>
    public int RowBase => 0;

    /// <summary>Stores one changed value and publishes its property name.</summary>
    /// <typeparam name="T">The property value type.</typeparam>
    /// <param name="storage">The backing storage.</param>
    /// <param name="value">The new value.</param>
    /// <param name="name">The property name.</param>
    private void Set<T>(ref T storage, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new(name));
    }
}

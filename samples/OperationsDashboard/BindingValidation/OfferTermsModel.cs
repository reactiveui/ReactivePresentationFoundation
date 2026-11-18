// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
namespace BindingValidationParitySample;

/// <summary>Provides an editable two-property model for BindingGroup transaction parity.</summary>
public sealed class OfferTermsModel : IEditableObject, INotifyPropertyChanged
{
    /// <summary>The private starting price storage.</summary>
    private const int InitialPriceValue = 10;

    /// <summary>The private starting availability storage.</summary>
    private const int InitialDaysAvailableValue = 20;

    /// <summary>The price captured when an edit session begins.</summary>
    private int _snapshotPrice;

    /// <summary>The availability captured when an edit session begins.</summary>
    private int _snapshotDaysAvailable;

    /// <summary>Whether an edit session currently owns a snapshot.</summary>
    private bool _editing;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the initial price used by deterministic scenarios.</summary>
    public static int InitialPrice => InitialPriceValue;

    /// <summary>Gets the initial availability period used by deterministic scenarios.</summary>
    public static int InitialDaysAvailable => InitialDaysAvailableValue;

    /// <summary>Gets or sets the proposed price.</summary>
    public int Price
    {
        get => field;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new(nameof(Price)));
        }
    } = InitialPriceValue;

    /// <summary>Gets or sets the number of days for which the offer remains available.</summary>
    public int DaysAvailable
    {
        get => field;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new(nameof(DaysAvailable)));
        }
    } = InitialDaysAvailableValue;

    /// <summary>Gets the number of edit sessions begun by the binding group.</summary>
    public int BeginEditCount { get; private set; }

    /// <summary>Gets the number of edit sessions rolled back by the binding group.</summary>
    public int CancelEditCount { get; private set; }

    /// <summary>Gets the number of edit sessions committed by the binding group.</summary>
    public int EndEditCount { get; private set; }

    /// <inheritdoc/>
    public void BeginEdit()
    {
        if (_editing)
        {
            return;
        }

        _snapshotPrice = Price;
        _snapshotDaysAvailable = DaysAvailable;
        _editing = true;
        BeginEditCount++;
    }

    /// <inheritdoc/>
    public void CancelEdit()
    {
        if (!_editing)
        {
            return;
        }

        _editing = false;
        CancelEditCount++;
        Price = _snapshotPrice;
        DaysAvailable = _snapshotDaysAvailable;
    }

    /// <inheritdoc/>
    public void EndEdit()
    {
        if (!_editing)
        {
            return;
        }

        _editing = false;
        EndEditCount++;
    }

    /// <summary>Restores the deterministic starting values and lifecycle counters.</summary>
    public void Reset()
    {
        _editing = false;
        Price = InitialPrice;
        DaysAvailable = InitialDaysAvailable;
        BeginEditCount = 0;
        CancelEditCount = 0;
        EndEditCount = 0;
    }
}

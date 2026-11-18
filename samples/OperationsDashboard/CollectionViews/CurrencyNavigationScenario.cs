// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;

namespace CollectionViewWorkspaceSample;

/// <summary>Exercises cancelable currency changes independently of selector state.</summary>
public sealed class CurrencyNavigationScenario
{
    /// <summary>The first source title.</summary>
    private const string FirstTitle = "Design";

    /// <summary>Initializes a new instance of the <see cref="CurrencyNavigationScenario"/> class.</summary>
    public CurrencyNavigationScenario() => View = new ListCollectionView(Source);

    /// <summary>Gets the mutable items displayed by the workspace.</summary>
    public ObservableCollection<string> Source { get; } = new() { FirstTitle, "Implement", "Review" };

    /// <summary>Gets the explicit view whose currency the workspace controls.</summary>
    public ICollectionView View { get; }

    /// <summary>Gets the receipt from the latest deterministic scenario.</summary>
    public string LastReceipt { get; private set; } = "currency-not-run";

    /// <summary>Attempts a navigation while a temporary guard rejects the change.</summary>
    /// <returns>Whether the guarded navigation was canceled and currency retained.</returns>
    public bool RejectNext()
    {
        var before = View.CurrentPosition;
        var item = View.CurrentItem;
        var canceled = false;
        void Reject(object? _, CurrentChangingEventArgs args)
        {
            if (!args.IsCancelable)
            {
                return;
            }

            args.Cancel = true;
            canceled = true;
        }

        View.CurrentChanging += Reject;
        try
        {
            _ = View.MoveCurrentToNext();
            return canceled && View.CurrentPosition == before && ReferenceEquals(View.CurrentItem, item);
        }
        finally
        {
            View.CurrentChanging -= Reject;
        }
    }

    /// <summary>Runs cancellation, boundary, empty-view, and recovery checks.</summary>
    /// <returns>Whether every check passed.</returns>
    public bool RunScenario()
    {
        View.Filter = null;
        var first = MoveFirst();
        var canceled = RejectNext();
        var next = View.MoveCurrentToNext() && View.CurrentPosition == 1 && Equals(View.CurrentItem, "Implement");
        var before = CheckBeforeFirst();
        var after = CheckAfterLast();
        View.Filter = static _ => false;
        var empty = HasEmptyCurrency();
        View.Filter = null;
        var restored = MoveFirst();
        var passed = first && canceled && next && before && after && empty && restored;
        LastReceipt = $"currency[{passed}] first={first},cancel={canceled},next={next},before={before},after={after},empty={empty},restore={restored}";
        return passed;
    }

    /// <summary>Checks the expected currency state.</summary>
    /// <returns>Whether currency matches the expected state.</returns>
    private bool MoveFirst() => View.MoveCurrentToFirst() && View.CurrentPosition == 0 && Equals(View.CurrentItem, FirstTitle);

    /// <summary>Checks the expected currency state.</summary>
    /// <returns>Whether currency matches the expected state.</returns>
    private bool CheckBeforeFirst()
    {
        _ = View.MoveCurrentToFirst();
        return !View.MoveCurrentToPrevious() && View.IsCurrentBeforeFirst && View.CurrentPosition == -1 && View.CurrentItem is null;
    }

    /// <summary>Checks the expected currency state.</summary>
    /// <returns>Whether currency matches the expected state.</returns>
    private bool CheckAfterLast()
    {
        _ = View.MoveCurrentToLast();
        return !View.MoveCurrentToNext() && View.IsCurrentAfterLast && View.CurrentPosition == Source.Count && View.CurrentItem is null;
    }

    /// <summary>Checks the expected currency state.</summary>
    /// <returns>Whether currency matches the expected state.</returns>
    private bool HasEmptyCurrency() => View.IsEmpty && View.IsCurrentBeforeFirst && View.IsCurrentAfterLast && View.CurrentItem is null;
}

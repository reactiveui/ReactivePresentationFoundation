// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks native presence-key writes after direct item operations finish their callbacks.</summary>
public sealed class ItemPresenceMutationTests
{
    /// <summary>The initial or inserted model value.</summary>
    private const string Item = "item";

    /// <summary>The remaining item after an ordinary removal.</summary>
    private const string RemainingItem = "remaining";

    /// <summary>Native operation-boundary presence can differ from membership after a nested hook.</summary>
    /// <param name="insert">Whether insertion uses Insert instead of Add.</param>
    /// <param name="clear">Whether Clear triggers a nested insertion instead.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task ReentrantHookPreservesFinalOperationKeyWrite(bool insert, bool clear)
    {
        var owner = new PresenceHook { InsertDuringClear = clear };
        if (clear)
        {
            _ = owner.Items.Add(Item);
        }

        owner.Armed = true;
        if (clear)
        {
            owner.Items.Clear();
        }
        else if (insert)
        {
            owner.Items.Insert(0, Item);
        }
        else
        {
            _ = owner.Items.Add(Item);
        }

        await Assert.That(owner.HasItems).IsEqualTo(!clear);
        await Assert.That(owner.Items.Count).IsEqualTo(clear ? 1 : 0);
        if (clear)
        {
            await Assert.That(owner.ReadLocalValue(ItemsControl.HasItemsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        }
        else
        {
            await Assert.That(owner.ReadLocalValue(ItemsControl.HasItemsProperty) is true).IsTrue();
        }
    }

    /// <summary>Only removing the final projected item clears the local presence key.</summary>
    /// <param name="byIndex">Whether the operation uses RemoveAt.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FinalRemovalClearsTheLocalPresenceValue(bool byIndex)
    {
        var owner = new ItemsControl();
        _ = owner.Items.Add(Item);
        _ = owner.Items.Add(RemainingItem);
        if (byIndex)
        {
            owner.Items.RemoveAt(0);
        }
        else
        {
            owner.Items.Remove(Item);
        }

        await Assert.That(owner.HasItems).IsTrue();
        await Assert.That(owner.ReadLocalValue(ItemsControl.HasItemsProperty) is true).IsTrue();
        if (byIndex)
        {
            owner.Items.RemoveAt(0);
        }
        else
        {
            owner.Items.Remove(RemainingItem);
        }

        await Assert.That(owner.HasItems).IsFalse();
        await Assert.That(owner.ReadLocalValue(ItemsControl.HasItemsProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Mutates exactly once from the native item-change hook without a second public subscriber.</summary>
    private sealed class PresenceHook : ItemsControl
    {
        /// <summary>Gets or sets whether the next hook performs its nested operation.</summary>
        internal bool Armed { get; set; }

        /// <summary>Gets or initializes whether a clear hook inserts an item.</summary>
        internal bool InsertDuringClear { get; init; }

        /// <inheritdoc/>
        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            if (!Armed)
            {
                return;
            }

            Armed = false;
            if (InsertDuringClear)
            {
                _ = Items.Add(Item);
            }
            else
            {
                Items.Clear();
            }
        }
    }
}

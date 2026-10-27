// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;

namespace RPF.Presentation.Tests;

/// <summary>Checks native direct-item mutation from public collection callbacks with multiple subscribers.</summary>
public sealed class ItemCollectionReentrancyTests
{
    /// <summary>The insertion operation.</summary>
    private const string AddOperation = "add";

    /// <summary>The indexed insertion operation.</summary>
    private const string InsertOperation = "insert";

    /// <summary>The clearing operation.</summary>
    private const string ClearOperation = "clear";

    /// <summary>The replacement operation.</summary>
    private const string ReplaceOperation = "replace";

    /// <summary>The indexed removal operation.</summary>
    private const string RemoveOperation = "remove";

    /// <summary>The original item.</summary>
    private const string OriginalItem = "original";

    /// <summary>The nested insertion.</summary>
    private const string NestedItem = "nested";

    /// <summary>Later callbacks observe the nested membership while the operation retains its native final key write.</summary>
    /// <param name="operation">The outer mutation.</param>
    /// <param name="retainView">Whether a local shaping view is already retained.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(AddOperation, false)]
    [Arguments(AddOperation, true)]
    [Arguments(InsertOperation, false)]
    [Arguments(InsertOperation, true)]
    [Arguments(ClearOperation, false)]
    [Arguments(ClearOperation, true)]
    [Arguments(ReplaceOperation, false)]
    [Arguments(ReplaceOperation, true)]
    [Arguments(RemoveOperation, false)]
    [Arguments(RemoveOperation, true)]
    public async Task PublicCallbacksPermitNativeNestedMutations(string operation, bool retainView)
    {
        var owner = CreateOwner(operation, retainView);
        var nested = false;
        var membershipCoherent = true;
        var trace = new List<string>();
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, args) =>
        {
            trace.Add($"first:{args.Action}");
            if (nested)
            {
                return;
            }

            nested = true;
            if (operation is ClearOperation or RemoveOperation)
            {
                _ = owner.Items.Add(NestedItem);
            }
            else
            {
                owner.Items.Clear();
            }
        };
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, args) =>
        {
            trace.Add($"second:{args.Action}");
            var contents = ReadContents(owner.Items);
            membershipCoherent &= contents.Count == owner.Items.Count && owner.Items.IsEmpty == (contents.Count == 0);
            if (contents.Count == 0)
            {
                return;
            }

            membershipCoherent &= Equals(contents[0], owner.Items[0]);
        };

        Mutate(owner.Items, operation);
        var insertion = operation is AddOperation or InsertOperation;
        var repopulated = operation is ClearOperation or RemoveOperation;
        await Assert.That(string.Join('|', trace)).IsEqualTo(ExpectedTrace(operation));
        await Assert.That(membershipCoherent).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(repopulated ? 1 : 0);
        await Assert.That(owner.HasItems).IsEqualTo(insertion || operation == RemoveOperation);
    }

    /// <summary>Prepares initial membership before attaching public observers.</summary>
    /// <param name="operation">The outer mutation.</param>
    /// <param name="retainView">Whether local shaping is already retained.</param>
    /// <returns>The initialized owner.</returns>
    private static ItemsControl CreateOwner(string operation, bool retainView)
    {
        var owner = new ItemsControl();
        if (operation is ClearOperation or ReplaceOperation or RemoveOperation)
        {
            _ = owner.Items.Add(OriginalItem);
        }

        if (retainView)
        {
            owner.Items.Filter = static _ => true;
        }

        return owner;
    }

    /// <summary>Reads membership through the native nongeneric enumeration interface.</summary>
    /// <param name="items">The current collection.</param>
    /// <returns>The callback-visible membership.</returns>
    private static List<object?> ReadContents(ItemCollection items)
    {
        List<object?> contents = [];
        foreach (var item in (IEnumerable)items)
        {
            contents.Add(item);
        }

        return contents;
    }

    /// <summary>Returns the ordered native event sequence.</summary>
    /// <param name="operation">The outer mutation.</param>
    /// <returns>The native callback trace.</returns>
    private static string ExpectedTrace(string operation)
    {
        var outerAction = operation switch
        {
            AddOperation or InsertOperation => NotifyCollectionChangedAction.Add,
            ClearOperation => NotifyCollectionChangedAction.Reset,
            ReplaceOperation => NotifyCollectionChangedAction.Replace,
            _ => NotifyCollectionChangedAction.Remove,
        };
        var innerAction = operation is ClearOperation or RemoveOperation ? NotifyCollectionChangedAction.Add : NotifyCollectionChangedAction.Reset;
        return $"first:{outerAction}|first:{innerAction}|second:{innerAction}|second:{outerAction}";
    }

    /// <summary>Invokes only the native mutation surface.</summary>
    /// <param name="items">The owner's item collection.</param>
    /// <param name="operation">The requested operation.</param>
    private static void Mutate(ItemCollection items, string operation)
    {
        if (operation == AddOperation)
        {
            _ = items.Add(OriginalItem);
            return;
        }

        if (operation == InsertOperation)
        {
            items.Insert(0, OriginalItem);
            return;
        }

        if (operation == ClearOperation)
        {
            items.Clear();
            return;
        }

        if (operation == ReplaceOperation)
        {
            items[0] = NestedItem;
            return;
        }

        if (operation == RemoveOperation)
        {
            items.RemoveAt(0);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(operation));
    }
}

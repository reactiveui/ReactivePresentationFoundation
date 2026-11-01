// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies trigger action collection state, list contracts and type validation.</summary>
public sealed class TriggerActionCollectionTests
{
    /// <summary>The negative capacity that the sized constructor rejects.</summary>
    private const int NegativeCapacity = -1;

    /// <summary>A value that is not a trigger action, used for the non-generic list contract.</summary>
    private const string NotAnAction = "not an action";

    /// <summary>A new collection is empty, writable and not fixed size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewCollectionIsEmptyAndWritable()
    {
        var actions = new TriggerActionCollection();
        await Assert.That(actions.Count).IsEqualTo(0);
        await Assert.That(actions.IsReadOnly).IsFalse();
        await Assert.That(((IList)actions).IsFixedSize).IsFalse();
        await Assert.That(((ICollection)actions).IsSynchronized).IsFalse();
        await Assert.That(((ICollection)actions).SyncRoot).IsSameReferenceAs(((ICollection)actions).SyncRoot);
        await Assert.That(actions.GetEnumerator().MoveNext()).IsFalse();
    }

    /// <summary>The sized constructor rejects a negative capacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizedConstructorRejectsNegativeCapacity()
    {
        await Assert.That(static () => new TriggerActionCollection(NegativeCapacity)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Null values are rejected by every insertion path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullValuesAreRejected()
    {
        var actions = new TriggerActionCollection();
        await Assert.That(() => actions.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => actions.Insert(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ((IList)actions).Add(null)).Throws<ArgumentNullException>();
        await Assert.That(actions.Count).IsEqualTo(0);
    }

    /// <summary>Values that are not trigger actions are rejected by the non-generic list contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonActionValuesAreRejectedByNonGenericContract()
    {
        var actions = new TriggerActionCollection();
        await Assert.That(() => ((IList)actions).Add(NotAnAction)).Throws<ArgumentException>();
        await Assert.That(() => ((IList)actions).Insert(0, NotAnAction)).Throws<ArgumentException>();
        await Assert.That(() => ((IList)actions)[0] = NotAnAction).Throws<ArgumentException>();
        await Assert.That(actions.Count).IsEqualTo(0);
    }

    /// <summary>Lookups and removals with values of the wrong type report absence without changing the collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrongTypeLookupsReportAbsence()
    {
        var actions = new TriggerActionCollection();
        var list = (IList)actions;
        await Assert.That(list.Contains(NotAnAction)).IsFalse();
        await Assert.That(list.IndexOf(NotAnAction)).IsEqualTo(-1);
        list.Remove(NotAnAction);
        await Assert.That(actions.Count).IsEqualTo(0);
    }
}

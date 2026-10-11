// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises the admitted portable sorting-criteria primitives without a view engine.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>The deliberately invalid enum value used by validation cases.</summary>
    private const ListSortDirection InvalidDirection = (ListSortDirection)99;

    /// <summary>The original criteria shared across copy and event checks.</summary>
    private const string CriteriaName = "Name";

    /// <summary>The accepted replacement criteria.</summary>
    private const string ReplacementName = "Other";

    /// <summary>The independent nested insertion criteria.</summary>
    private const string ThirdName = "Third";

    /// <summary>The distinct string object's original length.</summary>
    private const int NameLength = 3;

    /// <summary>The number of deliberately repeated empty clears.</summary>
    private const int RepeatedClears = 2;

    /// <summary>Default values have the documented null property and ascending direction.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DefaultDescriptorRetainsUnsealedNullCriteria()
    {
        var value = default(SortDescription);
        Require(
            value.PropertyName is null && value.Direction == ListSortDirection.Ascending && !value.IsSealed,
            "The default struct has null/ascending/unsealed state.");
        return Task.CompletedTask;
    }

    /// <summary>Names remain verbatim rather than being normalized or rejected.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorAndSetterPreserveNameIdentity()
    {
        var name = new string('x', NameLength);
        var value = new SortDescription(propertyName: name, direction: ListSortDirection.Descending);
        Require(
            ReferenceEquals(name, value.PropertyName) && !value.IsSealed,
            "The named constructor retains the original string object.");
        value.PropertyName = " ";
        Require(
            value.PropertyName == " ",
            "Whitespace remains significant.");
        value.PropertyName = string.Empty;
        Require(
            value.PropertyName.Length == 0,
            "Empty names remain accepted.");
        value.PropertyName = null;
        Require(
            value.PropertyName is null && value.Direction == ListSortDirection.Descending,
            "Null names remain accepted without changing direction.");
        return Task.CompletedTask;
    }

    /// <summary>The documented constructor exception retains its named argument.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ConstructorRejectsUndefinedDirection()
    {
        var error = Expect<InvalidEnumArgumentException>(static () => _ = new SortDescription(CriteriaName, InvalidDirection));
        Require(
            error.ParamName == "direction",
            "The constructor identifies direction as the rejected argument.");
        return Task.CompletedTask;
    }

    /// <summary>A failed mutable setter leaves the prior criteria intact.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DirectionValidationPrecedesMutableAssignment()
    {
        var value = new SortDescription(CriteriaName, ListSortDirection.Descending);
        var error = Expect<InvalidEnumArgumentException>(() => value.Direction = InvalidDirection);
        Require(
            error.ParamName == "value" && value.Direction == ListSortDirection.Descending && value.PropertyName == CriteriaName && !value.IsSealed,
            "Rejected setter state and its public parameter name are retained.");
        value.Direction = ListSortDirection.Ascending;
        Require(
            value.Direction == ListSortDirection.Ascending,
            "Both defined directions remain writable.");
        return Task.CompletedTask;
    }

    /// <summary>Insertion seals only the stored value copy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task StoredCopiesAreSealedWithoutMutatingInput()
    {
        var input = new SortDescription(CriteriaName, ListSortDirection.Ascending);
        var collection = new SortDescriptionCollection { input };
        var stored = collection[0];
        Require(
            stored.IsSealed && !input.IsSealed && stored == input,
            "Only the collection's copy is sealed.");
        input.PropertyName = ReplacementName;
        Require(
            collection[0].PropertyName == CriteriaName,
            "The independently mutated input cannot change accepted storage.");
        _ = Expect<InvalidOperationException>(() => stored.PropertyName = CriteriaName);
        _ = Expect<InvalidOperationException>(() => stored.Direction = InvalidDirection);
        Require(
            stored.PropertyName == CriteriaName && stored.Direction == ListSortDirection.Ascending && stored.IsSealed,
            "Sealed same-value and invalid-enum setters fail before mutation under the admitted policy.");
        return Task.CompletedTask;
    }

    /// <summary>Equality describes the sorting criteria rather than the copy's producer state.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EqualityAndHashIgnoreSealingAndUseOrdinalCriteria()
    {
        var input = new SortDescription(CriteriaName, ListSortDirection.Ascending);
        var collection = new SortDescriptionCollection { input };
        var stored = collection[0];
        var unequal = input != stored;
        Require(
            input == stored && !unequal && input.Equals((object)stored) && input.GetHashCode() == stored.GetHashCode(),
            "Equal criteria have equal hashes despite different sealed bits.");
        Require(
            !input.Equals(null) && !input.Equals(CriteriaName),
            "Null and another runtime type do not compare equal.");
        Require(
            input != new SortDescription("name", ListSortDirection.Ascending),
            "Property name equality is ordinal and case sensitive.");
        Require(
            input != new SortDescription(CriteriaName, ListSortDirection.Descending),
            "Direction contributes to equality.");
        Require(
            default(SortDescription) == new SortDescription(null, ListSortDirection.Ascending),
            "Default and explicit null/ascending criteria are equal.");
        return Task.CompletedTask;
    }

    /// <summary>Replacement preserves the old sealed copy and independently seals the new copy.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ReplacementAndRemovalNeverUnsealEscapedCopies()
    {
        var collection = new SortDescriptionCollection { new(CriteriaName, ListSortDirection.Ascending) };
        var old = collection[0];
        var replacement = new SortDescription(ReplacementName, ListSortDirection.Descending);
        collection[0] = replacement;
        var accepted = collection[0];
        collection.RemoveAt(0);
        Require(
            old.IsSealed && accepted.IsSealed && !replacement.IsSealed && collection.Count == 0,
            "Removing storage does not unseal any escaped copy or seal the caller's input.");
        _ = Expect<InvalidOperationException>(() => old.PropertyName = null);
        _ = Expect<InvalidOperationException>(() => accepted.Direction = ListSortDirection.Descending);
        return Task.CompletedTask;
    }
}

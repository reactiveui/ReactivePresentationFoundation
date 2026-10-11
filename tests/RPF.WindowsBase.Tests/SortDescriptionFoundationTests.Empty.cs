// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks Empty operations whose successful return is distinct from a rejected mutation.</summary>
public sealed partial class SortDescriptionFoundationTests
{
    /// <summary>Absent typed, generic and nongeneric removal preserves Empty and the unsealed caller input.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task EmptyAbsentRemovalSucceedsWithoutSealingCallerInput()
    {
        var empty = SortDescriptionCollection.Empty;
        var input = new SortDescription(CriteriaName, ListSortDirection.Ascending);
        Require(!empty.Remove(input), "Typed absent removal returns false.");
        Require(!((ICollection<SortDescription>)empty).Remove(input), "Generic absent removal returns false.");
        ((IList)empty).Remove(input);
        _ = Expect<NotSupportedException>(() => empty.Add(input));
        _ = Expect<NotSupportedException>(() => empty.Insert(0, input));
        Require(!input.IsSealed && empty.Count == 0, "Neither rejected insertion nor absent removal seals the caller copy or changes Empty.");
        return Task.CompletedTask;
    }
}

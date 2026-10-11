// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Validation.AtSpiTreeProbe;

namespace RPF.Validation.FileDialogs;

/// <summary>Checks that incomplete accessibility searches are never treated as absence.</summary>
public sealed class MissingNameSearchTests
{
    /// <summary>An observed AT-SPI error for a retired object.</summary>
    private const string Retired = "An AT-SPI query failed: Method \"GetChildAtIndex\" with signature \"i\" on interface \"org.a11y.atspi.Accessible\" " +
        "could not be processed as object /org/a11y/atspi/accessible/130 does not exist";

    /// <summary>The maximum number of searches in the test.</summary>
    private const int SearchAttempts = 3;

    /// <summary>The number of searches following one transient error.</summary>
    private const int TwoSearches = 2;

    /// <summary>Restarts the traversal and preserves the completed search result.</summary>
    /// <param name="found">Whether the complete search finds the name.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RetiredObjectRestartsSearch(bool found)
    {
        var calls = 0;
        var waits = 0;
        bool Search()
        {
            calls++;
            return calls == 1 ? throw new InvalidOperationException($"{Retired}\n") : found;
        }

        var actual = MissingNameSearch.Run(Search, () => waits++, SearchAttempts);
        await Assert.That(actual).IsEqualTo(found);
        await Assert.That(calls).IsEqualTo(TwoSearches);
        await Assert.That(waits).IsEqualTo(1);
    }

    /// <summary>Propagates an error when every traversal encounters a retired object.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedRetirementFailsInsteadOfClaimingAbsence()
    {
        var calls = 0;
        var waits = 0;
        bool Search()
        {
            calls++;
            throw new InvalidOperationException(Retired);
        }

        await Assert.That(() => MissingNameSearch.Run(Search, () => waits++, SearchAttempts)).Throws<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(SearchAttempts);
        await Assert.That(waits).IsEqualTo(TwoSearches);
    }

    /// <summary>Does not retry or hide unrelated accessibility failures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherErrorsAreNotRetried()
    {
        var waits = 0;
        static bool Search() => throw new InvalidOperationException("An AT-SPI query failed: access denied");
        await Assert.That(() => MissingNameSearch.Run(Search, () => waits++, SearchAttempts)).Throws<InvalidOperationException>();
        await Assert.That(waits).IsEqualTo(0);
    }

    /// <summary>Retries entry discovery but never repeats an edit or activation after an error.</summary>
    /// <param name="readOnly">Whether the entry request is a read-only lookup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EntryRequestsRetryOnlyWhenReadOnly(bool readOnly)
    {
        var calls = 0;
        var waits = 0;
        bool Search()
        {
            calls++;
            return calls == 1 ? throw new InvalidOperationException(Retired) : true;
        }

        if (readOnly)
        {
            await Assert.That(MissingNameSearch.RunEntry(Search, () => waits++, SearchAttempts, readOnly)).IsTrue();
        }
        else
        {
            await Assert.That(() => MissingNameSearch.RunEntry(Search, () => waits++, SearchAttempts, readOnly)).Throws<InvalidOperationException>();
        }

        await Assert.That(calls).IsEqualTo(readOnly ? TwoSearches : 1);
        await Assert.That(waits).IsEqualTo(readOnly ? 1 : 0);
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Tests the public page range contracts through the shared reference caller.</summary>
[NotInParallel]
public sealed class PageRangeContracts
{
    /// <summary>Checks construction, endpoint mutation, and value copying.</summary>
    [Test]
    public void ConstructionAndMutation() => PageRangeReferenceCaller.VerifyConstructionAndMutation();

    /// <summary>Checks equality, operators, hashing, and nullable boxing.</summary>
    [Test]
    public void EqualityOperatorsHashAndNullableBoxing() => PageRangeReferenceCaller.VerifyEqualityOperatorsAndHash();

    /// <summary>Checks invariant number formatting and localized range templates.</summary>
    [Test]
    public void InvariantNumbersAndAllCanonicalResourceCultures() => PageRangeReferenceCaller.VerifyInvariantNumbersAndLocalizedTemplates();
}

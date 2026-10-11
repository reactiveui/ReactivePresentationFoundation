// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.Tests;

/// <summary>Verifies reactive property tests.</summary>
public sealed class ReactivePropertyTests
{
    /// <summary>Verifies property names must be nonempty diagnostic text.</summary>
    /// <param name = "name">The invalid name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments(" ")]
    public async Task EmptyNamesAreRejected(string name) => await Assert.That(() => new ReactiveProperty<int>(name, 0)).Throws<ArgumentException>();

    /// <summary>Verifies null names are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NullNameIsRejected() => await Assert.That(static () => new ReactiveProperty<int>(null!, 0)).Throws<ArgumentNullException>();

    /// <summary>Verifies the default must satisfy the same validator as assigned values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidDefaultIsRejected() => await Assert.That(static () => new ReactiveProperty<int>("Count", -1, static value => value >= 0)).Throws<ArgumentException>();
}

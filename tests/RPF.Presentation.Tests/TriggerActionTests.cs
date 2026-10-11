// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the trigger action base type shape.</summary>
public sealed class TriggerActionTests
{
    /// <summary>The base type is an abstract dependency object with no public constructor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseTypeIsAbstractDependencyObjectWithoutPublicConstructor()
    {
        var type = typeof(TriggerAction);
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(typeof(DependencyObject).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)).IsEmpty();
    }
}

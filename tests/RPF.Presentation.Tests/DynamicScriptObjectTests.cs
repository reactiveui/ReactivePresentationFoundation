// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Dynamic;
using System.Windows.Interop;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the script object exposes no members without a script host.</summary>
public sealed class DynamicScriptObjectTests
{
    /// <summary>Verifies the type is a sealed dynamic object that resolves no members.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task IsSealedDynamicObject()
    {
        var type = typeof(DynamicScriptObject);
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(typeof(DynamicObject).IsAssignableFrom(type)).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
    }
}

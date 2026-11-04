// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Validation;

/// <summary>Checks the framework-generated registrations used by input serializers.</summary>
public sealed class SerializerRegistrationTests
{
    /// <summary>Framework module initializers register all input types without application registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FrameworkRegistersInputConverterTargets()
    {
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(new KeyValueSerializer().ConvertFromString("Esc", null!)).IsEqualTo(Key.Escape);
        await Assert.That(new KeyValueSerializer().ConvertToString(Key.Escape, null!)).IsEqualTo("Esc");
        await Assert.That(new ModifierKeysValueSerializer().ConvertFromString("Ctrl", null!)).IsEqualTo(ModifierKeys.Control);
        await Assert.That(new ModifierKeysValueSerializer().ConvertToString(ModifierKeys.Control, null!)).IsEqualTo("Ctrl");
        await Assert.That(new MouseActionValueSerializer().ConvertFromString("RightClick", null!)).IsEqualTo(MouseAction.RightClick);
        await Assert.That(new MouseActionValueSerializer().ConvertToString(MouseAction.RightClick, null!)).IsEqualTo("RightClick");
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the browser provider's portable input and safe script rendering.</summary>
public sealed class ServoBrowserBackendTests
{
    /// <summary>The exact numeric argument rendered by the script serializer.</summary>
    private const double NumericArgument = 1.25;

    /// <summary>The DOM right-side modifier key location.</summary>
    private const int RightKeyLocation = 2;

    /// <summary>Verifies text and function names cannot inject executable syntax.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScriptInvocationEscapesEveryStringCodeUnit()
    {
        var invocation = ServoBrowserBackend.CreateInvocation("f", ["\"\n\0😀", true, null!, NumericArgument]);
        await Assert.That(invocation).IsEqualTo("globalThis[\"\\u0066\"](\"\\u0022\\u000a\\u0000\\ud83d\\ude00\",true,null,1.25)");
        await Assert.That(static () => ServoBrowserBackend.CreateInvocation("f", [new object()])).Throws<NotSupportedException>();
    }

    /// <summary>Verifies flags are translated rather than cast between incompatible masks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ModifiersPreserveShiftAndAltIdentities()
    {
        await Assert.That(ServoBrowserBackend.MapModifiers(System.Windows.Input.ModifierKeys.Shift)).IsEqualTo(ServoKeyModifiers.Shift);
        await Assert.That(ServoBrowserBackend.MapModifiers(System.Windows.Input.ModifierKeys.Alt)).IsEqualTo(ServoKeyModifiers.Alt);
        var combined = ServoBrowserBackend.MapModifiers(System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Windows);
        await Assert.That(combined).IsEqualTo(ServoKeyModifiers.Control | ServoKeyModifiers.Meta);
    }

    /// <summary>Verifies physical code, shifted identity, and side-specific location.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeysPreserveDomCodeAndModifierLocation()
    {
        var letter = ServoBrowserBackend.MapKey(System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.Shift);
        var control = ServoBrowserBackend.MapKey(System.Windows.Input.Key.RightCtrl, System.Windows.Input.ModifierKeys.Control);
        await Assert.That(letter.Key).IsEqualTo("A");
        await Assert.That(letter.Code).IsEqualTo("KeyA");
        await Assert.That(control.Key).IsEqualTo("Control");
        await Assert.That(control.Code).IsEqualTo("ControlRight");
        await Assert.That(control.Location).IsEqualTo(RightKeyLocation);
    }
}

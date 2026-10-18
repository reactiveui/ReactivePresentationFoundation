// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using System.Windows.Automation;

namespace ClientSideProviderDescriptionV3357;

/// <summary>Exercises the portable provider description's genuine value semantics.</summary>
[NotInParallel]
public sealed class ClientSideProviderDescriptionTests
{
    /// <summary>Retains the genuine zero-initialized value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultValueHasNullReferencesAndNoFlags()
    {
        ClientSideProviderDescription value = default;
        await Assert.That(value.ClassName).IsNull();
        await Assert.That(value.ImageName).IsNull();
        await Assert.That(value.ClientSideProviderFactoryCallback).IsNull();
        await Assert.That(value.Flags).IsEqualTo(ClientSideProviderMatchIndicator.None);
    }

    /// <summary>Normalizes only non-null class names and accepts a null callback.</summary>
    /// <param name="className">The input class name.</param>
    /// <param name="expected">The invariant class name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, null)]
    [Arguments("", "")]
    [Arguments("EDIT", "edit")]
    [Arguments("  BUTTON  ", "  button  ")]
    public async Task ShortConstructorPreservesNullAndEmpty(string? className, string? expected)
    {
        var value = new ClientSideProviderDescription(null, className);
        await Assert.That(value.ClassName).IsEqualTo(expected);
        await Assert.That(value.ImageName).IsNull();
        await Assert.That(value.Flags).IsEqualTo(ClientSideProviderMatchIndicator.None);
        await Assert.That(value.ClientSideProviderFactoryCallback).IsNull();
    }

    /// <summary>Exercises both outcomes of each full-constructor normalization decision.</summary>
    /// <param name="className">The class name.</param>
    /// <param name="imageName">The image name.</param>
    /// <param name="expectedClass">The invariant class name.</param>
    /// <param name="expectedImage">The invariant image name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null, null, null, null)]
    [Arguments(null, "CALC.EXE", null, "calc.exe")]
    [Arguments("EDIT", null, "edit", null)]
    [Arguments("EDIT", "CALC.EXE", "edit", "calc.exe")]
    [Arguments("", "", "", "")]
    [Arguments("  EDIT  ", " C:\\APP.EXE ", "  edit  ", " c:\\app.exe ")]
    public async Task FullConstructorNormalizesIndependentNames(string? className, string? imageName, string? expectedClass, string? expectedImage)
    {
        const ClientSideProviderMatchIndicator Flags = ClientSideProviderMatchIndicator.AllowSubstringMatch | ClientSideProviderMatchIndicator.DisallowBaseClassNameMatch;
        var value = new ClientSideProviderDescription(null, className, imageName, Flags);
        await Assert.That(value.ClassName).IsEqualTo(expectedClass);
        await Assert.That(value.ImageName).IsEqualTo(expectedImage);
        await Assert.That(value.Flags).IsEqualTo(Flags);
        await Assert.That(value.ClientSideProviderFactoryCallback).IsNull();
    }

    /// <summary>Preserves all flag bits without validation or normalization.</summary>
    /// <param name="bits">The caller-supplied bits.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    [Arguments(int.MaxValue)]
    public async Task FullConstructorPreservesUnrestrictedFlags(int bits)
    {
        var value = new ClientSideProviderDescription(null, null, null, (ClientSideProviderMatchIndicator)bits);
        await Assert.That((int)value.Flags).IsEqualTo(bits);
    }

    /// <summary>Uses invariant casing even when the current culture is Turkish.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CasingIsIndependentOfTurkishCurrentCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var shortValue = new ClientSideProviderDescription(null, "EDIT I");
            var fullValue = new ClientSideProviderDescription(null, "EDIT I", "IMAGE.EXE", ClientSideProviderMatchIndicator.None);
            await Assert.That(shortValue.ClassName).IsEqualTo("edit i");
            await Assert.That(fullValue.ClassName).IsEqualTo("edit i");
            await Assert.That(fullValue.ImageName).IsEqualTo("image.exe");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    /// <summary>Stores the original callback in both constructors without invoking it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsPreserveCallbackIdentityAndArguments()
    {
        const int WindowHandle = 123;
        const int ChildIdentifier = -7;
        IntPtr window = new(WindowHandle);
        var calls = 0;
        var observedWindow = IntPtr.Zero;
        var observedChild = 0;
        var observedObject = 0;
        ClientSideProviderFactoryCallback callback = (hwnd, idChild, idObject) =>
        {
            calls++;
            observedWindow = hwnd;
            observedChild = idChild;
            observedObject = idObject;
            return null!;
        };
        var shortValue = new ClientSideProviderDescription(callback, "EDIT");
        var fullValue = new ClientSideProviderDescription(callback, "EDIT", "APP.EXE", ClientSideProviderMatchIndicator.AllowSubstringMatch);
        await Assert.That(ReferenceEquals(shortValue.ClientSideProviderFactoryCallback, callback)).IsTrue();
        await Assert.That(ReferenceEquals(fullValue.ClientSideProviderFactoryCallback, callback)).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
        var result = fullValue.ClientSideProviderFactoryCallback(window, ChildIdentifier, int.MinValue);
        await Assert.That(result).IsNull();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(observedWindow).IsEqualTo(window);
        await Assert.That(observedChild).IsEqualTo(ChildIdentifier);
        await Assert.That(observedObject).IsEqualTo(int.MinValue);
    }

    /// <summary>Copies all values and callback identity independently of reassignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StructCopyRetainsAllFourValues()
    {
        ClientSideProviderFactoryCallback callback = static (_, _, _) => null!;
        var original = new ClientSideProviderDescription(callback, "EDIT", "APP.EXE", (ClientSideProviderMatchIndicator)(-1));
        var copy = original;
        original = default;
        await Assert.That(copy.ClassName).IsEqualTo("edit");
        await Assert.That(copy.ImageName).IsEqualTo("app.exe");
        await Assert.That((int)copy.Flags).IsEqualTo(-1);
        await Assert.That(ReferenceEquals(copy.ClientSideProviderFactoryCallback, callback)).IsTrue();
        await Assert.That(original.ClientSideProviderFactoryCallback).IsNull();
        await Assert.That(original.ClassName).IsNull();
    }
}

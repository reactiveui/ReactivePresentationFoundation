// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the complete canonical catalog without a stylus device or native input stack.</summary>
public sealed class StylusPointPropertiesTests
{
    /// <summary>Independent pinned GUID values paired with direct reads of every public catalog field.</summary>
    private static readonly (Func<StylusPointProperty> Read, string Id, bool Button)[] Catalog =
    [
        (static () => StylusPointProperties.X, "598a6a8f-52c0-4ba0-93af-af357411a561", false),
        (static () => StylusPointProperties.Y, "b53f9f75-04e0-4498-a7ee-c30dbb5a9011", false),
        (static () => StylusPointProperties.Z, "735adb30-0ebb-4788-a0e4-0f316490055d", false),
        (static () => StylusPointProperties.Width, "baabe94d-2712-48f5-be9d-8f8b5ea0711a", false),
        (static () => StylusPointProperties.Height, "e61858d2-e447-4218-9d3f-18865c203df4", false),
        (static () => StylusPointProperties.SystemTouch, "e706c804-57f0-4f00-8a0c-853d57789be9", false),
        (static () => StylusPointProperties.PacketStatus, "6e0e07bf-afe7-4cf7-87d1-af6446208418", false),
        (static () => StylusPointProperties.SerialNumber, "78a81b56-0935-4493-baae-00541a8a16c4", false),
        (static () => StylusPointProperties.NormalPressure, "7307502d-f9f4-4e18-b3f2-2ce1b1a3610c", false),
        (static () => StylusPointProperties.TangentPressure, "6da4488b-5244-41ec-905b-32d89ab80809", false),
        (static () => StylusPointProperties.ButtonPressure, "8b7fefc4-96aa-4bfe-ac26-8a5f0be07bf5", false),
        (static () => StylusPointProperties.XTiltOrientation, "a8d07b3a-8bf0-40b0-95a9-b80a6bb787bf", false),
        (static () => StylusPointProperties.YTiltOrientation, "0e932389-1d77-43af-ac00-5b950d6d4b2d", false),
        (static () => StylusPointProperties.AzimuthOrientation, "029123b4-8828-410b-b250-a0536595e5dc", false),
        (static () => StylusPointProperties.AltitudeOrientation, "82dec5c7-f6ba-4906-894f-66d68dfc456c", false),
        (static () => StylusPointProperties.TwistOrientation, "0d324960-13b2-41e4-ace6-7ae9d43d2d3b", false),
        (static () => StylusPointProperties.PitchRotation, "7f7e57b7-be37-4be1-a356-7a84160e1893", false),
        (static () => StylusPointProperties.RollRotation, "5d5d5e56-6ba9-4c5b-9fb0-851c91714e56", false),
        (static () => StylusPointProperties.YawRotation, "6a849980-7c3a-45b7-aa82-90a262950e89", false),
        (static () => StylusPointProperties.TipButton, "039143d3-78cb-449c-a8e7-67d18864c332", true),
        (static () => StylusPointProperties.BarrelButton, "f0720328-663b-418f-85a6-9531ae3ecdfa", true),
        (static () => StylusPointProperties.SecondaryTipButton, "67743782-0ee5-419a-a12b-273a9ec08f3d", true),
    ];

    /// <summary>Every field initializes with its exact genuine identifier and button classification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CatalogFieldsRetainCanonicalValues()
    {
        foreach (var item in Catalog)
        {
            var property = item.Read();
            await Assert.That(property is not null).IsTrue();
            Check(property!.Id == Guid.Parse(item.Id), item.Id);
            Check(property!.IsButton == item.Button, item.Id);
        }
    }

    /// <summary>Repeated reads preserve each singleton while different fields retain independent objects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CatalogFieldsRetainStableDistinctReferences()
    {
        var references = new HashSet<StylusPointProperty>(ReferenceEqualityComparer.Instance);
        foreach (var item in Catalog)
        {
            var property = item.Read();
            await Assert.That(ReferenceEquals(property, item.Read())).IsTrue();
            Check(references.Add(property), item.Id);
            var independent = new StylusPointProperty(property.Id, property.IsButton);
            Check(!ReferenceEquals(property, independent), item.Id);
            Check(property.Id == independent.Id && property.IsButton == independent.IsButton, item.Id);
        }
    }

    /// <summary>Pressure remains continuous metadata and only the three canonical buttons are buttons.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonPressureIsSeparateFromButtonProperties()
    {
        await Assert.That(!StylusPointProperties.ButtonPressure.IsButton).IsTrue();
        Check(StylusPointProperties.TipButton.IsButton, "Tip button");
        Check(StylusPointProperties.BarrelButton.IsButton, "Barrel button");
        Check(StylusPointProperties.SecondaryTipButton.IsButton, "Secondary tip button");
    }

    /// <summary>Checks a behavioral expectation with the pinned identifier as diagnostic context.</summary>
    /// <param name="condition">The expectation to require.</param>
    /// <param name="message">The diagnostic context.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}

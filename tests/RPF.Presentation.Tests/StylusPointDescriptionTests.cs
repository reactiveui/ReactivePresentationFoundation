// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF stylus point description contract and behavior.</summary>
[NotInParallel]
[SuppressMessage("Performance", "PSH1000", Justification = "Focused parity lambdas retain their nearby test vectors.")]
[SuppressMessage("Performance", "PSH1100", Justification = "Bounded reflection and sequence checks are not production hot paths.")]
[SuppressMessage("Maintainability", "RCS1208", Justification = "Small assertion helpers favor the direct failure branch.")]
[SuppressMessage("Style", "SST1471", Justification = "Numeric literals are canonical WPF contract vectors and metadata counts.")]
[SuppressMessage("Reliability", "SST1473", Justification = "Exact floating-point metadata values are the contract under test.")]
[SuppressMessage("Style", "SST1486", Justification = "Repeated parameter and member names are pinned contract expectations.")]
[SuppressMessage("Documentation", "SST1611", Justification = "Private focused-test helper parameters are self-describing.")]
[SuppressMessage("Documentation", "SST1615", Justification = "Private focused-test helper return values are self-evident from their signatures.")]
[SuppressMessage("Documentation", "SST1618", Justification = "The private exception-capture type parameter is self-describing.")]
[SuppressMessage("Style", "SST2202", Justification = "Explicit construction types keep parity fixtures readable.")]
public sealed class StylusPointDescriptionTests
{
    /// <summary>Checks the default description, property queries, and read-only projection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultDescriptionContainsRequiredProperties()
    {
        var description = new StylusPointDescription();
        var properties = description.GetStylusPointProperties();
        await Assert.That(description.PropertyCount).IsEqualTo(3);
        Check(properties.Count == 3, "Default property count");
        Check(properties[0].Id == StylusPointProperties.X.Id, "Default X");
        Check(properties[1].Id == StylusPointProperties.Y.Id, "Default Y");
        Check(properties[2].Id == StylusPointProperties.NormalPressure.Id, "Default pressure");
        Check(description.HasProperty(StylusPointProperties.X), "Has X");
        Check(description.HasProperty(StylusPointProperties.Y), "Has Y");
        Check(description.HasProperty(StylusPointProperties.NormalPressure), "Has pressure");
        Check(!description.HasProperty(StylusPointProperties.Z), "Missing Z");
        Check(ReferenceEquals(description.GetPropertyInfo(StylusPointProperties.X), properties[0]), "X metadata identity");
        Check(Capture<ArgumentNullException>(() => description.HasProperty(null!)).ParamName == "stylusPointProperty", "Has null");
        Check(Capture<ArgumentNullException>(() => description.GetPropertyInfo(null!)).ParamName == "stylusPointProperty", "Get null");
        var missing = Capture<ArgumentException>(() => description.GetPropertyInfo(StylusPointProperties.Z));
        Check(missing.ParamName is null && missing.Message.StartsWith("stylusPointProperty", StringComparison.Ordinal), "Missing property");
        _ = Capture<NotSupportedException>(() => ((IList<StylusPointPropertyInfo>)properties)[0] = properties[1]);
    }

    /// <summary>Checks all public construction validation paths and a valid extended description.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorValidatesRequiredOrderDuplicatesAndButtons()
    {
        var required = Required();
        Check(Capture<ArgumentNullException>(() => _ = new StylusPointDescription(null!)).ParamName == "stylusPointPropertyInfos", "Null sequence");
        CheckInvalid(required[..2], "Required count");
        CheckInvalid([required[1], required[0], required[2]], "Required X");
        CheckInvalid([required[0], required[2], required[1]], "Required Y");
        CheckInvalid([required[0], required[1], Info(StylusPointProperties.Z)], "Required pressure");
        CheckInvalid([.. required, Info(StylusPointProperties.X)], "Duplicate");
        CheckInvalid([.. required, Info(StylusPointProperties.TipButton), Info(StylusPointProperties.Z)], "Button ordering");

        var tooMany = new List<StylusPointPropertyInfo>(required);
        for (var index = 0; index < 32; index++)
        {
            tooMany.Add(Info(new StylusPointProperty(GuidFrom(index), true)));
        }

        CheckInvalid(tooMany, "Maximum buttons");
        var value = Info(StylusPointProperties.Z);
        var firstButton = Info(StylusPointProperties.TipButton);
        var secondButton = Info(StylusPointProperties.BarrelButton);
        var description = new StylusPointDescription([.. required, value, firstButton, secondButton]);
        await Assert.That(description.PropertyCount).IsEqualTo(6);
        Check(description.HasProperty(value), "Extended value");
        Check(description.HasProperty(firstButton), "Extended button");
    }

    /// <summary>Checks compatibility, common-description selection, and subset behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompatibilityCommonDescriptionAndSubsetsMatchWpf()
    {
        var customA = new StylusPointProperty(GuidFrom(40), false);
        var customB = new StylusPointProperty(GuidFrom(41), false);
        var leftA = Info(customA, 0, 10);
        var rightA = Info(customA, -20, 30);
        var left = new StylusPointDescription([.. Required(), leftA, Info(customB)]);
        var compatible = new StylusPointDescription([.. Required(), rightA, Info(customB, 4, 8)]);
        var shortDescription = new StylusPointDescription([.. Required(), rightA]);
        var different = new StylusPointDescription([.. Required(), Info(new StylusPointProperty(GuidFrom(42), false)), Info(customB)]);
        var oppositeKind = new StylusPointDescription([.. Required(), Info(new StylusPointProperty(customA.Id, true))]);

        await Assert.That(StylusPointDescription.AreCompatible(left, compatible)).IsTrue();
        Check(!StylusPointDescription.AreCompatible(left, shortDescription), "Different counts");
        Check(!StylusPointDescription.AreCompatible(left, different), "Different identifiers");
        Check(!StylusPointDescription.AreCompatible(shortDescription, oppositeKind), "Different button kind");
        Check(Capture<ArgumentNullException>(() => StylusPointDescription.AreCompatible(null!, left)).ParamName == "stylusPointDescription", "Null left");
        Check(Capture<ArgumentNullException>(() => StylusPointDescription.AreCompatible(left, null!)).ParamName == "stylusPointDescription", "Null right");

        var preserve = new StylusPointDescription([.. Required(), Info(customB, 8, 9), rightA]);
        var common = StylusPointDescription.GetCommonDescription(left, preserve);
        var commonProperties = common.GetStylusPointProperties();
        Check(commonProperties.Count == 5, "Common count");
        Check(ReferenceEquals(commonProperties[3], rightA), "Preserved A metadata");
        Check(commonProperties[4].Id == customB.Id, "Common left order");
        var none = StylusPointDescription.GetCommonDescription(
            shortDescription,
            new StylusPointDescription([.. Required(), Info(customB)]));
        Check(none.PropertyCount == 3, "No optional common properties");
        Check(Capture<ArgumentNullException>(() => StylusPointDescription.GetCommonDescription(null!, left)).ParamName == "stylusPointDescription", "Common null left");
        Check(Capture<ArgumentNullException>(() => StylusPointDescription.GetCommonDescription(left, null!)).ParamName == "stylusPointDescriptionPreserveInfo", "Common null right");

        Check(shortDescription.IsSubsetOf(left), "Subset");
        Check(!left.IsSubsetOf(shortDescription), "Larger is not subset");
        Check(!shortDescription.IsSubsetOf(new StylusPointDescription([.. Required(), Info(customB)])), "Missing subset property");
        Check(Capture<ArgumentNullException>(() => left.IsSubsetOf(null!)).ParamName == "stylusPointDescriptionSuperset", "Subset null");
    }

    /// <summary>Checks the complete runtime shape and internal packet-layout helpers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompleteShapeAndInternalPacketHelpersMatchWpf()
    {
        var type = typeof(StylusPointDescription);
        Check(type.IsPublic && !type.IsSealed && type.BaseType == typeof(object), "Type shape");
        Check(type.Assembly.GetName().Name == "PresentationCore" && type.Namespace == "System.Windows.Input", "Owner");
        Check(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Length == 2, "Public constructors");
        Check(type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "Public fields");
        Check(type.GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Length == 0, "Public events");

        var internalConstructor = type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).Single();
        var required = Required();
        var synthesized = (StylusPointDescription)internalConstructor.Invoke([required, -1]);
        Check((int)Property(synthesized, "ButtonCount") == 0, "No buttons");
        Check(!(bool)Property(synthesized, "ContainsTruePressure"), "Synthesized pressure");
        Check((int)Property(synthesized, "OriginalPressureIndex") == -1, "Original pressure index");
        Check((int)Invoke(synthesized, "GetInputArrayLengthPerPoint") == 2, "Synthesized input length");
        Check((int)Invoke(synthesized, "GetExpectedAdditionalDataCount") == 0, "Default additional length");
        Check((int)Invoke(synthesized, "GetOutputArrayLengthPerPoint") == 3, "Synthesized output length");
        var ids = (Guid[])Invoke(synthesized, "GetStylusPointPropertyIds");
        Check(ids.SequenceEqual(required.Select(static item => item.Id)), "Property identifiers");

        var buttonDescription = new StylusPointDescription([.. required, Info(StylusPointProperties.TipButton), Info(StylusPointProperties.BarrelButton)]);
        Check((int)Property(buttonDescription, "ButtonCount") == 2, "Button count");
        Check((bool)Property(buttonDescription, "ContainsTruePressure"), "True pressure");
        Check((int)Invoke(buttonDescription, "GetInputArrayLengthPerPoint") == 4, "Button input length");
        Check((int)Invoke(buttonDescription, "GetExpectedAdditionalDataCount") == 1, "Packed button length");
        Check((int)Invoke(buttonDescription, "GetOutputArrayLengthPerPoint") == 4, "True pressure output length");
        Check((int)Invoke(buttonDescription, "GetButtonBitPosition", StylusPointProperties.TipButton) == 0, "First button bit");
        Check((int)Invoke(buttonDescription, "GetButtonBitPosition", StylusPointProperties.BarrelButton) == 1, "Second button bit");
        Check((int)Invoke(buttonDescription, "GetButtonBitPosition", StylusPointProperties.SecondaryTipButton) == -1, "Missing button bit");
        _ = Capture<TargetInvocationException>(() => Invoke(buttonDescription, "GetButtonBitPosition", StylusPointProperties.Z));
        await Assert.That((int)Invoke(buttonDescription, "GetPropertyIndex", StylusPointProperties.BarrelButton.Id)).IsEqualTo(4);
    }

    /// <summary>Creates the three required property metadata values.</summary>
    private static StylusPointPropertyInfo[] Required() =>
    [
        Info(StylusPointProperties.X),
        Info(StylusPointProperties.Y),
        Info(StylusPointProperties.NormalPressure),
    ];

    /// <summary>Creates property metadata with deterministic metrics.</summary>
    private static StylusPointPropertyInfo Info(StylusPointProperty property, int minimum = 0, int maximum = 100) =>
        new(property, minimum, maximum, StylusPointPropertyUnit.None, 1.0F);

    /// <summary>Creates a deterministic unique identifier.</summary>
    private static Guid GuidFrom(int value) => new(value, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);

    /// <summary>Checks that description construction fails for invalid metadata.</summary>
    private static void CheckInvalid(IEnumerable<StylusPointPropertyInfo> properties, string label)
    {
        var exception = Capture<ArgumentException>(() => _ = new StylusPointDescription(properties));
        Check(exception.ParamName == "stylusPointPropertyInfos", label);
    }

    /// <summary>Reads an internal property.</summary>
    private static object Property(object target, string name) =>
        target.GetType().GetProperty(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target)!;

    /// <summary>Invokes an internal method.</summary>
    private static object Invoke(object target, string name, params object[] arguments) =>
        target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(target, arguments)!;

    /// <summary>Captures an expected exception.</summary>
    private static T Capture<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    /// <summary>Checks a condition.</summary>
    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

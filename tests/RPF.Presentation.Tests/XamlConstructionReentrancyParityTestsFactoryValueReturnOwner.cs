// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Provides private value-returning factories with inapplicable public candidates.</summary>
public static class XamlConstructionReentrancyParityTestsFactoryValueReturnOwner
{
    /// <summary>The value stored in the returned struct.</summary>
    private const int StructValue = 41;

    /// <summary>The value assigned to reference arguments.</summary>
    private const int UpdatedValue = 29;

    /// <summary>The multiplier applied by the argument factory.</summary>
    private const int ArgumentMultiplier = 2;

    /// <summary>The integer returned by the zero-argument factory.</summary>
    private static readonly int NumberValue = int.Parse("37", CultureInfo.InvariantCulture);

    /// <summary>The value returned by the populated nullable factory.</summary>
    private static readonly int NullableValue = int.Parse("43", CultureInfo.InvariantCulture);

    /// <summary>The enum marker returned by the zero-argument factory.</summary>
    private static readonly Marker EnumMarker = Enum.Parse<Marker>(nameof(Marker.Selected));

    /// <summary>Preserves a nullable by-reference factory signature.</summary>
    /// <param name="value">The integer updated before returning null.</param>
    /// <returns>The nullable result.</returns>
    private delegate int? NullableRefFactory(ref int value);

    /// <summary>Preserves a throwing by-reference factory signature.</summary>
    /// <param name="value">The integer updated before throwing.</param>
    /// <param name="failure">The exception supplied by the caller.</param>
    /// <returns>The result type.</returns>
    private delegate int ThrowRefFactory(ref int value, InvalidOperationException failure);

    /// <summary>Preserves the by-reference factory signature.</summary>
    /// <param name="value">The argument to replace.</param>
    /// <returns>The original argument.</returns>
    private delegate int RefFactory(ref int value);

    /// <summary>Provides a visible enum result for the factory.</summary>
    public enum Marker
    {
        /// <summary>The default marker.</summary>
        None = 0,

        /// <summary>The selected factory result.</summary>
        Selected = 53,
    }

    /// <summary>Provides an inapplicable public number candidate.</summary>
    /// <param name="value">The text whose length would be returned.</param>
    /// <returns>The text length.</returns>
    public static int Number(string value)
    {
        _ = (Func<int>)Number;
        return value.Length;
    }

    /// <summary>Provides an inapplicable public struct candidate.</summary>
    /// <param name="value">The text whose length would populate the struct.</param>
    /// <returns>A struct.</returns>
    public static XamlConstructionReentrancyParityTestsFactoryValueReturnStruct Struct(string value)
    {
        _ = (Func<XamlConstructionReentrancyParityTestsFactoryValueReturnStruct>)Struct;
        return new(value.Length);
    }

    /// <summary>Provides an inapplicable public populated-nullable candidate.</summary>
    /// <param name="value">The text whose length would populate the nullable value.</param>
    /// <returns>The nullable text length.</returns>
    public static int? NullablePresent(string value)
    {
        _ = (Func<int?>)NullablePresent;
        _ = (Func<int?>)NullableEmpty;
        return value.Length;
    }

    /// <summary>Provides an inapplicable public empty-nullable candidate.</summary>
    /// <param name="value">The text forwarded to the populated candidate.</param>
    /// <returns>The forwarded text length.</returns>
    public static int? NullableEmpty(string value) => NullablePresent(value);

    /// <summary>Provides an inapplicable public candidate for a value argument.</summary>
    /// <returns>The default numeric candidate value.</returns>
    public static int WithArgument()
    {
        _ = (Func<int, int>)WithArgument;
        _ = (RefFactory)WithReference;
        return 0;
    }

    /// <summary>Provides an inapplicable public candidate for a reference argument.</summary>
    /// <returns>The value from the argument candidate.</returns>
    public static int WithReference() => WithArgument();

    /// <summary>Provides an inapplicable public enum candidate.</summary>
    /// <param name="value">The text used to choose the marker.</param>
    /// <returns>The public candidate marker.</returns>
    public static Marker EnumValue(string value)
    {
        _ = (Func<Marker>)EnumValue;
        return value.Length == 0 ? default : Marker.Selected;
    }

    /// <summary>Provides an inapplicable public nullable-reference candidate.</summary>
    /// <returns>The value from the reference candidate.</returns>
    public static int? WithNull()
    {
        _ = (NullableRefFactory)WithNull;
        return WithReference();
    }

    /// <summary>Provides an inapplicable public throwing-reference candidate.</summary>
    /// <returns>The value from the numeric argument candidate.</returns>
    public static int WithThrow()
    {
        _ = (ThrowRefFactory)WithThrow;
        return WithArgument();
    }

    /// <summary>Returns the integer marker.</summary>
    /// <returns>The integer marker.</returns>
    private static int Number() => NumberValue;

    /// <summary>Returns the struct marker.</summary>
    /// <returns>The struct containing the marker.</returns>
    private static XamlConstructionReentrancyParityTestsFactoryValueReturnStruct Struct() => new(StructValue);

    /// <summary>Returns a populated nullable marker.</summary>
    /// <returns>The populated nullable marker.</returns>
    private static int? NullablePresent() => NullableValue;

    /// <summary>Returns an empty nullable.</summary>
    /// <returns>A null nullable.</returns>
    private static int? NullableEmpty() => null;

    /// <summary>Doubles its integer argument.</summary>
    /// <param name="value">The original integer.</param>
    /// <returns>The doubled value.</returns>
    private static int WithArgument(int value) => value * ArgumentMultiplier;

    /// <summary>Returns the selected enum marker.</summary>
    /// <returns>The selected enum value.</returns>
    private static Marker EnumValue() => EnumMarker;

    /// <summary>Updates a reference and returns an empty nullable.</summary>
    /// <param name="value">The reference updated before returning.</param>
    /// <returns>An empty result after updating the reference.</returns>
    private static int? WithNull(ref int value)
    {
        value = UpdatedValue;
        return null;
    }

    /// <summary>Updates a reference and throws the caller's exception.</summary>
    /// <param name="value">The reference updated before throwing.</param>
    /// <param name="failure">The exact exception to throw.</param>
    /// <returns>No value because the method throws.</returns>
    private static int WithThrow(ref int value, InvalidOperationException failure)
    {
        value = UpdatedValue;
        throw failure;
    }

    /// <summary>Replaces the reference and returns its previous integer value.</summary>
    /// <param name="value">The reference argument.</param>
    /// <returns>The original value.</returns>
    private static int WithReference(ref int value)
    {
        var original = value;
        value = UpdatedValue;
        return original;
    }
}

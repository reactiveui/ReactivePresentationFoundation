// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/CustomAttributeSerializer.cs.
using System.Globalization;
using System.Text;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Checks the values of extended properties.</summary>
internal static partial class ExtendedPropertySerializer
{
    /// <summary>Stores the message for a value of the wrong type.</summary>
    private static readonly CompositeFormat InvalidValueTypeFormat = CompositeFormat.Parse(IsfMessages.InvalidValueType);

    /// <summary>Stores the message for a value that must be one of two types.</summary>
    private static readonly CompositeFormat InvalidValueTypeEitherFormat = CompositeFormat.Parse(IsfMessages.InvalidValueTypeEither);

    /// <summary>Stores the message for a value that is not defined for its enumeration.</summary>
    private static readonly CompositeFormat InvalidValueOfTypeFormat = CompositeFormat.Parse(IsfMessages.InvalidValueOfType);

    /// <summary>The checks for the values of the properties that the drawing attributes define.</summary>
    private static readonly Dictionary<Guid, Action<object>> KnownValidators = new()
    {
        [KnownIds.Color] = static value => RequireType(value, typeof(Color)),
        [KnownIds.CurveFittingError] = static value => RequireType(value, typeof(int)),
        [KnownIds.DrawingFlags] = static value => RequireType(value, typeof(DrawingFlags)),
        [KnownIds.StylusTip] = ValidateStylusTip,
        [KnownIds.StylusTipTransform] = ValidateStylusTipTransform,
        [KnownIds.IsHighlighter] = static value => RequireType(value, typeof(bool)),
        [KnownIds.StylusHeight] = static value => ValidateSize(value, DrawingAttributes.MinHeight, DrawingAttributes.MaxHeight, IsfMessages.InvalidHeight),
        [KnownIds.StylusWidth] = static value => ValidateSize(value, DrawingAttributes.MinWidth, DrawingAttributes.MaxWidth, IsfMessages.InvalidWidth),
        [KnownIds.Transparency] = static value => RequireType(value, typeof(byte)),
    };

    /// <summary>Checks that a value may be stored as the data of a property.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="value">The value, which must not be null.</param>
    internal static void Validate(Guid id, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (id == Guid.Empty)
        {
            throw new ArgumentException(IsfMessages.InvalidGuid);
        }

        if (KnownValidators.TryGetValue(id, out var validator))
        {
            validator(value);
            return;
        }

        if (!UsesEmbeddedTypeInformation(id))
        {
            RequireType(value, typeof(byte[]));
            return;
        }

        var type = SerializationHelper.ConvertToIsfType(value.GetType(), true);
        if (type is not (IsfType.CharArray or IsfType.DateTimeArray or IsfType.Char or IsfType.DateTime))
        {
            return;
        }

        TryEncode(id, value, type);
    }

    /// <summary>Checks that a value has an exact type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type that the value must have.</param>
    private static void RequireType(object value, Type type)
    {
        if (value.GetType() == type)
        {
            return;
        }

        throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, InvalidValueTypeFormat, type), nameof(value));
    }

    /// <summary>Checks the value of the stylus tip property.</summary>
    /// <param name="value">The value, which is a stylus tip or its integer value.</param>
    private static void ValidateStylusTip(object value)
    {
        var valueType = value.GetType();
        if (valueType != typeof(StylusTip) && valueType != typeof(int))
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, InvalidValueTypeEitherFormat, typeof(StylusTip), typeof(int)), nameof(value));
        }

        if (Enum.IsDefined((StylusTip)Convert.ToInt32(value, CultureInfo.InvariantCulture)))
        {
            return;
        }

        throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, InvalidValueOfTypeFormat, value, typeof(StylusTip)), nameof(value));
    }

    /// <summary>Checks the value of the stylus tip transform property.</summary>
    /// <param name="value">The value, which is a matrix or its text form.</param>
    private static void ValidateStylusTipTransform(object value)
    {
        if (value is string)
        {
            return;
        }

        if (value is not Matrix matrix)
        {
            throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, InvalidValueTypeEitherFormat, typeof(string), typeof(Matrix)), nameof(value));
        }

        if (!matrix.HasInverse)
        {
            throw new ArgumentException(IsfMessages.MatrixNotInvertible, nameof(value));
        }

        RequireFinite(matrix.M11);
        RequireFinite(matrix.M12);
        RequireFinite(matrix.M21);
        RequireFinite(matrix.M22);
        RequireFinite(matrix.OffsetX);
        RequireFinite(matrix.OffsetY);
    }

    /// <summary>Checks that a member of a matrix is a finite number.</summary>
    /// <param name="member">The member.</param>
    private static void RequireFinite(double member)
    {
        if (double.IsNaN(member))
        {
            throw new ArgumentException(IsfMessages.MatrixContainsNaN, "value");
        }

        if (!double.IsInfinity(member))
        {
            return;
        }

        throw new ArgumentException(IsfMessages.MatrixContainsInfinity, "value");
    }

    /// <summary>Checks the value of the stylus width or height property.</summary>
    /// <param name="value">The value, which must be a double.</param>
    /// <param name="minimum">The smallest allowed size.</param>
    /// <param name="maximum">The largest allowed size.</param>
    /// <param name="message">The message for a size outside the range.</param>
    private static void ValidateSize(object value, double minimum, double maximum, string message)
    {
        RequireType(value, typeof(double));
        var size = (double)value;
        if (size >= minimum && size <= maximum)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(value), message);
    }

    /// <summary>Writes a value that may hold characters or dates that cannot be stored, to find out whether it can be stored.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="value">The value.</param>
    /// <param name="type">The type code of the value.</param>
    private static void TryEncode(Guid id, object value, IsfType type)
    {
        try
        {
            using var stream = new MemoryStream();
            EncodeAttribute(id, value, type, stream);
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException(IsfMessages.InvalidData, ex);
        }
        catch (OverflowException ex)
        {
            throw new ArgumentException(IsfMessages.InvalidData, ex);
        }
    }
}

#nullable restore annotations

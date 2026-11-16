// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the messages of the exceptions that the Ink Serialized Format code raises.</summary>
internal static class IsfMessages
{
    /// <summary>The message for any failure while reading or writing Ink Serialized Format data.</summary>
    internal const string OperationFailed = "InkSerializedFormat operation failed.";

    /// <summary>The message for a stream that cannot be read.</summary>
    internal const string StreamRead = "Cannot read from the stream.";

    /// <summary>The message for a stream that cannot be written.</summary>
    internal const string StreamWrite = "Cannot write to the stream.";

    /// <summary>The message for a stream that holds no data.</summary>
    internal const string DataLength = "The length of the ISF data must be greater than zero.";

    /// <summary>The message for a stream whose content is not a valid ink stream.</summary>
    internal const string InvalidStream = "Stream is not valid.";

    /// <summary>The message for a property data type that cannot be stored.</summary>
    internal const string InvalidDataType = "Property data must be a non-reference variant compatible type.";

    /// <summary>The message for property data that cannot be written or read.</summary>
    internal const string InvalidExtendedProperty = "Extended property data type is not valid.";

    /// <summary>The message for an empty GUID.</summary>
    internal const string InvalidGuid = "GUID cannot be empty.";

    /// <summary>The message for property data that was rejected when it was tried out.</summary>
    internal const string InvalidData = "The specified data is invalid, see inner exception for details.";

    /// <summary>The message for a size smaller than the data that was decoded.</summary>
    internal const string InvalidSize = "The specified size is less than the information decoded in the ISF stream.";

    /// <summary>The message for a property that has no data to load.</summary>
    internal const string EmptyData = "No data to load.";

    /// <summary>The message for a bit count outside the supported range.</summary>
    internal const string BitCountOutOfRange = "Count must be less than or equal to bits per byte and greater than zero.";

    /// <summary>The message for reading past the end of a bit stream.</summary>
    internal const string EndOfStream = "End of stream reached.";

    /// <summary>The message for a bit count that exceeds the bits that remain.</summary>
    internal const string BitCountExceedsRemaining = "Count must be less than or equal to remaining number of bits in stream.";

    /// <summary>The message for a bit stream length that exceeds its buffer.</summary>
    internal const string InvalidBufferLength = "Maximum buffer length must be within actual buffer length.";

    /// <summary>The message for a matrix that cannot be inverted.</summary>
    internal const string MatrixNotInvertible = "The specified Matrix must be invertible.";

    /// <summary>The message for a matrix that holds NaN.</summary>
    internal const string MatrixContainsNaN = "NaN is not a valid value for Matrix member.";

    /// <summary>The message for a matrix that holds infinity.</summary>
    internal const string MatrixContainsInfinity = "Infinity member value is not valid in Matrix.";

    /// <summary>The message for a value of the wrong type for a known property.</summary>
    internal const string InvalidValueType = "Value must be of type '{0}'.";

    /// <summary>The message for a value that must be one of two types.</summary>
    internal const string InvalidValueTypeEither = "Value must be of type '{0}' or '{1}'.";

    /// <summary>The message for a value that is not defined for its enumeration.</summary>
    internal const string InvalidValueOfType = "Invalid value '{0}' for type '{1}'.";

    /// <summary>The message for a width outside the supported range.</summary>
    internal const string InvalidWidth = "Width must be between DrawingAttributes.MinWidth and DrawingAttributes.MaxWidth.";

    /// <summary>The message for a height outside the supported range.</summary>
    internal const string InvalidHeight = "Height must be between DrawingAttributes.MinHeight and DrawingAttributes.MaxHeight.";
}

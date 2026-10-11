// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stores independent clipboard representations.</summary>
public interface IDataObject
{
    /// <summary>Gets a representation by its managed type.</summary>
    /// <param name="format">The representation type.</param>
    /// <returns>The representation, or null.</returns>
    object? GetData(Type format);

    /// <summary>Gets a representation.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>The representation, or null.</returns>
    object? GetData(string format);

    /// <summary>Gets a representation with optional text conversion.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="autoConvert">Whether plain text conversion is permitted.</param>
    /// <returns>The representation, or null.</returns>
    object? GetData(string format, bool autoConvert);

    /// <summary>Checks for a representation by its managed type.</summary>
    /// <param name="format">The representation type.</param>
    /// <returns>Whether it is available.</returns>
    bool GetDataPresent(Type format);

    /// <summary>Determines whether a format is available.</summary>
    /// <param name="format">The format name.</param>
    /// <returns>Whether the representation exists.</returns>
    bool GetDataPresent(string format);

    /// <summary>Determines whether a format is available.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="autoConvert">Whether plain text conversion is permitted.</param>
    /// <returns>Whether the representation exists.</returns>
    bool GetDataPresent(string format, bool autoConvert);

    /// <summary>Gets all available format names.</summary>
    /// <returns>The format names.</returns>
    string[] GetFormats();

    /// <summary>Gets all available format names.</summary>
    /// <param name="autoConvert">Whether converted text formats are included.</param>
    /// <returns>The format names.</returns>
    string[] GetFormats(bool autoConvert);

    /// <summary>Stores a representation by its managed type.</summary>
    /// <param name="format">The representation type.</param>
    /// <param name="data">The representation.</param>
    void SetData(Type format, object data);

    /// <summary>Stores a representation using its managed type.</summary>
    /// <param name="data">The representation.</param>
    void SetData(object data);

    /// <summary>Stores a representation.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="data">The representation.</param>
    void SetData(string format, object data);

    /// <summary>Stores a representation.</summary>
    /// <param name="format">The format name.</param>
    /// <param name="data">The representation.</param>
    /// <param name="autoConvert">Whether this representation permits plain text conversion.</param>
    void SetData(string format, object data, bool autoConvert);
}

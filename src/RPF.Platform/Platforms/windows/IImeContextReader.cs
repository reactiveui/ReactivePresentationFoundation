// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>Reads the strings that an IMM32 input context holds while a composition message is handled.</summary>
internal interface IImeContextReader
{
    /// <summary>Reads the composition string or the result string.</summary>
    /// <param name="index">The GCS_COMPSTR or GCS_RESULTSTR index.</param>
    /// <returns>The string, which is empty when the input context has none.</returns>
    string ReadString(uint index);

    /// <summary>Reads the attribute of each UTF-16 code unit of the composition string.</summary>
    /// <returns>The ATTR_ values, or an empty array when the input context has none.</returns>
    byte[] ReadAttributes();

    /// <summary>Reads the cursor position in the composition string.</summary>
    /// <returns>The index in UTF-16 code units.</returns>
    int ReadCursor();
}

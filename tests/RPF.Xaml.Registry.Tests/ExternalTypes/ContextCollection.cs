// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace NullableRegistration.ExternalTypes;

/// <summary>External collection used only as an element data context.</summary>
public sealed class ContextCollection : IEnumerable
{
    /// <summary>Gets the metadata probe value.</summary>
    public string Label => "element context";

    /// <inheritdoc/>
    public IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
}

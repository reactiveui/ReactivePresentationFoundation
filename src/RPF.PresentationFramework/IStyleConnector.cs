// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Connects events in compiled styles and templates to generated component code.</summary>
public interface IStyleConnector
{
    /// <summary>Connects an identifier to its constructed style or template target.</summary>
    /// <param name="connectionId">The compiler assigned identifier.</param>
    /// <param name="target">The constructed object.</param>
#nullable disable annotations
    void Connect(int connectionId, object target);
#nullable restore annotations
}

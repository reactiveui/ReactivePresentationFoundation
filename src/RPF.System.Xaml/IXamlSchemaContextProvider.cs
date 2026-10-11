// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides the schema context used by a XAML service.</summary>
public interface IXamlSchemaContextProvider
{
    /// <summary>Gets the schema context.</summary>
    XamlSchemaContext SchemaContext { get; }
}

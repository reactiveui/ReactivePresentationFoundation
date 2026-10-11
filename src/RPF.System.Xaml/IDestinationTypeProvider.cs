// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Provides the CLR destination type for a markup or conversion operation.</summary>
public interface IDestinationTypeProvider
{
    /// <summary>Gets the CLR type associated with the destination.</summary>
    /// <returns>The destination CLR type.</returns>
#nullable disable annotations
    Type GetDestinationType();
#nullable restore annotations
}

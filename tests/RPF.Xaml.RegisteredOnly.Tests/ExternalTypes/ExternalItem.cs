// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlArrayGeneratorAot.External;

/// <summary>An element declared in an assembly that does not run the RPF generator.</summary>
/// <param name="number">The sample value.</param>
public sealed class ExternalItem(int number)
{
    /// <summary>Gets the sample value.</summary>
    public int Number { get; } = number;
}

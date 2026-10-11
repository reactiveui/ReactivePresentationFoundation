// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.XamlArrayGeneratorAot.Tests;

/// <summary>A local value element visible to generated assembly code.</summary>
/// <param name="Number">The sample value.</param>
internal readonly record struct LocalValue(int Number);

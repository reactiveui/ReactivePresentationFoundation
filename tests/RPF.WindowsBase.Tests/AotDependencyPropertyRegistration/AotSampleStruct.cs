// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Value type whose components are probed for zeroed default storage.</summary>
/// <param name="Count">The integer component.</param>
/// <param name="Scale">The floating-point component.</param>
internal readonly record struct AotSampleStruct(int Count, double Scale);

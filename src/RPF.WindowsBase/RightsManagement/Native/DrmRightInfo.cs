// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>A right that a bound license grants, with its validity.</summary>
/// <param name="RightName">The name of the right as the AD RMS client spells it.</param>
/// <param name="ValidFrom">The start of the validity, or <see cref="DateTime.MinValue"/>.</param>
/// <param name="ValidUntil">The end of the validity, or <see cref="DateTime.MaxValue"/>.</param>
internal readonly record struct DrmRightInfo(string? RightName, DateTime ValidFrom, DateTime ValidUntil);

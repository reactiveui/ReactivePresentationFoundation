// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace FoundationRealCarrier.Reader;

/// <summary>The complete assembly identity used to resolve an exported route.</summary>
/// <param name="Name">The assembly simple name.</param>
/// <param name="Version">The assembly version.</param>
/// <param name="Culture">The normalized assembly culture.</param>
/// <param name="PublicKeyToken">The complete public key token.</param>
internal sealed record Identity(string Name, string Version, string Culture, string PublicKeyToken);

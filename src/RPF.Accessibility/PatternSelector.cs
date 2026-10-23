// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;

namespace RPF.Accessibility;

/// <summary>Picks one provider out of the patterns a peer supports.</summary>
/// <param name="patterns">The patterns.</param>
/// <returns>The provider, or null when the peer does not support the pattern.</returns>
internal delegate object? PatternSelector(in PatternSet patterns);

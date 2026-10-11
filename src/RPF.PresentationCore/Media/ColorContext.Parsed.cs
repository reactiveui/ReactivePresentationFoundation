// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Threading;

namespace System.Windows.Media;

#nullable disable annotations

/// <content>Keeps the parsed form of the profile for as long as the context lives, so that a conversion does not read the profile again.</content>
public partial class ColorContext
{
    /// <summary>The parsed forms of the profile; the context owns them and drops them with itself.</summary>
    private readonly ParsedProfile _parsed = new();

    /// <summary>Gets the profile snapshot without copying it; the caller must not change it.</summary>
    internal byte[] ProfileSnapshot => _profile;

    /// <summary>Reads the stages of the profile once; the context owns the result and the stages are immutable, so concurrent conversions share them.</summary>
    /// <returns>The stages.</returns>
    /// <exception cref="FormatException">The profile is malformed.</exception>
    /// <exception cref="NotSupportedException">The profile has no supported transform.</exception>
    internal IccProfileStages ReadStages() => _parsed.GetStages(_profile);

    /// <summary>Reads the matrix and curve form of the profile once; the context owns the result and it is immutable, so concurrent conversions share it.</summary>
    /// <returns>The profile.</returns>
    /// <exception cref="FormatException">The profile is malformed.</exception>
    /// <exception cref="NotSupportedException">The profile is not an RGB matrix profile.</exception>
    internal IccMatrixProfile ReadMatrixProfile() => _parsed.GetMatrix(_profile);

    /// <summary>Holds the results of parsing one profile; each is set once and never replaced.</summary>
    private sealed class ParsedProfile
    {
        /// <summary>The stages of the profile.</summary>
        private IccProfileStages _stages;

        /// <summary>The matrix and curve form of the profile.</summary>
        private IccMatrixProfile _matrix;

        /// <summary>Gets the stages, parsing the profile on the first call.</summary>
        /// <param name="profile">The profile bytes.</param>
        /// <returns>The shared stages.</returns>
        internal IccProfileStages GetStages(byte[] profile)
        {
            var stages = Volatile.Read(ref _stages);
            if (stages is not null)
            {
                return stages;
            }

            stages = IccProfileStages.Read(profile);
            return Interlocked.CompareExchange(ref _stages, stages, null) ?? stages;
        }

        /// <summary>Gets the matrix profile, parsing the profile on the first call.</summary>
        /// <param name="profile">The profile bytes.</param>
        /// <returns>The shared matrix profile.</returns>
        internal IccMatrixProfile GetMatrix(byte[] profile)
        {
            var matrix = Volatile.Read(ref _matrix);
            if (matrix is not null)
            {
                return matrix;
            }

            matrix = IccMatrixProfile.Parse(profile);
            return Interlocked.CompareExchange(ref _matrix, matrix, null) ?? matrix;
        }
    }
}

#nullable restore annotations

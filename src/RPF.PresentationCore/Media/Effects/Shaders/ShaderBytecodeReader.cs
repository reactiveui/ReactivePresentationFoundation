// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Presentation.Shaders;

/// <summary>Reads Direct3D 9 pixel shader bytecode (ps_2_0, ps_2_x and ps_3_0) into a validated <see cref="ShaderProgram"/>.</summary>
internal static class ShaderBytecodeReader
{
    /// <summary>The message of a bytecode length that is not a whole number of tokens, which WPF uses for the same case.</summary>
    internal const string NotWholeTokensMessage = "Shader bytecode must be an integral number of 4-byte words.";

    /// <summary>The smallest bytecode: a version token and an end token.</summary>
    internal const int MinimumTokens = 2;

    /// <summary>The largest number of statements a shader can have.</summary>
    internal const int MaximumStatements = 65_535;

    /// <summary>The message of a version this machine cannot run.</summary>
    internal const string UnsupportedVersionMessage = "The pixel shader version is not supported. Only ps_2_0, ps_2_x and ps_3_0 are supported.";

    /// <summary>The message of a truncated instruction.</summary>
    internal const string TruncatedMessage = "The pixel shader bytecode is truncated.";

    /// <summary>The message of a missing end token.</summary>
    internal const string MissingEndMessage = "The pixel shader bytecode has no end token.";

    /// <summary>The message of too many statements.</summary>
    internal const string TooLongMessage = "The pixel shader has too many instructions.";

    /// <summary>Parses compiled pixel shader bytecode.</summary>
    /// <param name="bytecode">The bytecode, as little-endian tokens.</param>
    /// <returns>The validated program.</returns>
    /// <exception cref="InvalidOperationException">The bytecode is not a valid, supported pixel shader.</exception>
    internal static ShaderProgram Parse(ReadOnlySpan<byte> bytecode)
    {
        if (bytecode.Length % ShaderTokens.TokenSize != 0)
        {
            throw Invalid(NotWholeTokensMessage);
        }

        if (bytecode.Length < MinimumTokens * ShaderTokens.TokenSize)
        {
            throw Invalid(TruncatedMessage);
        }

        var tokens = new uint[bytecode.Length / ShaderTokens.TokenSize];
        for (var i = 0; i < tokens.Length; i++)
        {
            tokens[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytecode[(i * ShaderTokens.TokenSize)..]);
        }

        return new ShaderDecoder(tokens).Decode();
    }

    /// <summary>Reads the version of compiled pixel shader bytecode without decoding it.</summary>
    /// <param name="bytecode">The bytecode.</param>
    /// <param name="major">The major version, or zero.</param>
    /// <param name="minor">The minor version, or zero.</param>
    /// <returns>Whether the bytecode starts with a pixel shader version token.</returns>
    internal static bool TryReadVersion(ReadOnlySpan<byte> bytecode, out int major, out int minor)
    {
        major = 0;
        minor = 0;
        return bytecode.Length >= ShaderTokens.TokenSize && TryReadVersion(BinaryPrimitives.ReadUInt32LittleEndian(bytecode), out major, out minor);
    }

    /// <summary>Reads the version from a version token.</summary>
    /// <param name="token">The first token of the bytecode.</param>
    /// <param name="major">The major version, or zero.</param>
    /// <param name="minor">The minor version, or zero.</param>
    /// <returns>Whether the token is a pixel shader version token.</returns>
    internal static bool TryReadVersion(uint token, out int major, out int minor)
    {
        major = 0;
        minor = 0;
        if ((token & ShaderTokens.VersionTypeMask) != ShaderTokens.PixelShaderMarker)
        {
            return false;
        }

        major = (int)((token >> ShaderTokens.MajorVersionShift) & ShaderTokens.VersionByteMask);
        minor = (int)(token & ShaderTokens.VersionByteMask);
        return true;
    }

    /// <summary>Checks that a version is one the machine can run.</summary>
    /// <param name="major">The major version.</param>
    /// <param name="minor">The minor version.</param>
    /// <returns>Whether ps_2_0, ps_2_x or ps_3_0 is meant.</returns>
    internal static bool IsSupportedVersion(int major, int minor) =>
        (major == ShaderTokens.ShaderModelTwo && minor <= 1) || (major == ShaderTokens.ShaderModelThree && minor == 0);

    /// <summary>Throws when a condition does not hold.</summary>
    /// <param name="condition">The condition that valid bytecode meets.</param>
    /// <param name="message">The reason to report when the condition does not hold.</param>
    /// <exception cref="InvalidOperationException">The condition does not hold.</exception>
    internal static void Require(bool condition, string message) => _ = condition ? true : throw Invalid(message);

    /// <summary>Creates the exception that reports invalid bytecode.</summary>
    /// <param name="message">The reason.</param>
    /// <returns>The exception.</returns>
    internal static InvalidOperationException Invalid(string message) => new(message);
}

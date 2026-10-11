// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace Microsoft.Win32;

/// <summary>Conservatively reconstructs the Linux launch command without application arguments.</summary>
internal static class GtkApplicationLaunchPrefix
{
    /// <summary>The maximum accepted proc command-line size, in bytes.</summary>
    internal const int MaximumCommandLineBytes = 64 * 1024;

    /// <summary>The number of entries in a direct host and assembly prefix.</summary>
    private const int DirectHostPrefixLength = 2;

    /// <summary>The number of entries in an exec option and its value.</summary>
    private const int OptionPairLength = 2;

    /// <summary>Interprets a complete proc command line and managed argument snapshot without I/O.</summary>
    /// <param name="commandLine">The complete, NUL-terminated proc command line.</param>
    /// <param name="managedArguments">The process's managed command-line arguments.</param>
    /// <param name="processPath">The absolute path of the running executable.</param>
    /// <param name="prefix">The executable and validated host arguments, excluding application arguments.</param>
    /// <returns>True when the launch prefix can be established safely.</returns>
    internal static bool TryCreate(ReadOnlySpan<byte> commandLine, string[]? managedArguments, string? processPath, out string[] prefix)
    {
        prefix = [];
        if (!HasValidInput(commandLine, managedArguments, processPath))
        {
            return false;
        }

        if (!TryDecode(commandLine, out var arguments) || !TryGetPrefixLength(arguments, managedArguments!, out var prefixLength) ||
            !IsCompatiblePrefix(arguments, prefixLength, managedArguments![0], processPath!))
        {
            return false;
        }

        prefix = new string[prefixLength];
        prefix[0] = processPath!;
        Array.Copy(arguments, 1, prefix, 1, prefixLength - 1);
        if (prefixLength == 1)
        {
            return true;
        }

        // Replaying a relative operand would depend on the launcher's working directory.
        prefix[^1] = managedArguments![0];
        return true;
    }

    /// <summary>Validates the native data and required executable path.</summary>
    /// <param name="commandLine">The complete native command line.</param>
    /// <param name="managedArguments">The managed arguments.</param>
    /// <param name="processPath">The executable path.</param>
    /// <returns>Whether all required inputs are present.</returns>
    private static bool HasValidInput(ReadOnlySpan<byte> commandLine, string[]? managedArguments, string? processPath) =>
        !commandLine.IsEmpty && commandLine.Length <= MaximumCommandLineBytes && commandLine[^1] == 0 &&
        managedArguments is { Length: > 0 } && IsAbsolute(processPath) && !string.IsNullOrEmpty(managedArguments[0]);

    /// <summary>Decodes the NUL-separated arguments without replacing invalid bytes.</summary>
    /// <param name="commandLine">The validated native command line.</param>
    /// <param name="arguments">The decoded native arguments.</param>
    /// <returns>Whether the command line is valid UTF-8.</returns>
    private static bool TryDecode(ReadOnlySpan<byte> commandLine, out string[] arguments)
    {
        arguments = [];
        try
        {
            arguments = new UTF8Encoding(false, true).GetString(commandLine[..^1]).Split('\0');
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>Checks that managed application arguments match the native suffix.</summary>
    /// <param name="arguments">The decoded native arguments.</param>
    /// <param name="managedArguments">The managed argument snapshot.</param>
    /// <param name="prefixLength">The native prefix length.</param>
    /// <returns>Whether the suffix matches.</returns>
    private static bool TryGetPrefixLength(string[] arguments, string[] managedArguments, out int prefixLength)
    {
        prefixLength = arguments.Length - (managedArguments.Length - 1);
        if (prefixLength < 1 || arguments[0].Length == 0)
        {
            return false;
        }

        for (var i = 1; i < managedArguments.Length; i++)
        {
            if (!string.Equals(arguments[prefixLength + i - 1], managedArguments[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks the native prefix against a recognized launch form.</summary>
    /// <param name="arguments">The decoded native arguments.</param>
    /// <param name="prefixLength">The native prefix length.</param>
    /// <param name="application">The managed entry path.</param>
    /// <param name="processPath">The absolute executable path.</param>
    /// <returns>Whether the prefix can be replayed.</returns>
    private static bool IsCompatiblePrefix(string[] arguments, int prefixLength, string application, string processPath)
    {
        // Native AOT uses the executable as its entry path; an apphost normally
        // loads the matching DLL beside itself. Other custom hosts are ambiguous.
        return prefixLength == 1
            ? string.Equals(application, processPath, StringComparison.Ordinal) || string.Equals(application, $"{processPath}.dll", StringComparison.Ordinal) ||
              (string.Equals(application, arguments[0], StringComparison.Ordinal) && MatchesPath(application, processPath))
            : IsAbsolute(application) && IsDotNetLaunch(arguments, prefixLength, application, processPath);
    }

    /// <summary>Accepts known dotnet host command forms with stable replay operands.</summary>
    /// <param name="arguments">The proc command-line elements.</param>
    /// <param name="prefixLength">The number of elements before application arguments.</param>
    /// <param name="application">The managed entry assembly path.</param>
    /// <param name="processPath">The executable path.</param>
    /// <returns>Whether the host command can safely be replayed.</returns>
    private static bool IsDotNetLaunch(string[] arguments, int prefixLength, string application, string processPath)
    {
        if (prefixLength < DirectHostPrefixLength || !processPath.EndsWith("/dotnet", StringComparison.Ordinal) ||
            !application.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
            !MatchesPath(arguments[prefixLength - 1], application))
        {
            return false;
        }

        if (prefixLength == DirectHostPrefixLength)
        {
            return true;
        }

        if (!string.Equals(arguments[1], "exec", StringComparison.Ordinal))
        {
            return false;
        }

        for (var i = DirectHostPrefixLength; i < prefixLength - 1; i += OptionPairLength)
        {
            if (i + 1 >= prefixLength - 1 || !IsStableOption(arguments[i], arguments[i + 1]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks lexical evidence that an argument names an absolute path.</summary>
    /// <param name="operand">The original argument.</param>
    /// <param name="application">The runtime-reported absolute path.</param>
    /// <returns>Whether the argument is compatible with the absolute path.</returns>
    private static bool MatchesPath(string operand, string application)
    {
        if (string.Equals(operand, application, StringComparison.Ordinal))
        {
            return true;
        }

        // Lexical matching assumes the reported arguments are unchanged; it
        // cannot establish symlink identity or the original working directory.
        var relative = operand.AsSpan();
        if (relative.StartsWith("./", StringComparison.Ordinal))
        {
            relative = relative["./".Length..];
        }

        return IsCleanRelativePath(relative) && application.Length > relative.Length && application[^(relative.Length + 1)] == '/' &&
            application.AsSpan().EndsWith(relative, StringComparison.Ordinal);
    }

    /// <summary>Rejects relative operands with empty, traversal or ambiguous components.</summary>
    /// <param name="relative">The candidate relative operand.</param>
    /// <returns>Whether the operand has only ordinary path components.</returns>
    private static bool IsCleanRelativePath(ReadOnlySpan<char> relative)
    {
        if (relative.IsEmpty || relative[0] == '/' || relative[^1] == '/')
        {
            return false;
        }

        foreach (var component in relative.Split('/'))
        {
            var part = relative[component];
            if (part.IsEmpty || part.SequenceEqual(".") || part.SequenceEqual(".."))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks recognized host options and their stable operands.</summary>
    /// <param name="option">The host option.</param>
    /// <param name="value">Its operand.</param>
    /// <returns>Whether the option is safe to replay.</returns>
    private static bool IsStableOption(string option, string value) => !string.IsNullOrEmpty(value) && option switch
    {
        "--depsfile" or "--runtimeconfig" or "--additionalprobingpath" or "--additional-deps" => IsAbsolute(value),
        "--fx-version" or "--roll-forward" => true,
        _ => false,
    };

    /// <summary>Tests Linux absolute path syntax independently of the current host OS.</summary>
    /// <param name="path">The candidate path.</param>
    /// <returns>Whether the path is absolute and contains no NUL.</returns>
    private static bool IsAbsolute(string? path)
    {
        if (path is not { Length: > 1 } || path[0] != '/' || path.Contains('\0') || path.Length > MaximumCommandLineBytes)
        {
            return false;
        }

        try
        {
            return new UTF8Encoding(false, true).GetByteCount(path) <= MaximumCommandLineBytes;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }
}

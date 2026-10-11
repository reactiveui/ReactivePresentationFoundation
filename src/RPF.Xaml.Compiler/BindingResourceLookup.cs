// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>Shares lexical resource expressions across binding options without duplicating C# locals.</summary>
internal static class BindingResourceLookup
{
    /// <summary>Emits a binding and declares a lexical lookup only when its generated value uses resources.</summary>
    /// <param name="emitter">The page statement emitter.</param>
    /// <param name="scope">The binding's lexical resource scope.</param>
    /// <param name="fallback">The dictionary or target lookup containing a quoted-key placeholder.</param>
    /// <param name="emit">The binding emission operation.</param>
    /// <param name="useScene">Whether scene scopes take precedence over the fallback.</param>
    /// <returns>The binding expression or generated variable.</returns>
    internal static string Emit(XamlEmitter emitter, XamlElement scope, string fallback, Func<string, string> emit, bool useScene = true)
    {
        if (!useScene || emitter.SceneLookup(scope, "resourceKey") is not { } lookup)
        {
            return emit(fallback);
        }

        // XML cannot supply a NUL, and quoted user values escape control characters.
        // Only a lookup emitted through this format can request the local function.
        var marker = $"\0{Guid.NewGuid():N}\0";
        var start = emitter.Statements.Length;
        var binding = emit($"{marker}({{0}})");
        var length = emitter.Statements.Length - start;
        var statements = emitter.Statements.ToString(start, length);
        if (binding.Contains(marker, StringComparison.Ordinal) || statements.Contains(marker, StringComparison.Ordinal))
        {
            var function = emitter.NextVariable();
            _ = emitter.Statements.Replace(marker, function, start, length);
            binding = binding.Replace(marker, function, StringComparison.Ordinal);
            _ = emitter.Statements.AppendLine(CultureInfo.InvariantCulture, $"object {function}(object resourceKey) => ({lookup})!;");
        }

        return binding;
    }
}

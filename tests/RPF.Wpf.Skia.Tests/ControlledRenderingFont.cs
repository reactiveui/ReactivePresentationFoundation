// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Provides explicit self-authored faces for layout and pixel assertions.</summary>
internal sealed class ControlledRenderingFont : IDisposable
{
    /// <summary>The override for the requested variant.</summary>
    private readonly string _variable;

    /// <summary>The value to restore after rendering.</summary>
    private readonly string? _previous;

    /// <summary>Initializes a new instance of the <see cref="ControlledRenderingFont"/> class.</summary>
    /// <param name="boldItalic">Whether the face carries bold and italic traits.</param>
    internal ControlledRenderingFont(bool boldItalic = false)
    {
        const int BoldWeight = 700;
        const int RegularWeight = 400;
        var identity = $"Rendering{Guid.NewGuid():N}";
        var directory = Path.Combine(Path.GetTempPath(), identity);
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttf");
        File.WriteAllBytes(path, ControlledTrueTypeFont.CreateSystemFace(identity, boldItalic ? "Bold Italic" : "Regular", boldItalic ? BoldWeight : RegularWeight, boldItalic));
        FixtureFileLifetime.CreatedPaths.Add(path);
        Family = new($"{new Uri(path).AbsoluteUri}#{identity}");
        _variable = boldItalic ? "RPF_FONT_BOLD_ITALIC_PATH" : "RPF_FONT_PATH";
        _previous = Environment.GetEnvironmentVariable(_variable);
        Environment.SetEnvironmentVariable(_variable, path);
    }

    /// <summary>Gets the same file-backed face for the managed formatter and Skia.</summary>
    internal FontFamily Family { get; }

    /// <inheritdoc/>
    public void Dispose() => Environment.SetEnvironmentVariable(_variable, _previous);
}

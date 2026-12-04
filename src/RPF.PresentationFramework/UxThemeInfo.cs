// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/SystemParameters.cs.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace System.Windows;

/// <summary>Reads the name and the color of the visual style that Windows uses; on the other systems it gives the defaults of <see cref="SystemParameters"/>.</summary>
internal static class UxThemeInfo
{
    /// <summary>The name that WPF reports while no visual style is active.</summary>
    internal const string ClassicName = "Classic";

    /// <summary>The name that the other systems report, which makes the ribbon use its Aero look.</summary>
    internal const string DefaultName = "Aero";

    /// <summary>The color scheme that the other systems report.</summary>
    internal const string DefaultColor = "NormalColor";

    /// <summary>The age in milliseconds after which the style is read again, because no notification of a changed style reaches the framework here.</summary>
    private const long MaximumAge = 1000;

    /// <summary>The number of characters of each buffer, which is the longest path of Windows.</summary>
    private const int BufferLength = 260;

    /// <summary>Stores the last reading.</summary>
    private static volatile Reading? _last;

    /// <summary>Gets the name of the visual style: the file name of its style without the extension, <c>Classic</c> without a visual style, <c>Aero</c> away from Windows.</summary>
    internal static string Name => Read().Name;

    /// <summary>Gets the color scheme of the visual style, empty without a visual style, <c>NormalColor</c> away from Windows.</summary>
    internal static string Color => Read().Color;

    /// <summary>Extracts the file name without extension from the path that Windows reports.</summary>
    /// <param name="path">The path of the file of the style.</param>
    /// <returns>The name.</returns>
    internal static string NameFromPath(string path)
    {
        var separator = path.AsSpan().LastIndexOfAny('\\', '/');
        var file = separator < 0 ? path.AsSpan() : path.AsSpan(separator + 1);
        var dot = file.LastIndexOf('.');
        return (dot < 0 ? file : file[..dot]).ToString();
    }

    /// <summary>Gets the last reading, or reads Windows again when it is too old.</summary>
    /// <returns>The reading.</returns>
    private static Reading Read()
    {
        var now = Environment.TickCount64;
        if (_last is { } last && now - last.At < MaximumAge)
        {
            return last;
        }

        var reading = OperatingSystem.IsWindows() ? ReadWindows(now) : new Reading(now, DefaultName, DefaultColor);
        _last = reading;
        return reading;
    }

    /// <summary>Reads the visual style from Windows.</summary>
    /// <param name="now">The time of the reading.</param>
    /// <returns>The reading; the defaults when Windows does not answer.</returns>
    private static Reading ReadWindows(long now)
    {
        try
        {
            if (NativeMethods.IsThemeActive() == 0)
            {
                return new(now, ClassicName, string.Empty);
            }

            Span<ushort> file = stackalloc ushort[BufferLength];
            Span<ushort> color = stackalloc ushort[BufferLength];
            Span<ushort> size = stackalloc ushort[BufferLength];
            var result = NativeMethods.GetCurrentThemeName(
                ref MemoryMarshal.GetReference(file),
                BufferLength,
                ref MemoryMarshal.GetReference(color),
                BufferLength,
                ref MemoryMarshal.GetReference(size),
                BufferLength);
            return result < 0 ? new(now, DefaultName, DefaultColor) : new(now, NameFromPath(Text(file).ToString()), Text(color).ToString());
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return new(now, DefaultName, DefaultColor);
        }
    }

    /// <summary>Reads the text up to the terminator of a buffer.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The characters before the first zero.</returns>
    private static ReadOnlySpan<char> Text(Span<ushort> buffer)
    {
        var characters = MemoryMarshal.Cast<ushort, char>(buffer);
        var end = characters.IndexOf('\0');
        return end < 0 ? characters : characters[..end];
    }

    /// <summary>One reading of the visual style.</summary>
    /// <param name="At">The time of the reading, in milliseconds.</param>
    /// <param name="Name">The name of the style.</param>
    /// <param name="Color">The color scheme.</param>
    private sealed record Reading(long At, string Name, string Color);
}

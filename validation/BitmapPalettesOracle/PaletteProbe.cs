// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BitmapPalettesOracle;

/// <summary>Captures genuine WPF palette colors and object contracts without changing product code.</summary>
internal static class PaletteProbe
{
    /// <summary>Creates each palette on an STA thread and observes its behavior from other threads.</summary>
    /// <returns>The deterministic palette and behavior snapshot.</returns>
    internal static async Task<JsonObject> CaptureAsync()
    {
        var properties = typeof(BitmapPalettes).GetProperties(BindingFlags.Public | BindingFlags.Static);
        Array.Sort(properties, static (left, right) => StringComparer.Ordinal.Compare(left.Name, right.Name));
        var owner = await OnThreadAsync(properties, ApartmentState.STA);
        var palettes = owner.Value;
        var entries = new JsonArray();
        for (var index = 0; index < properties.Length; index++)
        {
            entries.Add(CaptureEntry(properties[index], palettes[index], owner, index));
        }

        var other = await OnThreadAsync(properties, ApartmentState.MTA);
        for (var index = 0; index < palettes.Length; index++)
        {
            var entry = entries[index]!.AsObject();
            entry["otherThreadPaletteIdentity"] = ReferenceEquals(palettes[index], other.Value[index]);
            entry["otherThreadCheckAccess"] = other.Access[index];
            entry["otherThreadColorsReadable"] = other.Readable[index];
        }

        var presentationCore = typeof(BitmapPalettes).Assembly;
        return new()
        {
            ["runtimeVersion"] = Environment.Version.ToString(),
            ["presentationCoreLocation"] = presentationCore.Location,
            ["presentationCoreProductVersion"] = FileVersionInfo.GetVersionInfo(presentationCore.Location).ProductVersion,
            ["paletteBaseType"] = typeof(BitmapPalette).BaseType!.FullName,
            ["propertyCount"] = properties.Length,
            ["aliases"] = CaptureAliases(properties, palettes),
            [nameof(palettes)] = entries,
        };
    }

    /// <summary>Records a palette's colors, cache identity, mutation behavior, and dispatcher.</summary>
    /// <param name="property">The static palette property.</param>
    /// <param name="palette">The first value obtained from that property.</param>
    /// <param name="owner">The owner thread observations.</param>
    /// <param name="index">The palette index.</param>
    /// <returns>The palette snapshot.</returns>
    private static JsonObject CaptureEntry(PropertyInfo property, BitmapPalette palette, ThreadCapture owner, int index)
    {
        var colors = palette.Colors;
        var colorEntries = new JsonArray();
        foreach (var color in colors)
        {
            colorEntries.Add(string.Create(CultureInfo.InvariantCulture, $"{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}"));
        }

        return new()
        {
            ["name"] = property.Name,
            ["count"] = colors.Count,
            [nameof(colors)] = colorEntries,
            ["repeatedPaletteIdentity"] = ReferenceEquals(palette, property.GetValue(null)),
            ["repeatedColorsIdentity"] = ReferenceEquals(colors, palette.Colors),
            ["dispatcherIsNull"] = palette.Dispatcher is null,
            ["ownerDispatcherIdentity"] = ReferenceEquals(owner.Dispatcher, palette.Dispatcher),
            ["ownerCheckAccess"] = owner.Access[index],
            ["crossThreadCheckAccess"] = palette.CheckAccess(),
            ["crossThreadVerifyAccess"] = Observe(palette.VerifyAccess),
            ["colorsType"] = colors.GetType().FullName,
            ["genericIsReadOnly"] = colors.IsReadOnly,
            ["nonGenericIsReadOnly"] = colors is IList list && list.IsReadOnly,
            ["nonGenericIsFixedSize"] = colors is IList fixedList && fixedList.IsFixedSize,
            ["indexSet"] = Observe(() => colors[0] = colors[0]),
            ["add"] = Observe(() => colors.Add(Colors.Red)),
            ["insert"] = Observe(() => colors.Insert(0, Colors.Red)),
            ["remove"] = Observe(() => colors.Remove(Colors.Red)),
            ["removeAt"] = Observe(() => colors.RemoveAt(0)),
            ["clear"] = Observe(colors.Clear),
        };
    }

    /// <summary>Finds all identity aliases among the static palette properties.</summary>
    /// <param name="properties">The sorted properties.</param>
    /// <param name="palettes">The corresponding palette instances.</param>
    /// <returns>The identity alias pairs.</returns>
    private static JsonArray CaptureAliases(PropertyInfo[] properties, BitmapPalette[] palettes)
    {
        var aliases = new JsonArray();
        for (var first = 0; first < palettes.Length; first++)
        {
            for (var second = first + 1; second < palettes.Length; second++)
            {
                if (ReferenceEquals(palettes[first], palettes[second]))
                {
                    aliases.Add($"{properties[first].Name}={properties[second].Name}");
                }
            }
        }

        return aliases;
    }

    /// <summary>Records an operation's exact exception type or successful return.</summary>
    /// <param name="operation">The operation to observe.</param>
    /// <returns>The exception's full name, or success.</returns>
    private static string Observe(Action operation)
    {
        try
        {
            operation();
            return "success";
        }
        catch (Exception exception)
        {
            return exception.GetType().FullName!;
        }
    }

    /// <summary>Reads all palette properties on a dedicated thread with the specified apartment.</summary>
    /// <param name="properties">The properties to read.</param>
    /// <param name="apartment">The thread's apartment.</param>
    /// <returns>The observations made on the worker thread.</returns>
    private static Task<ThreadCapture> OnThreadAsync(PropertyInfo[] properties, ApartmentState apartment)
    {
        var completion = new TaskCompletionSource<ThreadCapture>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var palettes = new BitmapPalette[properties.Length];
                var access = new bool[properties.Length];
                var readable = new string[properties.Length];
                for (var index = 0; index < properties.Length; index++)
                {
                    var palette = (BitmapPalette)properties[index].GetValue(null)!;
                    palettes[index] = palette;
                    access[index] = palette.CheckAccess();
                    readable[index] = Observe(() => _ = palette.Colors.Count);
                }

                completion.SetResult(new(palettes, dispatcher, access, readable));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(apartment);
        thread.Start();
        return completion.Task;
    }

    /// <summary>Holds the values and thread-specific observations from one dedicated thread.</summary>
    /// <param name="Value">The palette instances.</param>
    /// <param name="Dispatcher">The worker dispatcher.</param>
    /// <param name="Access">The access check results.</param>
    /// <param name="Readable">The color read results.</param>
    private sealed record ThreadCapture(BitmapPalette[] Value, Dispatcher Dispatcher, bool[] Access, string[] Readable);
}

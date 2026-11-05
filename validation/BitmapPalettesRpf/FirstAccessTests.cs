// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BitmapPalettesRpf;

/// <summary>Checks first-access dispatcher ownership in a dedicated test executable with untouched static caches.</summary>
public sealed class FirstAccessTests
{
    /// <summary>The public property count after excluding the two web palette aliases.</summary>
    private const int IndependentPaletteCount = 22;

    /// <summary>Bounds a worker observation if a regression blocks palette access.</summary>
    private const int WorkerTimeoutSeconds = 30;

    /// <summary>Initializes each independent palette on a different thread, then reads it from a second thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryIndependentCacheBelongsToItsOwnFirstCallerAndAliasesShareThatOwner()
    {
        // This executable deliberately contains one test: no other test can populate a palette cache first.
        var independentProperties = GetIndependentProperties();
        await Assert.That(independentProperties.Count).IsEqualTo(IndependentPaletteCount);
        var owners = new List<OwnerCapture>();
        foreach (var property in independentProperties)
        {
            var owner = await OnThreadAsync(() =>
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var palette = (BitmapPalette)property.GetValue(null)!;
                palette.VerifyAccess();
                return new OwnerCapture(palette, dispatcher, palette.CheckAccess(), CopyColors(palette.Colors));
            });
            await Assert.That(owner.Access).IsTrue().Because(property.Name);
            await Assert.That(ReferenceEquals(owner.Palette.Dispatcher, owner.Dispatcher)).IsTrue().Because(property.Name);
            foreach (var previous in owners)
            {
                await Assert.That(ReferenceEquals(owner.Palette, previous.Palette)).IsFalse().Because(property.Name);
                await Assert.That(ReferenceEquals(owner.Dispatcher, previous.Dispatcher)).IsFalse().Because(property.Name);
            }

            var foreign = await OnThreadAsync(() =>
            {
                var palette = (BitmapPalette)property.GetValue(null)!;
                Type? verifyAccessException = null;
                try
                {
                    palette.VerifyAccess();
                }
                catch (InvalidOperationException exception)
                {
                    verifyAccessException = exception.GetType();
                }

                return new ForeignCapture(palette, palette.CheckAccess(), verifyAccessException, CopyColors(palette.Colors));
            });
            await Assert.That(ReferenceEquals(foreign.Palette, owner.Palette)).IsTrue().Because(property.Name);
            await Assert.That(foreign.Access).IsFalse().Because(property.Name);
            await Assert.That(foreign.VerifyAccessException).IsEqualTo(typeof(InvalidOperationException)).Because(property.Name);
            await Assert.That(foreign.Colors.AsSpan().SequenceEqual(owner.Colors)).IsTrue().Because(property.Name);
            owners.Add(owner);
        }

        var aliases = await OnThreadAsync(static () => new[]
        {
            BitmapPalettes.Halftone216,
            BitmapPalettes.WebPalette,
            BitmapPalettes.Halftone216Transparent,
            BitmapPalettes.WebPaletteTransparent,
        });
        await Assert.That(ReferenceEquals(aliases[0], aliases[1])).IsTrue();
        await Assert.That(ReferenceEquals(aliases[2], aliases[3])).IsTrue();
        await Assert.That(ReferenceEquals(aliases[0], aliases[2])).IsFalse();
        await Assert.That(ReferenceEquals(aliases[0], owners[0].Palette)).IsTrue();
        await Assert.That(ReferenceEquals(aliases[2], owners[1].Palette)).IsTrue();
        await Assert.That(ReferenceEquals(aliases[0].Dispatcher, owners[0].Dispatcher)).IsTrue();
        await Assert.That(ReferenceEquals(aliases[2].Dispatcher, owners[1].Dispatcher)).IsTrue();
    }

    /// <summary>Lists independent caches with web properties first, so the later halftone getter must reuse its alias's owner.</summary>
    /// <returns>The 22 properties that initialize distinct palette instances.</returns>
    private static List<PropertyInfo> GetIndependentProperties()
    {
        var properties = typeof(BitmapPalettes).GetProperties(BindingFlags.Public | BindingFlags.Static);
        Array.Sort(properties, static (left, right) =>
        {
            var webOrder = right.Name.StartsWith("WebPalette", StringComparison.Ordinal).CompareTo(left.Name.StartsWith("WebPalette", StringComparison.Ordinal));
            return webOrder == 0 ? StringComparer.Ordinal.Compare(left.Name, right.Name) : webOrder;
        });
        var independentProperties = new List<PropertyInfo>();
        foreach (var property in properties)
        {
            if (property.Name is not nameof(BitmapPalettes.Halftone216) and not nameof(BitmapPalettes.Halftone216Transparent))
            {
                independentProperties.Add(property);
            }
        }

        return independentProperties;
    }

    /// <summary>Runs an observation on a new physical thread, without requiring an operating-system-specific apartment.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="operation">The observation to make.</param>
    /// <returns>The completed observation or an unexpected worker failure.</returns>
    private static async Task<T> OnThreadAsync<T>(Func<T> operation)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(operation());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
    }

    /// <summary>Copies every collection entry through its supported read-only interface.</summary>
    /// <param name="colors">The immutable collection to read.</param>
    /// <returns>A complete independent copy of the collection.</returns>
    private static Color[] CopyColors(IList<Color> colors)
    {
        var copy = new Color[colors.Count];
        colors.CopyTo(copy, 0);
        return copy;
    }

    /// <summary>Stores the palette and access observations made by its first caller.</summary>
    /// <param name="Palette">The newly initialized palette.</param>
    /// <param name="Dispatcher">The first caller's dispatcher.</param>
    /// <param name="Access">Whether the first caller owns the palette.</param>
    /// <param name="Colors">Every color read by the first caller.</param>
    private sealed record OwnerCapture(BitmapPalette Palette, Dispatcher Dispatcher, bool Access, Color[] Colors);

    /// <summary>Stores observations made by a later foreign caller.</summary>
    /// <param name="Palette">The cached palette.</param>
    /// <param name="Access">Whether the foreign caller owns the palette.</param>
    /// <param name="VerifyAccessException">The exact exception type reported by access verification.</param>
    /// <param name="Colors">Every color read by the foreign caller.</param>
    private sealed record ForeignCapture(BitmapPalette Palette, bool Access, Type? VerifyAccessException, Color[] Colors);
}

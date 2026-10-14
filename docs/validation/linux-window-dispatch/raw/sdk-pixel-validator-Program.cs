// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using SkiaSharp;

internal static class Program
{
    private const int ChannelTolerance = 3;
    private const double WidthTolerancePixels = 2;

    private static int Main(string[] args)
    {
        JsonObject report = new() { ["status"] = "Failed", ["images"] = new JsonArray() };
        string? output = null;
        try
        {
            Require(args.Length == 2, "Supply INPUT.json and a fresh OUTPUT.json.");
            var inputPath = Path.GetFullPath(args[0]);
            output = Path.GetFullPath(args[1]);
            Require(!File.Exists(output) && !Directory.Exists(output), "Pixel report output must be fresh.");
            var inputBytes = File.ReadAllBytes(inputPath);
            var input = JsonNode.Parse(inputBytes)?.AsObject() ?? throw new InvalidDataException("Input must be an object.");
            var frozenRoot = Absolute(input, "frozenRuntimeRoot");
            var sourceGuards = input["sourceGuards"]?.AsArray() ?? throw new InvalidDataException("Supply tool, consumer, package/compiler and actual runtime source guards.");
            Require(sourceGuards.Count > 0, "Source guards must not be empty.");
            report["sourceGuardsBefore"] = VerifyGuards(sourceGuards);
            var frozenManagedPath = Path.Combine(frozenRoot, "SkiaSharp.dll");
            var frozenNativePath = input["skiaNativePath"] is null ? Path.Combine(frozenRoot, "libSkiaSharp.so") : Absolute(input, "skiaNativePath");
            Require(Hash(File.ReadAllBytes(frozenManagedPath)) == RequiredHash(input, "skiaSharpSha256"), "Frozen runtime SkiaSharp managed identity differs.");
            Require(Hash(File.ReadAllBytes(frozenNativePath)) == RequiredHash(input, "skiaNativeSha256"), "Frozen runtime Skia native identity differs.");
            report["frozenManagedRuntime"] = Guard(frozenManagedPath, File.ReadAllBytes(frozenManagedPath));
            report["frozenNativeRuntime"] = Guard(frozenNativePath, File.ReadAllBytes(frozenNativePath));
            var deviceScale = Number(input, "deviceScale");
            Require(deviceScale > 0 && deviceScale <= 8, "Declare the independently observed native device scale.");
            var managedPath = typeof(SKBitmap).Assembly.Location;
            Require(Hash(File.ReadAllBytes(managedPath)) == RequiredHash(input, "skiaSharpSha256"), "Loaded SkiaSharp managed module differs from the actual packaged runtime guard.");
            report["input"] = Guard(inputPath, inputBytes);
            report["validator"] = Guard(typeof(Program).Assembly.Location, File.ReadAllBytes(typeof(Program).Assembly.Location));
            report["skiaSharp"] = Guard(managedPath, File.ReadAllBytes(managedPath));
            report["limits"] = "Read-only controlled client PNG validation against independently captured public ready state. Tests indicator width, color, contiguous row occupancy and bounds; no fixed continuous segment position, movement/FPS proof, WPF pixel parity, image editing or phase attribution for historical rapid-transition captures.";
            var images = input["images"]?.AsArray() ?? throw new InvalidDataException("Supply three controlled image/ready pairs.");
            Require(images.Count == 3, "Require exactly three controlled phase images.");
            var phases = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in images)
            {
                var image = node?.AsObject() ?? throw new InvalidDataException("Image definition must be an object.");
                var phase = image["phase"]!.GetValue<string>();
                Require(phase is "initial-continuous" or "determinate" or "resumed-continuous", "Unknown controlled phase.");
                Require(phases.Add(phase), "Duplicate controlled phase.");
                var pngPath = Absolute(image, "png");
                var readyPath = Absolute(image, "ready");
                var pngBytes = File.ReadAllBytes(pngPath);
                var readyBytes = File.ReadAllBytes(readyPath);
                var rowReport = new JsonObject
                {
                    ["phase"] = phase,
                    ["pngBefore"] = Guard(pngPath, pngBytes),
                    ["readyBefore"] = Guard(readyPath, readyBytes),
                    ["status"] = "Failed",
                };
                ((JsonArray)report["images"]!).Add((JsonNode)rowReport);
                try
                {
                Require(Hash(pngBytes) == RequiredHash(image, "pngSha256"), "Controlled PNG identity differs: " + phase);
                Require(Hash(readyBytes) == RequiredHash(image, "readySha256"), "Controlled ready identity differs: " + phase);
                Require(pngBytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }), "Input is not a PNG.");
                var ready = JsonNode.Parse(readyBytes)?.AsObject() ?? throw new InvalidDataException("Ready must be an object.");
                Require(ready["phase"]!.GetValue<string>() == phase, "Ready phase differs from the explicit controlled image phase.");
                var observation = ready["observation"]!.AsObject();
                using var bitmap = SKBitmap.Decode(pngBytes) ?? throw new InvalidDataException("Actual packaged Skia could not decode the PNG.");
                report["skiaNative"] = NativeGuard(RequiredHash(input, "skiaNativeSha256"));
                var client = observation["windowClientBounds"]!.AsObject();
                Require(Number(client, "x") == 0 && Number(client, "y") == 0, "Require a window client coordinate origin.");
                var clientWidth = Number(client, "width");
                var clientHeight = Number(client, "height");
                Require(clientWidth > 0 && clientHeight > 0 && bitmap.Width > 0 && bitmap.Height > 0, "Invalid actual client/PNG dimensions.");
                Require(Math.Abs(bitmap.Width - clientWidth * deviceScale) < 0.001 && Math.Abs(bitmap.Height - clientHeight * deviceScale) < 0.001,
                    "Wrong-size PNG: dimensions differ from actual Window.RenderSize at the independently declared native device scale.");
                var scaleX = deviceScale;
                var scaleY = deviceScale;
                rowReport["pngWidth"] = bitmap.Width;
                rowReport["pngHeight"] = bitmap.Height;
                rowReport["scaleX"] = scaleX;
                rowReport["scaleY"] = scaleY;
                var feedbackScan = new JsonObject();
                var fixedScan = new JsonObject();
                rowReport["feedback"] = feedbackScan;
                rowReport["fixedDeterminate"] = fixedScan;
                var feedbackPassed = TryScan(bitmap, observation["feedbackControl"]!.AsObject(), phase != "determinate", scaleX, scaleY, feedbackScan);
                var fixedPassed = TryScan(bitmap, observation["fixedDeterminateControl"]!.AsObject(), false, scaleX, scaleY, fixedScan);
                var outsideSupport = CountOutsideSupportBounds(bitmap, observation["feedbackControl"]!.AsObject(), observation["fixedDeterminateControl"]!.AsObject(), deviceScale);
                rowReport["foregroundPixelsOutsideBothInteriorBounds"] = outsideSupport;
                Require(feedbackPassed && fixedPassed && outsideSupport == 0, "A public progress pixel contract failed or foreground escaped both actual track interiors.");
                var pngAfter = File.ReadAllBytes(pngPath);
                var readyAfter = File.ReadAllBytes(readyPath);
                Require(pngAfter.AsSpan().SequenceEqual(pngBytes) && readyAfter.AsSpan().SequenceEqual(readyBytes), "PNG or ready bytes changed during read-only pixel validation.");
                rowReport["pngAfter"] = Guard(pngPath, pngAfter);
                rowReport["readyAfter"] = Guard(readyPath, readyAfter);
                rowReport["status"] = "Passed";
                }
                catch (Exception error)
                {
                    rowReport["failure"] = error.ToString();
                }
                finally
                {
                    rowReport["pngAfter"] = Guard(pngPath, File.ReadAllBytes(pngPath));
                    rowReport["readyAfter"] = Guard(readyPath, File.ReadAllBytes(readyPath));
                }
            }

            Require(File.ReadAllBytes(inputPath).AsSpan().SequenceEqual(inputBytes), "Input JSON changed during validation.");
            report["inputAfter"] = Guard(inputPath, inputBytes);
            report["sourceGuardsAfter"] = VerifyGuards(sourceGuards);
            Require(Hash(File.ReadAllBytes(frozenManagedPath)) == RequiredHash(input, "skiaSharpSha256") && Hash(File.ReadAllBytes(frozenNativePath)) == RequiredHash(input, "skiaNativeSha256"), "Frozen runtime changed during validation.");
            Require(((JsonArray)report["images"]!).All(node => node!["status"]!.GetValue<string>() == "Passed"), "One or more controlled phase pixel checks failed; inspect all per-phase measurements.");
            report["status"] = "ControlledSDKProgressPixelsPassed";
        }
        catch (Exception error)
        {
            report["failure"] = error.ToString();
        }

        var json = report.ToJsonString();
        if (output is not null && !File.Exists(output) && !Directory.Exists(output))
        {
            using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var writer = new StreamWriter(stream);
            writer.WriteLine(json);
        }

        Console.WriteLine(json);
        return report["status"]!.GetValue<string>() == "ControlledSDKProgressPixelsPassed" ? 0 : 1;
    }

    private static bool TryScan(SKBitmap bitmap, JsonObject control, bool expectedContinuous, double scaleX, double scaleY, JsonObject result)
    {
        try
        {
            Scan(bitmap, control, expectedContinuous, scaleX, scaleY, result);
            result["status"] = "Passed";
            return true;
        }
        catch (Exception error)
        {
            result["status"] = "Failed";
            result["failure"] = error.ToString();
            return false;
        }
    }

    private static void Scan(SKBitmap bitmap, JsonObject control, bool expectedContinuous, double scaleX, double scaleY, JsonObject result)
    {
        result["publicState"] = control.DeepClone();
        Require(control["isIndeterminate"]!.GetValue<bool>() == expectedContinuous, "Actual public mode differs from the controlled phase.");
        Require(control["orientation"]!.GetValue<string>() == "Horizontal" && !control["hasCustomTemplate"]!.GetValue<bool>(), "Pixel contract requires the actual horizontal default sample track.");
        var rect = control["clientRect"]!.AsObject();
        Require(rect["connectedToWindow"]!.GetValue<bool>() && rect["hasPositiveArrangedSize"]!.GetValue<bool>(), "Actual public track is not arranged in its native window.");
        var x = Number(rect, "x");
        var y = Number(rect, "y");
        var width = Number(rect, "width");
        var height = Number(rect, "height");
        var inset = Number(control, "borderInsetLogical");
        Require(inset == 1 && width > 2 * inset && height > 2 * inset, "Actual default track interior is invalid.");
        var foreground = Color(control["foreground"]?.AsObject() ?? throw new InvalidDataException("Actual public foreground must be solid."));
        var background = Color(control["background"]?.AsObject() ?? throw new InvalidDataException("Actual public background must be solid."));
        Require(foreground != background, "Actual public foreground/background colors are indistinguishable.");
        var minimum = Number(control, "minimum");
        var maximum = Number(control, "maximum");
        var value = Number(control, "value");
        Require(maximum > minimum && value >= minimum && value <= maximum, "Actual public range is invalid.");
        var fraction = expectedContinuous ? 0.25 : (value - minimum) / (maximum - minimum);
        Require(expectedContinuous || Math.Abs(fraction - 0.75) < 0.000000001, "Controlled determinate sample must represent its actual 75 percent value.");
        var left = (x + inset) * scaleX;
        var right = (x + width - inset) * scaleX;
        var row = checked((int)Math.Floor((y + height / 2) * scaleY));
        Require(x >= 0 && y >= 0 && (x + width) * scaleX <= bitmap.Width + 0.001 && (y + height) * scaleY <= bitmap.Height + 0.001 && row >= 0 && row < bitmap.Height, "Actual track client rectangle falls outside the PNG.");
        var start = checked((int)Math.Ceiling(left - 0.5));
        var end = checked((int)Math.Ceiling(right - 0.5));
        Require(start >= 0 && end <= bitmap.Width && end > start, "Actual mid-track scan bounds are invalid.");
        double coverage = 0;
        var greenPixels = 0;
        var backgroundPixels = 0;
        var transitionPixels = 0;
        var first = -1;
        var last = -1;
        var runs = 0;
        var previousActive = false;
        for (var column = start; column < end; column++)
        {
            var pixel = bitmap.GetPixel(column, row);
            double weight;
            if (Near(pixel, foreground))
            {
                greenPixels++;
                weight = 1;
            }
            else if (Near(pixel, background))
            {
                backgroundPixels++;
                weight = 0;
            }
            else
            {
                weight = BlendCoverage(pixel, foreground, background);
                transitionPixels++;
            }

            coverage += weight;
            var active = weight > 0;
            if (active)
            {
                first = first < 0 ? column : first;
                last = column;
                if (!previousActive)
                {
                    runs++;
                }
            }

            previousActive = active;
        }

        var outsideGreen = 0;
        for (var column = 0; column < bitmap.Width; column++)
        {
            var center = column + 0.5;
            if ((center < x * scaleX || center >= (x + width) * scaleX) && Near(bitmap.GetPixel(column, row), foreground))
            {
                outsideGreen++;
            }
        }

        var expectedWidth = (width - 2 * inset) * scaleX * fraction;
        var measurements = new JsonObject
        {
            ["row"] = row,
            ["interiorStartColumn"] = start,
            ["interiorEndColumnExclusive"] = end,
            ["foregroundPixelsWithinThreeChannelLevels"] = greenPixels,
            ["backgroundPixelsWithinThreeChannelLevels"] = backgroundPixels,
            ["rgbaChannelTolerance"] = ChannelTolerance,
            ["antialiasTransitionPixels"] = transitionPixels,
            ["foregroundRuns"] = runs,
            ["firstForegroundColumn"] = first,
            ["lastForegroundColumn"] = last,
            ["foregroundCoverageWidthPixels"] = coverage,
            ["expectedWidthPixels"] = expectedWidth,
            ["absoluteWidthErrorPixels"] = Math.Abs(coverage - expectedWidth),
            ["widthToleranceDevicePixels"] = WidthTolerancePixels,
            ["outsideTrackForegroundPixels"] = outsideGreen,
            ["continuousPositionConstrained"] = false,
        };
        foreach (var measurement in measurements)
        {
            result[measurement.Key] = measurement.Value?.DeepClone();
        }

        Require(greenPixels > 0 && backgroundPixels > 0 && runs == 1 && transitionPixels <= 2 && outsideGreen == 0, "Missing, extra, fragmented, wrong-color or out-of-track indicator pixels.");
        Require(Math.Abs(greenPixels - expectedWidth) <= WidthTolerancePixels && Math.Abs(coverage - expectedWidth) <= WidthTolerancePixels, "Actual colored indicator width differs from its public mode/range contract by more than two device pixels.");
        Require(expectedContinuous || Math.Abs(first + 0.5 - left) <= 1.5, "Actual determinate indicator is not anchored at the track's left inset.");
    }

    private static SKColor Color(JsonObject color)
    {
        Require(color["a"]!.GetValue<int>() == 255 && Number(color, "opacity") == 1, "Pixel contract requires actual opaque sample brushes.");
        return new(checked((byte)color["r"]!.GetValue<int>()), checked((byte)color["g"]!.GetValue<int>()), checked((byte)color["b"]!.GetValue<int>()), 255);
    }

    private static int CountOutsideSupportBounds(SKBitmap bitmap, JsonObject feedback, JsonObject fixedDeterminate, double scale)
    {
        var firstColor = Color(feedback["foreground"]!.AsObject());
        var secondColor = Color(fixedDeterminate["foreground"]!.AsObject());
        var firstBounds = feedback["clientRect"]!.AsObject();
        var secondBounds = fixedDeterminate["clientRect"]!.AsObject();
        var outside = 0;
        for (var row = 0; row < bitmap.Height; row++)
        {
            for (var column = 0; column < bitmap.Width; column++)
            {
                var pixel = bitmap.GetPixel(column, row);
                if ((Near(pixel, firstColor) || Near(pixel, secondColor)) &&
                    !InsideInterior(column, row, firstBounds, scale) && !InsideInterior(column, row, secondBounds, scale))
                {
                    outside++;
                }
            }
        }

        return outside;
    }

    private static bool InsideInterior(int column, int row, JsonObject bounds, double scale)
    {
        var x = column + 0.5;
        var y = row + 0.5;
        return x >= (Number(bounds, "x") + 1) * scale && x < (Number(bounds, "x") + Number(bounds, "width") - 1) * scale &&
            y >= (Number(bounds, "y") + 1) * scale && y < (Number(bounds, "y") + Number(bounds, "height") - 1) * scale;
    }

    private static JsonArray VerifyGuards(JsonArray guards)
    {
        var result = new JsonArray();
        foreach (var node in guards)
        {
            var guard = node?.AsObject() ?? throw new InvalidDataException("Source guard must be an object.");
            var path = Absolute(guard, "path");
            var bytes = File.ReadAllBytes(path);
            Require(Hash(bytes) == RequiredHash(guard, "sha256"), "Guarded tool/source/package/runtime bytes changed: " + path);
            result.Add((JsonNode)Guard(path, bytes));
        }

        return result;
    }

    private static bool Near(SKColor actual, SKColor expected) => Math.Abs(actual.Red - expected.Red) <= ChannelTolerance &&
        Math.Abs(actual.Green - expected.Green) <= ChannelTolerance && Math.Abs(actual.Blue - expected.Blue) <= ChannelTolerance &&
        Math.Abs(actual.Alpha - expected.Alpha) <= ChannelTolerance;

    private static double BlendCoverage(SKColor actual, SKColor foreground, SKColor background)
    {
        var differences = new[] { foreground.Red - background.Red, foreground.Green - background.Green, foreground.Blue - background.Blue };
        var channels = new[] { actual.Red - background.Red, actual.Green - background.Green, actual.Blue - background.Blue };
        var index = Array.IndexOf(differences, differences.MaxBy(difference => Math.Abs(difference)));
        Require(differences[index] != 0 && actual.Alpha >= 255 - ChannelTolerance, "Unexpected mid-track pixel alpha/color.");
        var coverage = (double)channels[index] / differences[index];
        Require(coverage is > 0 and < 1, "Unexpected mid-track pixel is not a foreground/background edge blend.");
        for (var channel = 0; channel < 3; channel++)
        {
            Require(Math.Abs(channels[channel] - coverage * differences[channel]) <= ChannelTolerance, "Wrong-color pixel inside the track.");
        }

        return coverage;
    }

    private static JsonObject NativeGuard(string expected)
    {
        using var process = Process.GetCurrentProcess();
        var paths = process.Modules.Cast<ProcessModule>().Select(module => module.FileName).Where(path => Path.GetFileName(path) == "libSkiaSharp.so").Distinct(StringComparer.Ordinal).ToArray();
        Require(paths.Length == 1, "Require one actually mapped packaged Linux Skia native module.");
        var bytes = File.ReadAllBytes(paths[0]);
        Require(Hash(bytes) == expected, "Actually mapped Skia native module differs from the packaged runtime guard.");
        return Guard(paths[0], bytes);
    }

    private static JsonObject Guard(string path, byte[] bytes) => new() { ["path"] = path, ["bytes"] = bytes.Length, ["sha256"] = Hash(bytes) };

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static string RequiredHash(JsonObject input, string property)
    {
        var hash = input[property]!.GetValue<string>();
        Require(hash.Length == 64 && hash.All(char.IsAsciiHexDigit), "Invalid exact SHA256 guard: " + property);
        return hash.ToLowerInvariant();
    }

    private static string Absolute(JsonObject input, string property)
    {
        var path = input[property]!.GetValue<string>();
        Require(Path.IsPathFullyQualified(path), "Image/ready paths must be absolute.");
        return path;
    }

    private static double Number(JsonObject input, string property)
    {
        var value = input[property]!.GetValue<double>();
        Require(double.IsFinite(value), "Nonfinite public geometry/range value.");
        return value;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }
}

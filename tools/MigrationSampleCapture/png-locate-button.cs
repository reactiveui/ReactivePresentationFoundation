// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#:property TargetFramework=net10.0-windows
#:property UseWindowsForms=true
#:property PublishAot=false

using System.Drawing;
using System.Drawing.Imaging;

string? png = null;

string? cropOut = null;

var output = Console.Out;

var error = Console.Error;

for (var i = 0; i < args.Length; i++)
{
    if (string.Equals(args[i], "-Png", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        i++;
        png = args[i];
    }
    else if (string.Equals(args[i], "-CropOut", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        i++;
        cropOut = args[i];
    }
    else
    {
        error.WriteLine($"Unknown or incomplete argument: {args[i]}");
        return 1;
    }
}

if (string.IsNullOrEmpty(png))
{
    error.WriteLine("Usage: dotnet run png-locate-button.cs -- -Png <path> [-CropOut <path>]");
    return 1;
}

using var bitmap = new Bitmap(Path.GetFullPath(png));

var minX = int.MaxValue;

var minY = int.MaxValue;

var maxX = -1;

var maxY = -1;

long buttonX = 0;

long buttonY = 0;

var buttonPixels = 0;

var surfacePixels = 0;

const int buttonRed = 190;

const int buttonGreen = 90;

const int buttonBlue = 160;

const int buttonTolerance = 12;

const int surfaceRed = 31;

const int surfaceGreen = 42;

const int surfaceBlue = 54;

const int surfaceTolerance = 6;

for (var y = 0; y < bitmap.Height; y++)
{
    for (var x = 0; x < bitmap.Width; x++)
    {
        var color = bitmap.GetPixel(x, y);
        if (Near(color, buttonRed, buttonGreen, buttonBlue, buttonTolerance))
        {
            buttonX += x;
            buttonY += y;
            buttonPixels++;
        }

        if (Near(color, surfaceRed, surfaceGreen, surfaceBlue, surfaceTolerance))
        {
            surfacePixels++;
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x);
            maxY = Math.Max(maxY, y);
        }
    }
}

output.WriteLine($"SIZE={bitmap.Width}x{bitmap.Height}");

output.WriteLine(buttonPixels > 0
    ? $"BUTTON_CENTER={(int)Math.Round((double)buttonX / buttonPixels)},{(int)Math.Round((double)buttonY / buttonPixels)} pixels={buttonPixels}"
    : "BUTTON_CENTER=none");

output.WriteLine(surfacePixels > 0 ? $"SURFACE_BBOX={minX},{minY},{maxX},{maxY}" : "SURFACE_BBOX=none");

if (!string.IsNullOrEmpty(cropOut) && surfacePixels > 0)
{
    const int margin = 8;
    var x = Math.Max(0, minX - margin);
    var y = Math.Max(0, minY - margin);
    var width = Math.Min(bitmap.Width - x, maxX - minX + 1 + margin + margin);
    var height = Math.Min(bitmap.Height - y, maxY - minY + 1 + margin + margin);
    using var crop = bitmap.Clone(new(x, y, width, height), bitmap.PixelFormat);
    crop.Save(cropOut, ImageFormat.Png);
    output.WriteLine($"CROPPED={cropOut} size={width}x{height}");
}

return 0;

static bool Near(Color color, int red, int green, int blue, int tolerance) =>
    Math.Abs(color.R - red) <= tolerance &&
    Math.Abs(color.G - green) <= tolerance &&
    Math.Abs(color.B - blue) <= tolerance;

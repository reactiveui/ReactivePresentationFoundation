// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#:property TargetFramework=net10.0

using System.Resources;
using System.Runtime.CompilerServices;

namespace RPF.Tools;

/// <summary>Regenerates the bitmap oracle's stream-valued application resources.</summary>
internal static class GenerateApplicationBitmapResources
{
    /// <summary>Writes the resources, optionally to a specified output file.</summary>
    /// <param name="args">An optional output file path.</param>
    /// <returns>Zero on success.</returns>
    internal static int Main(string[] args)
    {
        if (args.Length > 1)
        {
            throw new ArgumentException("Usage: dotnet run tools/GenerateApplicationBitmapResources.cs -- [output-file]", nameof(args));
        }

        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(SourcePath())!, ".."));
        var directory = Path.Combine(root, "validation", "BitmapSourcePixelOracle");
        var output = args.Length == 0 ? Path.Combine(directory, "ApplicationBitmap.g.resources") : args[0];
        var profile = Path.Combine(root, "validation", "IccMatrixProfile", "Genuine", "sRGB-v2-nano.icc");
        var image = Convert.FromBase64String("Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=");

        using var writer = new ResourceWriter(output);
        writer.AddResource("rpf-generated-image.bmp", new MemoryStream(image), closeAfterWrite: true);
        writer.AddResource("rpf-generated-profile.icc", new MemoryStream(File.ReadAllBytes(profile)), closeAfterWrite: true);
        writer.AddResource("rpf;generated-image.bmp", new MemoryStream(image), closeAfterWrite: true);
        writer.AddResource("rpf;generated-profile.icc", new MemoryStream(File.ReadAllBytes(profile)), closeAfterWrite: true);
        writer.AddResource("rpf%3bgenerated-image.bmp", new MemoryStream(image), closeAfterWrite: true);
        writer.AddResource("rpf%3bgenerated-profile.icc", new MemoryStream(File.ReadAllBytes(profile)), closeAfterWrite: true);
        writer.Generate();
        return 0;
    }

    /// <summary>Gets the source location embedded by the compiler.</summary>
    /// <param name="path">The caller's source path.</param>
    /// <returns>The source path.</returns>
    private static string SourcePath([CallerFilePath] string path = "") => path;
}

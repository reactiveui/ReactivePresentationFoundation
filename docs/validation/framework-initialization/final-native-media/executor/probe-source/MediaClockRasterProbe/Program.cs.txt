// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace MediaClockRasterProbe;

/// <summary>Runs the actual native-provider clock raster probe on its owner thread.</summary>
internal static class Program
{
    /// <summary>Accepts native library, independently encoded stripe fixture and output directory paths.</summary>
    private static int Main(string[] args)
    {
        if (args.Length != 3)
        {
            Console.Error.WriteLine("Usage: MediaClockRasterProbe NATIVE_LIBRARY RGBA_MKV OUTPUT_DIRECTORY");
            return 2;
        }

        ProbeContext? context = null;
        ExceptionDispatchInfo? failure = null;
        try
        {
            context = new(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
            context.Run();
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            try
            {
                context?.Dispose();
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        if (failure is not null)
        {
            Console.Error.WriteLine(failure.SourceException);
            return 1;
        }

        try
        {
            context!.WriteReport();
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }

        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, report = Path.Combine(Path.GetFullPath(args[2]), "report.json") }));
        return 0;
    }
}

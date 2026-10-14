using System.Diagnostics;
using System.Text.Json;

namespace ViewportDesktopCapture;

internal static class Program
{
    internal static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static async Task<int> Main(string[] args)
    {
        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };
        try
        {
            var settings = Settings.Parse(args);
            await CaptureSession.RunAsync(settings, cancellation.Token);
            Console.WriteLine("Actual desktop capture and native checks passed.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    internal static void WriteJson(string path, object value)
    {
        var temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
        File.WriteAllText(temporary, JsonSerializer.Serialize(value, JsonOptions) + "\n");
        File.Move(temporary, path, false);
    }
}

internal sealed record Settings(string Root, string Output, string ProbeBinary, string ProbeSource, string RuntimeSource, string Display, string Driver, string RuntimeDirectory, string? ProbeBuildLog)
{
    internal const string ExpectedApplicationSha = "af8c7b5391237cb44a922980192a8ea424bd3ad6cde6db987231c28ee59bd63f";

    internal static Settings Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var allowed = new HashSet<string>(["--root", "--output", "--probe-binary", "--probe-source", "--runtime-source", "--display", "--driver", "--runtime-directory", "--probe-build-log"], StringComparer.Ordinal);
        if (args.Length % 2 != 0)
        {
            throw new ArgumentException("Arguments must be --name value pairs; --root REPOSITORY is required.");
        }
        for (var index = 0; index < args.Length; index += 2)
        {
            if (!allowed.Contains(args[index]) || !values.TryAdd(args[index], args[index + 1]))
            {
                throw new ArgumentException($"Unknown or repeated option: {args[index]}");
            }
        }
        if (!values.TryGetValue("--root", out var repository))
        {
            throw new ArgumentException("--root REPOSITORY is required.");
        }
        var root = Path.GetFullPath(repository);
        string PathOption(string key, string fallback) => Path.GetFullPath(values.GetValueOrDefault(key, Path.Combine(root, fallback)), root);
        return new(root,
            PathOption("--output", "artifacts/viewport-desktop-execution/run-final-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmss") + "-" + Guid.NewGuid().ToString("N")),
            PathOption("--probe-binary", "artifacts/viewport-desktop-execution/source/tools/ViewportDesktopProbe/bin/Release/net10.0/ViewportDesktopProbe.dll"),
            PathOption("--probe-source", "artifacts/viewport-desktop-execution/source/tools/ViewportDesktopProbe"),
            PathOption("--runtime-source", "artifacts/viewport-controls-gate/source"),
            values.GetValueOrDefault("--display", ":99"),
            PathOption("--driver", "artifacts/viewport-native-gate/lvp_icd.json"),
            values.GetValueOrDefault("--runtime-directory", "/workspace/toolchains/runtime"),
            values.TryGetValue("--probe-build-log", out var log) ? Path.GetFullPath(log, root) : null);
    }

    internal ProcessStartInfo StartInfo(string file, params string[] arguments)
    {
        var start = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Root,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        start.Environment["DISPLAY"] = Display;
        start.Environment["VK_DRIVER_FILES"] = Driver;
        start.Environment["VK_ICD_FILENAMES"] = Driver;
        start.Environment["XDG_RUNTIME_DIR"] = RuntimeDirectory;
        start.Environment.TryGetValue("LD_LIBRARY_PATH", out var libraryPath);
        start.Environment["LD_LIBRARY_PATH"] = "/workspace/toolchains/sysroot/usr/lib/x86_64-linux-gnu:" + libraryPath;
        return start;
    }
}

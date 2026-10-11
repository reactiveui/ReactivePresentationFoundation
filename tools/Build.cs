using System.Diagnostics;
using System.Runtime.InteropServices;

return await new RepositoryBuild().Main(args);
internal sealed class RepositoryBuild
{
    private readonly string root = FindRoot();
    public async Task<int> Main(string[] args)
    {
        Directory.SetCurrentDirectory(root);
        try
        {
            if (args.Length == 0)
                throw new ArgumentException("Usage: dotnet run tools/Build.cs -- native|pack|verify|smoke [options]");
            var options = args.Skip(1).ToArray();
            var allowed = args[0] switch
            {
                "native" => new[]
                {
                    "--rid",
                    "--toolchain"
                },
                "pack" => ["--require-all-native", "--allow-partial-native"],
                "verify" => ["--skip-native", "--skip-pack", "--toolchain", "--allow-partial-native"],
                "smoke" => Array.Empty<string>(),
                _ => throw new ArgumentException($"Unknown command: {args[0]}")};
            for (var i = 0; i < options.Length; i++)
            {
                if (!allowed.Contains(options[i], StringComparer.Ordinal))
                    throw new ArgumentException($"Unknown option: {options[i]}");
                if (options[i] is "--rid" or "--toolchain")
                {
                    if (++i >= options.Length || options[i].StartsWith("--", StringComparison.Ordinal))
                        throw new ArgumentException("Option value is missing.");
                }
            }

            string? Value(string name) => Array.IndexOf(options, name)is var index && index >= 0 ? options[index + 1] : null;
            bool Has(string name) => options.Contains(name, StringComparer.Ordinal);
            if (Has("--require-all-native") && Has("--allow-partial-native"))
                throw new ArgumentException("Choose only one native completeness option.");
            switch (args[0])
            {
                case "native":
                    await Native(Value("--rid") ?? HostRid(), Value("--toolchain"));
                    break;
                case "pack":
                    await Pack(!Has("--allow-partial-native"));
                    break;
                case "smoke":
                    await WithPackages(() => SmokeBoth(false));
                    break;
                case "verify":
                    if (!Has("--skip-native"))
                        await Native(HostRid(), Value("--toolchain"));
                    await Run("dotnet", ["build", "RPF.slnx", "-c", "Release", "--disable-build-servers"]);
                    if (!Has("--skip-pack"))
                        await Pack(!Has("--allow-partial-native"));
                    await WithPackages(async () =>
                    {
                        await Run("dotnet", ["run", "--project", "samples/ReactiveFrame", "-c", "Release", "--", Full("artifacts/reactive-frame.png")]);
                        await Run("dotnet", ["build", "samples/WpfSdkSwitch/WpfSdkSwitch.csproj", "-c", "Release", "--disable-build-servers"]);
                        await SmokeBoth(true);
                    });
                    break;
            }

            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    string Full(string path) => Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar));
    async Task Native(string rid, string? toolchain)
    {
        var target = rid switch
        {
            "win-x64" => "x86_64-pc-windows-msvc",
            "win-arm64" => "aarch64-pc-windows-msvc",
            "linux-x64" => "x86_64-unknown-linux-gnu",
            "linux-arm64" => "aarch64-unknown-linux-gnu",
            "osx-x64" => "x86_64-apple-darwin",
            "osx-arm64" => "aarch64-apple-darwin",
            _ => throw new ArgumentException($"Unsupported native RID: {rid}")};
        if (toolchain?.Contains("windows-gnu", StringComparison.Ordinal) == true)
        {
            if (rid != "win-x64")
                throw new ArgumentException("The GNU Windows toolchain requires win-x64.");
            target = "x86_64-pc-windows-gnu";
        }

        if (OperatingSystem.IsWindows() && target.EndsWith("msvc", StringComparison.Ordinal))
            await LoadMsvc(rid);
        Directory.CreateDirectory(Full($"artifacts/native/{rid}"));
        foreach (var crate in new[]
        {
            "rpf-native",
            "rpf-window"
        }

        )
        {
            var arguments = new List<string>();
            if (toolchain is not null)
                arguments.Add("+" + toolchain);
            arguments.AddRange(["build", "--locked", "--manifest-path", Full($"native/{crate}/Cargo.toml"), "--target", target, "--release"]);
            await Run("cargo", arguments);
            var file = Library(rid, crate.Replace('-', '_'));
            var targetDirectory = Environment.GetEnvironmentVariable("CARGO_TARGET_DIR");
            var directory = targetDirectory is null ? Full($"native/{crate}/target") : Path.GetFullPath(targetDirectory, root);
            var source = Path.Combine(directory, target, "release", file);
            Validate(source, rid);
            File.Copy(source, Full($"artifacts/native/{rid}/{file}"), true);
        }
    }

    async Task LoadMsvc(string rid)
    {
        var vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere))
            throw new FileNotFoundException("Visual Studio C++ build tools are required for MSVC native builds.", vswhere);
        var installation = (await Capture(vswhere, ["-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "installationPath"])).Trim();
        var vcvars = Path.Combine(installation, "VC", "Auxiliary", "Build", "vcvarsall.bat");
        if (!File.Exists(vcvars))
            throw new FileNotFoundException("Visual Studio vcvarsall.bat was not found.", vcvars);
        var architecture = rid == "win-arm64" ? "amd64_arm64" : "amd64";
        // cmd.exe parses its command with different quoting rules from ordinary executables.
        var environment = await Execute("cmd.exe", [], true, $"/d /s /c \"\"{vcvars}\" {architecture} >nul && set\"");
        foreach (var line in environment.Split('\n'))
        {
            var separator = line.IndexOf('=');
            if (separator > 0)
                Environment.SetEnvironmentVariable(line[..separator], line[(separator + 1)..].TrimEnd('\r'));
        }
    }

    async Task Pack(bool requireAll)
    {
        var count = 0;
        foreach (var rid in new[]
        {
            "win-x64",
            "win-arm64",
            "linux-x64",
            "linux-arm64",
            "osx-x64",
            "osx-arm64"
        }

        )
        {
            foreach (var name in new[]
            {
                "rpf_native",
                "rpf_window"
            }

            )
            {
                var filename = Library(rid, name);
                var destination = Full($"artifacts/native/{rid}/{filename}");
                var downloaded = Full($"artifacts/downloaded-native/native-{rid}/{filename}");
                if (File.Exists(downloaded))
                {
                    Validate(downloaded, rid);
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    File.Copy(downloaded, destination, true);
                }

                if (!File.Exists(destination))
                {
                    if (requireAll)
                        throw new FileNotFoundException($"Full native packages require {destination}");
                    continue;
                }

                Validate(destination, rid);
                count++;
            }
        }

        if (count == 0)
            throw new InvalidOperationException("Build at least one native RID before packing.");
        Console.WriteLine($"Packing with {count}/12 native libraries.");
        var feed = Full("artifacts/packages");
        Directory.CreateDirectory(feed);
        foreach (var package in Directory.EnumerateFiles(feed, "RPF.*.nupkg")) File.Delete(package);
        foreach (var symbols in Directory.EnumerateFiles(feed, "RPF.*.snupkg")) File.Delete(symbols);
        var compiler = Full("artifacts/compiler");
        if (Directory.Exists(compiler))
            Directory.Delete(compiler, true);
        await Run("dotnet", ["publish", "src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj", "-c", "Release", "-o", compiler, "--disable-build-servers"]);
        Directory.CreateDirectory(Full("artifacts/packages"));
        foreach (var name in new[]
        {
            "RPF.Core",
            "RPF.WindowsBase",
            "RPF.PresentationCore",
            "RPF.PresentationFramework",
            "RPF.Rendering",
            "RPF.Rendering.Skia",
            "RPF.Native",
            "RPF.Wpf.Skia",
            "RPF.Platform.Rust",
            "RPF.Sdk"
        }

        )
            await Run("dotnet", ["pack", $"src/{name}/{name}.csproj", "-c", "Release", "-o", Full("artifacts/packages"), "--disable-build-servers"]);
    }

    async Task WithPackages(Func<Task> action)
    {
        var previous = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        try
        {
            var cache = Full("artifacts/verification-packages-v7");
            if (Directory.Exists(cache))
            {
                foreach (var package in Directory.EnumerateDirectories(cache, "rpf.*"))
                {
                    var resolved = Path.GetFullPath(package);
                    if (!resolved.StartsWith(cache + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The verification package path escaped the repository cache.");
                    Directory.Delete(resolved, true);
                }
            }
            Environment.SetEnvironmentVariable("NUGET_PACKAGES", cache);
            await action();
        }
        finally
        {
            Environment.SetEnvironmentVariable("NUGET_PACKAGES", previous);
        }
    }

    async Task SmokeBoth(bool solution)
    {
        await Smoke(solution, false);
        if (OperatingSystem.IsWindows())
            await Smoke(false, true);
    }

    async Task Smoke(bool solution, bool native)
    {
        var output = Full(native ? "artifacts/smoke-windows/Release" : "artifacts/smoke-app/Release");
        var probe = Full(native ? "scripts/WindowsWpfSmokeProbe.cs" : "scripts/WpfSmokeProbe.cs");
        var build = new List<string>
        {
            "build",
            "samples/WpfSdkSwitch/WpfSdkSwitch.csproj",
            "-c",
            "Release",
            $"-p:RPFTestProbeSource={probe}",
            $"-p:OutputPath={output}{Path.DirectorySeparatorChar}",
            "--disable-build-servers"
        };
        if (!native)
            build.Add("-p:RPFBackend=Portable");
        await Run("dotnet", build);
        var previousApp = Environment.GetEnvironmentVariable("RPF_SMOKE_APP");
        var previousOutput = Environment.GetEnvironmentVariable("RPF_SMOKE_OUTPUT");
        try
        {
            Environment.SetEnvironmentVariable("RPF_SMOKE_APP", Path.Combine(output, "WpfSdkSwitch.dll"));
            var results = native ? "artifacts/test-results/RPF.App.Smoke.Windows.Tests" : "artifacts/test-results/RPF.App.Smoke.Tests";
            Environment.SetEnvironmentVariable("RPF_SMOKE_OUTPUT", Full(results));
            await Run("dotnet", ["test", solution ? "--solution" : "--project", solution ? "RPF.slnx" : "tests/RPF.App.Smoke.Tests/RPF.App.Smoke.Tests.csproj", "-c", "Release", "--coverage", "--coverage-output-format", "cobertura", "--results-directory", Full(solution ? "artifacts/test-results" : results)]);
        }
        finally
        {
            Environment.SetEnvironmentVariable("RPF_SMOKE_APP", previousApp);
            Environment.SetEnvironmentVariable("RPF_SMOKE_OUTPUT", previousOutput);
        }
    }

    static string Library(string rid, string name) => rid.StartsWith("win-", StringComparison.Ordinal) ? name + ".dll" : "lib" + name + (rid.StartsWith("osx-", StringComparison.Ordinal) ? ".dylib" : ".so");
    static void Validate(string path, string rid)
    {
        using var stream = File.OpenRead(path);
        Span<byte> header = stackalloc byte[64];
        var read = stream.Read(header);
        var valid = read == 64 && (rid.StartsWith("win-", StringComparison.Ordinal) ? header[0] == 'M' && header[1] == 'Z' : rid.StartsWith("linux-", StringComparison.Ordinal) ? header[0] == 0x7f && header[1] == 'E' && header[2] == 'L' && header[3] == 'F' : System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header)is 0xfeedfacf or 0xcffaedfe or 0xbebafeca or 0xcafebabe);
        if (!valid)
            throw new InvalidDataException($"Native asset has an invalid binary format for {rid}: {path}");
        var arm = rid.EndsWith("arm64", StringComparison.Ordinal);
        if (rid.StartsWith("win-", StringComparison.Ordinal))
        {
            var offset = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(header[60..]);
            if (offset < 64 || offset > stream.Length - 6)
                throw new InvalidDataException($"Invalid PE header: {path}");
            stream.Position = offset;
            Span<byte> pe = stackalloc byte[6];
            stream.ReadExactly(pe);
            if (!pe[..4].SequenceEqual("PE\0\0"u8) || System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(pe[4..]) != (arm ? 0xaa64 : 0x8664))
                throw new InvalidDataException($"Native PE architecture does not match {rid}: {path}");
        }
        else if (rid.StartsWith("linux-", StringComparison.Ordinal))
        {
            if (header[4] != 2 || header[5] != 1 || System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(header[18..]) != (arm ? 183 : 62))
                throw new InvalidDataException($"Native ELF architecture does not match {rid}: {path}");
        }
        else
        {
            var magic = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header);
            if (magic is not 0xfeedfacf)
                throw new InvalidDataException($"Expected a thin little-endian 64-bit Mach-O library for {rid}: {path}");
            if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(header[4..]) != (arm ? 0x0100000cu : 0x01000007u))
                throw new InvalidDataException($"Native Mach-O architecture does not match {rid}: {path}");
        }
    }

    static string HostRid() => (OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" : "linux") + "-" + RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
    static string FindRoot()
    {
        var directory = new DirectoryInfo(Environment.CurrentDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Run this tool from the RPF repository.");
    }

    static async Task Run(string executable, IEnumerable<string> arguments) => _ = await Execute(executable, arguments, false);
    static Task<string> Capture(string executable, IEnumerable<string> arguments) => Execute(executable, arguments, true);
    static async Task<string> Execute(string executable, IEnumerable<string> arguments, bool capture, string? commandLine = null)
    {
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = capture,
            RedirectStandardError = capture
        };
        if (commandLine is not null)
            info.Arguments = commandLine;
        else
            foreach (var argument in arguments)
                info.ArgumentList.Add(argument);
        Console.WriteLine($"> {executable} {string.Join(' ', info.ArgumentList)}");
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {executable}.");
        var stdout = capture ? process.StandardOutput.ReadToEndAsync() : Task.FromResult("");
        var stderr = capture ? process.StandardError.ReadToEndAsync() : Task.FromResult("");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(true);
            await process.WaitForExitAsync();
            throw new TimeoutException($"{executable} exceeded the 15 minute deadline.");
        }

        var result = await stdout;
        var error = await stderr;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{executable} failed with exit code {process.ExitCode}. {error}");
        return result;
    }
}

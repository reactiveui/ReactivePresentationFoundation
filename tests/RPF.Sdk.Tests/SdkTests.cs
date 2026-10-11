namespace RPF.Sdk.Tests;

/// <summary>Checks SDK evaluation against real MSBuild projects.</summary>
public sealed class SdkTests
{
    /// <summary>Ensures WPF intent produces a clear compatibility failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWpfProjectRejectsUnavailableTransport()
    {
        var result = await EvaluateAsync("<UseWPF>true</UseWPF>");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("RPF0001");
    }

    /// <summary>Ensures ordinary portable projects can use the SDK foundation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildPortableProjectPassesCompatibilityCheck()
    {
        var result = await EvaluateAsync(string.Empty);
        await Assert.That(result.ExitCode).IsEqualTo(0);
    }

    /// <summary>Ensures WinForms integration cannot silently load WindowsDesktop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuildWinFormsProjectRejectsUnavailableHost()
    {
        var result = await EvaluateAsync("<UseWindowsForms>true</UseWindowsForms>");
        await Assert.That(result.ExitCode).IsNotEqualTo(0);
        await Assert.That(result.Output).Contains("RPF0002");
    }

    private static async Task<(int ExitCode, string Output)> EvaluateAsync(string properties)
    {
        var root = FindRoot();
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var sdk = Path.Combine(root, "src", "RPF.Sdk", "Sdk");
            var project = Path.Combine(directory, "Probe.csproj");
            await File.WriteAllTextAsync(project, $"""
                <Project>
                  <Import Project="{sdk}/Sdk.props" />
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework>{properties}</PropertyGroup>
                  <Import Project="{sdk}/Sdk.targets" />
                </Project>
                """);
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            process.StartInfo.ArgumentList.Add("msbuild");
            process.StartInfo.ArgumentList.Add(project);
            process.StartInfo.ArgumentList.Add("-t:RPFValidateCompatibility");
            process.StartInfo.ArgumentList.Add("-nologo");
            process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            return (process.ExitCode, await output + await error);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}

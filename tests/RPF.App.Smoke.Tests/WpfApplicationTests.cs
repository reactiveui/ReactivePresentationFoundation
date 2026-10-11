namespace RPF.App.Smoke.Tests;

/// <summary>Runs the packaged SDK fixture in a separate process with its normal main thread.</summary>
public sealed class WpfApplicationTests
{
    /// <summary>Checks native startup, XAML layout, routed click, bound text, pixels and graceful shutdown.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PackagedApplicationRendersAndUpdatesBinding(CancellationToken cancellationToken)
    {
        var app = Environment.GetEnvironmentVariable("RPF_SMOKE_APP")
            ?? throw new InvalidOperationException("Build the SDK fixture using scripts/test-wpf-smoke.ps1 first.");
        var output = Path.Combine(Path.GetDirectoryName(app) ?? throw new InvalidOperationException("An absolute application path is required."), "smoke-" + Guid.NewGuid().ToString("N"));
        using var process = new Process();
        process.StartInfo = new("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        process.StartInfo.ArgumentList.Add(app);
        process.StartInfo.Environment["RPF_SMOKE_REPORT"] = output;
        process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }

        var diagnostics = await stdout + await stderr;
        await Assert.That(process.ExitCode).IsEqualTo(0).Because(diagnostics);
        await Assert.That(File.Exists(output)).IsTrue().Because(diagnostics);
        var report = await File.ReadAllTextAsync(output, cancellationToken);
        await Assert.That(report).Contains("before=Clicks: 0");
        await Assert.That(report).Contains("after=Clicks: 1");
        var png = await File.ReadAllBytesAsync(output + ".png", cancellationToken);
        await Assert.That(png.Length).IsGreaterThan(100);
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4))).IsEqualTo(480);
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4))).IsEqualTo(320);
    }
}

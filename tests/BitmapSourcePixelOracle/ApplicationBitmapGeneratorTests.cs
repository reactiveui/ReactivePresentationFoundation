// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that the resource fixture can be reproduced from its inputs.</summary>
public sealed class ApplicationBitmapGeneratorTests
{
    /// <summary>Generates a separate fixture and compares it with the checked-in bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratorReproducesCheckedInResources()
    {
        string sourceDirectory = Path.GetDirectoryName(SourcePath())!;
        string repository = Path.GetFullPath(Path.Combine(sourceDirectory, "..", ".."));
        string output = Path.Combine(Path.GetTempPath(), $"rpf-bitmap-{Guid.NewGuid():N}.resources");
        try
        {
            using var process = new Process { StartInfo = new("dotnet") { WorkingDirectory = repository, UseShellExecute = false } };
            foreach (string argument in new[] { "run", "tools/GenerateApplicationBitmapResources.cs", "--", output })
            {
                process.StartInfo.ArgumentList.Add(argument);
            }

            _ = process.Start();
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(CancellationToken.None);
            await Assert.That(status.Signal).IsNull();
            await Assert.That(status.ExitCode).IsEqualTo(0);
#else
            await process.WaitForExitAsync();
            await Assert.That(process.ExitCode).IsEqualTo(0);
#endif
            var actual = await File.ReadAllBytesAsync(output);
            var expected = await File.ReadAllBytesAsync(Path.Combine(repository, "tests", "Shared", "Imaging", "ApplicationBitmap.g.resources"));
            await Assert.That(actual.SequenceEqual(expected)).IsTrue();
        }
        finally
        {
            File.Delete(output);
        }
    }

    /// <summary>Gets this test's source file path.</summary>
    /// <param name="path">The source path supplied by the compiler.</param>
    /// <returns>The source path.</returns>
    private static string SourcePath([CallerFilePath] string path = "") => path;
}

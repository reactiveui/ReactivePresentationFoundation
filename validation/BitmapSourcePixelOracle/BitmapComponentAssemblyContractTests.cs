// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using ReflectionAssembly = System.Reflection.Assembly;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares assembly-qualified application bitmap resources with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class BitmapComponentAssemblyContractTests
{
    /// <summary>The referenced fixture assembly name.</summary>
    private const string FixtureAssembly = "RPF.BitmapComponentFixture";

    /// <summary>The application package identity.</summary>
    private const string ApplicationPackage = "application:///";

    /// <summary>Marks the fresh process that performs the unloaded-assembly checks.</summary>
    private const string IsolatedProcessVariable = "RPF_BITMAP_COMPONENT_ASSEMBLY_CHILD";

    /// <summary>The maximum duration of the isolated test process.</summary>
    private const int ChildTimeoutSeconds = 60;

    /// <summary>Loads a signed component's image and profile through matching token-qualified URIs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignedComponentLoadsWithMatchingIdentity()
    {
        const string RedPixels = "0000FFFF0000FFFF";
        const int TokenBytes = 8;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var identity = typeof(RPF.BitmapSignedComponentFixture.SignedBitmapMarker).Assembly.GetName();
        byte[] token = identity.GetPublicKeyToken() ?? [];
        await Assert.That(token.Length).IsEqualTo(TokenBytes);
        string key = Convert.ToHexString(token);
        await Assert.That(LoadPixels($"{identity.Name};{key}")).IsEqualTo(RedPixels);
        await Assert.That(LoadPixels($"{identity.Name};v{identity.Version};{key.ToLowerInvariant()}")).IsEqualTo(RedPixels);
    }

    /// <summary>Loads image and profile resource names containing literal or escaped semicolons.</summary>
    /// <param name="component">Whether to use the signed component instead of the entry assembly.</param>
    /// <param name="separator">The semicolon spelling in the resource name.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(false, ";")]
    [Arguments(false, "%3B")]
    [Arguments(true, ";")]
    [Arguments(true, "%3B")]
    public async Task SemicolonResourceNamesAreNotComponentSeparators(bool component, string separator)
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var identity = typeof(RPF.BitmapSignedComponentFixture.SignedBitmapMarker).Assembly.GetName();
        string name = component ? $"{identity.Name};v{identity.Version};{Convert.ToHexString(identity.GetPublicKeyToken()!)}" : string.Empty;
        string actual = LoadPixels(name, $"rpf{separator}generated-image.bmp", $"rpf{separator}generated-profile.icc");
        await Assert.That(actual).IsEqualTo("0000FFFF0000FFFF");
    }

    /// <summary>Loads a referenced assembly that was not previously loaded, then uses version qualifiers.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferencedAssemblyLoadsAndHonorsVersions(CancellationToken cancellationToken)
    {
        if (Environment.GetEnvironmentVariable(IsolatedProcessVariable) != "1")
        {
            await RunIsolatedAssemblyTest(cancellationToken);
            return;
        }

        const string FullVersion = ";v1.2.3.4";
        const string PartialVersion = ";v1.2";
        const string RedPixels = "0000FFFF0000FFFF";
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        bool loadedBefore = IsFixtureLoaded();
        string first = LoadPixels(FixtureAssembly);
        string full = LoadPixels(FixtureAssembly + FullVersion);
        string partial = LoadPixels(FixtureAssembly + PartialVersion);
        string keyed = LoadPixels($"{FixtureAssembly};abcdefabcdefabcd");
        await Assert.That(loadedBefore).IsFalse();
        await Assert.That(first).IsEqualTo(RedPixels);
        await Assert.That(full).IsEqualTo(RedPixels);
        await Assert.That(partial).IsEqualTo(RedPixels);
        await Assert.That(keyed).IsEqualTo(RedPixels);
        await Assert.That(static () => LoadPixels($"{FixtureAssembly};v9.0.0.0")).Throws<FileNotFoundException>();
        await Assert.That(static () => LoadPixels($"{FixtureAssembly};vbogus")).Throws<ArgumentException>();
        await Assert.That(static () => LoadPixels($"{FixtureAssembly};xyz")).Throws<FormatException>();
    }

    /// <summary>The unloaded-assembly check remains valid when another test already loaded the fixture in the parent process.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReferencedAssemblyCheckIsIsolatedFromTheParent(CancellationToken cancellationToken)
    {
        _ = ReflectionAssembly.Load(new AssemblyName(FixtureAssembly));
        await Assert.That(IsFixtureLoaded()).IsTrue();
        await RunIsolatedAssemblyTest(cancellationToken);
    }

    /// <summary>Accepts the entry assembly's exact version and rejects a different one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryAssemblyVersionIsChecked()
    {
        const string RedPixels = "0000FFFF0000FFFF";
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        var identity = System.Reflection.Assembly.GetEntryAssembly()!.GetName();
        string exact = LoadPixels($"{identity.Name};v{identity.Version}");
        await Assert.That(exact).IsEqualTo(RedPixels);
        await Assert.That(() => LoadPixels($"{identity.Name};v999.0.0.0")).Throws<FileNotFoundException>();
        await Assert.That(() => LoadPixels($"{identity.Name};vbogus")).Throws<ArgumentException>();
    }

    /// <summary>Runs the same TUnit check in a fresh process where the fixture has not been loaded.</summary>
    /// <param name="cancellationToken">Cancellation of the test run.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task RunIsolatedAssemblyTest(CancellationToken cancellationToken)
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("The test process path is unavailable.");
        using var child = new Process
        {
            StartInfo = new(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true },
        };
        if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            child.StartInfo.ArgumentList.Add(typeof(BitmapComponentAssemblyContractTests).Assembly.Location);
        }

        child.StartInfo.ArgumentList.Add("--treenode-filter");
        child.StartInfo.ArgumentList.Add("/*/*/BitmapComponentAssemblyContractTests/ReferencedAssemblyLoadsAndHonorsVersions");
        child.StartInfo.ArgumentList.Add("--zero-tests-policy");
        child.StartInfo.ArgumentList.Add("strict");
        child.StartInfo.Environment[IsolatedProcessVariable] = "1";
        await Assert.That(child.Start()).IsTrue();
        var stdout = child.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = child.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(ChildTimeoutSeconds));
        try
        {
#if NET11_0_OR_GREATER
            var status = await child.WaitForExitStatusAsync(timeout.Token);
            var output = await stdout + await stderr;
            await Assert.That(status.Canceled).IsFalse().Because(output);
            await Assert.That(status.Signal).IsNull().Because(output);
            await Assert.That(status.ExitCode).IsEqualTo(0).Because(output);
#else
            await child.WaitForExitAsync(timeout.Token);
            var output = await stdout + await stderr;
            await Assert.That(child.ExitCode).IsEqualTo(0).Because(output);
#endif
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
                await child.WaitForExitAsync(CancellationToken.None);
            }
        }
    }

    /// <summary>Checks whether the fixture was loaded before the component URI was used.</summary>
    /// <returns>Whether the assembly is loaded.</returns>
    private static bool IsFixtureLoaded()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, FixtureAssembly, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Loads a generated image and profile from the named component.</summary>
    /// <param name="component">The assembly and optional qualifiers.</param>
    /// <param name="imageName">The image resource name.</param>
    /// <param name="profileName">The profile resource name.</param>
    /// <returns>The source bitmap's pixels.</returns>
    private static string LoadPixels(string component, string imageName = "rpf-generated-image.bmp", string profileName = "rpf-generated-profile.icc")
    {
        const int Stride = 8;
#if WPF_ORACLE
        _ = Application.ResourceAssembly;
#endif
        var package = new Uri(ApplicationPackage);
        string prefix = component.Length == 0 ? "/" : $"/{component};component/";
        var image = PackUriHelper.Create(package, new($"{prefix}{imageName}", UriKind.Relative));
        var profile = PackUriHelper.Create(package, new($"{prefix}{profileName}", UriKind.Relative));
        var page = PackUriHelper.Create(package, new("/page.xaml", UriKind.Relative));
        var extension = new ColorConvertedBitmapExtension($"{image.AbsoluteUri} {profile.AbsoluteUri} {profile.AbsoluteUri}");
        var result = (ColorConvertedBitmap)extension.ProvideValue(new UriServices(new Uri(page, ".")));
        byte[] pixels = new byte[Stride];
        result.Source.CopyPixels(pixels, Stride, 0);
        return Convert.ToHexString(pixels);
    }

    /// <summary>Supplies the XAML base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    private sealed class UriServices(Uri baseUri) : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }
}

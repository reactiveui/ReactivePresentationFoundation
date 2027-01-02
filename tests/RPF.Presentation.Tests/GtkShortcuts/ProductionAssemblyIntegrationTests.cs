// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the helper inside a separately built PresentationFramework assembly.</summary>
public sealed partial class ProductionAssemblyIntegrationTests
{
    /// <summary>The native error code used by the integration test.</summary>
    private const int ErrorCode = -23;

    /// <summary>Reads a real GLib error through the compiled production helper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProductionAssemblyCopiesAndReleasesRealError()
    {
        Skip.Unless(OperatingSystem.IsLinux(), "This integration uses the Linux GLib library.");
        Skip.Unless(Environment.GetEnvironmentVariable("RPF_PRODUCTION_ASSEMBLY_TEST") == "1", "Requires a framework reference selected at build time.");
        var assembly = System.Reflection.Assembly.Load(new AssemblyName("PresentationFramework"));
        var helper = assembly.GetType("Microsoft.Win32.GtkShortcutInstaller", throwOnError: true)!;
        var native = assembly.GetType("Microsoft.Win32.NativeMethods", throwOnError: true)!;
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var addType = helper.GetNestedType("AddShortcut", BindingFlags.NonPublic)!;
        var addMethod = typeof(ProductionAssemblyIntegrationTests).GetMethod(nameof(AddError), flags)!;
        var add = Delegate.CreateDelegate(addType, addMethod);
        var release = native.GetMethod("FreeError", flags)!.CreateDelegate<Action<nint>>();
        var install = helper.GetMethod("Install", flags)!;
        Exception? failure = null;
        try
        {
            _ = install.Invoke(null, [nint.Zero, "production-folder", add, release]);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception.InnerException;
        }

        await Assert.That(failure).IsTypeOf<IOException>();
        await Assert.That(failure?.Data["GtkShortcutPath"]).IsEqualTo("production-folder");
        await Assert.That(failure?.Data["GErrorDomain"]).IsEqualTo(QuarkFromString("rpf-production-shortcut-error"));
        await Assert.That(failure?.Data["GErrorCode"]).IsEqualTo(ErrorCode);
        await Assert.That(failure?.Data["GErrorMessage"]).IsEqualTo("Production error — 日本語");
    }

    /// <summary>Supplies a real native error to the compiled helper.</summary>
    /// <param name="chooser">The unused chooser.</param>
    /// <param name="path">The requested path.</param>
    /// <param name="error">The owned GLib error.</param>
    /// <returns>A false GTK result.</returns>
    private static int AddError(nint chooser, string path, out nint error)
    {
        _ = chooser;
        _ = path;
        error = NewErrorLiteral(QuarkFromString("rpf-production-shortcut-error"), ErrorCode, "Production error — 日本語");
        return 0;
    }

    /// <summary>Creates a GLib error.</summary>
    /// <param name="domain">The error domain.</param>
    /// <param name="code">The error code.</param>
    /// <param name="message">The error message.</param>
    /// <returns>The owned error.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_error_new_literal", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint NewErrorLiteral(uint domain, int code, string message);

    /// <summary>Interns an error domain.</summary>
    /// <param name="value">The domain name.</param>
    /// <returns>The interned domain.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_quark_from_string", StringMarshalling = StringMarshalling.Utf8)]
    private static partial uint QuarkFromString(string value);
}

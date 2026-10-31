// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace RPF.Platform.Guard;

/// <summary>
/// Records the Windows-only surface of WindowsBase and PresentationCore. The libraries are built for macOS
/// runtime identifiers without running there, so these guards must hold on every host that runs them.
/// </summary>
public class WindowsInteropGuardTests
{
    /// <summary>Every Windows native import in WindowsBase and PresentationCore carries a Windows platform declaration.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WpfAssembliesDeclareWindowsOnlyNativeImports()
    {
        var types = new List<Type>(WindowsInteropScanner.TypesOf(typeof(DispatcherObject).Assembly));
        types.AddRange(WindowsInteropScanner.TypesOf(typeof(UIElement).Assembly));

        await Assert.That(types).Contains(typeof(WeakEventManager));
        await Assert.That(types).Contains(typeof(PresentationTraceSources));
        await Assert.That(WindowsInteropScanner.FindUnguardedWindowsImports(types)).IsEmpty();
    }

    /// <summary>The scanner reports an unguarded Windows import and accepts one declared Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsOnlyUnguardedWindowsImports()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            [typeof(Guarded.NativeMethods), typeof(Unguarded.NativeMethods)]);

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.NativeMethods).FullName}.MessageBeep" });
    }

    /// <summary>The scanner reports a DLL import whose name has no extension, and accepts one that names a shared object or carries its platform.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsExtensionlessDllImportNames()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            [typeof(Guarded.Extensionless.NativeMethods), typeof(Unguarded.Extensionless.NativeMethods), typeof(Portable.NativeMethods)]);

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.Extensionless.NativeMethods).FullName}.MessageBeep" });
    }

    /// <summary>The scanner reports each NativeLibrary load and export lookup, including one in a static constructor, unless the member is Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsNativeLibraryLoads()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            [typeof(Guarded.NativeLibraryLoads), typeof(Unguarded.NativeLibraryLoads)]);

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{typeof(Unguarded.NativeLibraryLoads).FullName}..cctor",
            $"{typeof(Unguarded.NativeLibraryLoads).FullName}.TryLoadKernel32",
            $"{typeof(Unguarded.NativeLibraryLoads).FullName}.LoadGdi32",
        });
    }

    /// <summary>The scanner reports a Marshal function-pointer conversion unless its method is declared Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsDelegateMarshalling()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            [typeof(Guarded.DelegateMarshalling), typeof(Unguarded.DelegateMarshalling)]);

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.DelegateMarshalling).FullName}.ToDelegate" });
    }

    /// <summary>The registry-backed dialog override reports disabled off Windows without touching the registry.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RegistryDialogOverrideIsDisabledOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The registry-backed override applies only off Windows; Windows reads the real registry value.");
        }

        var listenerList = NestedType(typeof(WeakEventManager), "ListenerList");
        await Assert.That(InvokeStaticProbe(listenerList, "IsDialogOverrideEnabled")).IsFalse();
    }

    /// <summary>The native debugger probe reports absent off Windows without loading kernel32.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NativeDebuggerProbeIsAbsentOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The native debugger probe loads kernel32 only on Windows; Windows reads the real debugger state.");
        }

        await Assert.That(InvokeStaticProbe(typeof(PresentationTraceSources), "IsNativeDebuggerPresent")).IsFalse();
    }

    /// <summary>Finds a nested type, of any visibility, that the library declares.</summary>
    /// <param name="owner">The type that declares the nested type.</param>
    /// <param name="name">The nested type name.</param>
    /// <returns>The nested type.</returns>
    private static Type NestedType(Type owner, string name) =>
        owner.GetNestedType(name, BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new MissingMemberException(owner.FullName, name);

    /// <summary>Invokes a private static Boolean probe of a library type.</summary>
    /// <param name="owner">The type that declares the probe.</param>
    /// <param name="methodName">The probe name.</param>
    /// <returns>The probe result.</returns>
    private static bool InvokeStaticProbe(Type owner, string methodName)
    {
        var method = owner.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new MissingMethodException(owner.FullName, methodName);
        return method.Invoke(null, null) is true;
    }
}

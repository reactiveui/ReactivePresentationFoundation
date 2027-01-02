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
    /// <summary>The overloads of the shared-name fixture, each of which has one lambda body that loads a library.</summary>
    private const int OverloadCount = 2;

    /// <summary>The unguarded fixture members whose compiler-generated bodies call native loaders.</summary>
    private static readonly string[] UnguardedCompilerGeneratedMembers =
        ["LoadFromStaticLambda", "LoadFromCapturingLambda", "LoadAsync", "LoadIterated", "LoadFromLocalFunction"];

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

    /// <summary>The scanner accepts native loads that are declared unsupported on Windows, on the type or on the member, and reports one that is unsupported elsewhere.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerAcceptsLoadsThatAreUnsupportedOnWindows()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            [typeof(Portable.UnsupportedTypeLoads), typeof(Portable.UnsupportedMemberLoads)]);

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{typeof(Portable.UnsupportedMemberLoads).FullName}.TryLoadOutsideLinux",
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

    /// <summary>The scanner reports a Marshal function-pointer conversion to a function pointer unless its method is declared Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsFunctionPointerMarshalling()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Guarded.FunctionPointers), typeof(Unguarded.FunctionPointers)));

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.FunctionPointers).FullName}.ToPointer" });
    }

    /// <summary>The scanner reports each NativeLibrary export lookup unless its type is declared Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsExportLookups()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Guarded.NativeExports), typeof(Unguarded.NativeExports)));

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{typeof(Unguarded.NativeExports).FullName}.ResolveExport",
            $"{typeof(Unguarded.NativeExports).FullName}.TryResolveExport",
        });
    }

    /// <summary>The scanner reports Windows imports named with a non-.dll Windows extension, or as an unlisted extensionless system module, and accepts them when declared Windows-only.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsWindowsModuleNamesWithoutDllExtension()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Guarded.Modules.NativeMethods), typeof(Unguarded.Modules.NativeMethods)));

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{typeof(Unguarded.Modules.NativeMethods).FullName}.EnumPrinterFlags",
            $"{typeof(Unguarded.Modules.NativeMethods).FullName}.EnumerateSessions",
            $"{typeof(Unguarded.Modules.NativeMethods).FullName}.WaitOnAddressFlags",
        });
    }

    /// <summary>The scanner reports every Windows image extension, whatever the case of its letters.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsEveryWindowsImageExtension()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports([typeof(Unguarded.ImageExtensions.NativeMethods)]);
        var owner = typeof(Unguarded.ImageExtensions.NativeMethods).FullName;

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{owner}.LoadDll",
            $"{owner}.LoadUpperCaseDll",
            $"{owner}.LoadDrv",
            $"{owner}.LoadExe",
            $"{owner}.LoadOcx",
            $"{owner}.LoadCpl",
            $"{owner}.LoadSys",
            $"{owner}.LoadAx",
            $"{owner}.LoadAcm",
            $"{owner}.LoadScr",
            $"{owner}.LoadTsp",
        });
    }

    /// <summary>The scanner reports an API-set import with the ext-ms-win- prefix, with or without a .dll extension.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsExtMsWinPrefixedNames()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports([typeof(Unguarded.ApiSetPrefixes.NativeMethods)]);
        var owner = typeof(Unguarded.ApiSetPrefixes.NativeMethods).FullName;

        await Assert.That(findings).IsEquivalentTo(new[]
        {
            $"{owner}.WaitOnExtensionApiSet",
            $"{owner}.FindExtensionWindow",
        });
    }

    /// <summary>The scanner reads a module name after its directories, so a dot in a directory does not hide a Windows module.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReadsModuleNamesAfterTheirDirectories()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports([typeof(Unguarded.PathNames.NativeMethods)]);

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.PathNames.NativeMethods).FullName}.KernelFromDottedDirectory" });
    }

    /// <summary>The scanner reports the compiler-generated body of every overload when one overload of the name is portable.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsEveryOverloadWhenOneIsPortable()
    {
        var types = WithNestedTypes(typeof(Unguarded.OverloadedMembers));
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(types);

        // A compiler name does not say which overload made a body, so the expected findings are every load body the fixture declares.
        // Its Windows-only overload is reported too, which is the current over-report of a shared compiler name.
        var expected = CompilerGeneratedLoadBodies(types);
        await Assert.That(expected.Count).IsEqualTo(OverloadCount);
        await Assert.That(findings).IsEquivalentTo(expected);
    }

    /// <summary>The scanner keeps extensionless and dotted non-Windows library names unreported, including libc, a libc path, libSystem.Native
    /// and each known non-Windows library in any letter case.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerIgnoresPortableLibraryNames()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Portable.NativeMethods), typeof(Portable.NonWindowsModules.NativeMethods)));

        await Assert.That(findings).IsEmpty();
    }

    /// <summary>The scanner accepts interop declared for other platforms, but still reports one that names a Windows module.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerAcceptsInteropDeclaredForOtherPlatforms()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Portable.OtherPlatforms.NativeMethods), typeof(Unguarded.OtherPlatforms.NativeMethods)));

        await Assert.That(findings).IsEquivalentTo(new[] { $"{typeof(Unguarded.OtherPlatforms.NativeMethods).FullName}.MessageBeep" });
    }

    /// <summary>The scanner keeps an import whose library name is a directory with no base name unreported, because such a name names no module.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerIgnoresDirectoryNamesWithoutBaseName()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(WithNestedTypes(typeof(Portable.NoBaseNames.NativeMethods)));

        await Assert.That(findings).IsEmpty();
    }

    /// <summary>The library name rule does not treat an empty, white-space or separator-only name as a Windows module, because it names no module.</summary>
    /// <param name="library">The library name to check.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("/usr/lib/")]
    public async Task BlankLibraryNamesAreNotWindowsModules(string library)
    {
        await Assert.That(WindowsInteropScanner.IsWindowsLibrary(library)).IsFalse();
    }

    /// <summary>The library name rule reports a name with a base name that is not a known non-Windows library as a Windows module.</summary>
    /// <param name="library">The library name to check.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments("user32")]
    [Arguments("wtsapi32")]
    [Arguments("C:\\Windows\\System32\\kernel32")]
    public async Task LibraryNamesWithBaseNameCanNameWindowsModules(string library)
    {
        await Assert.That(WindowsInteropScanner.IsWindowsLibrary(library)).IsTrue();
    }

    /// <summary>The scanner accepts lambda, async, iterator and local-function bodies, including nested types, of Windows-only members, overloads and types.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerAcceptsCompilerGeneratedMembersOfWindowsOnlyScopes()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(
            WithNestedTypes(typeof(Guarded.CompilerGeneratedMembers), typeof(Guarded.WindowsOnlyContainer), typeof(Guarded.OverloadedMembers)));

        await Assert.That(findings).IsEmpty();
    }

    /// <summary>The scanner reports the outcome for each compiler-generated body of an unguarded member, and none of a Windows-only sibling that shares its closure class.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScannerReportsCompilerGeneratedMembersOfUnguardedMembers()
    {
        var findings = WindowsInteropScanner.FindUnguardedWindowsImports(WithNestedTypes(typeof(Unguarded.CompilerGeneratedMembers)));

        // Assert the outcome rather than the body count, which depends on how the compiler lowers each member.
        foreach (var member in UnguardedCompilerGeneratedMembers)
        {
            await Assert.That(CountContaining(findings, member)).IsGreaterThanOrEqualTo(1);
        }

        foreach (var finding in findings)
        {
            await Assert.That(ContainsAny(finding, UnguardedCompilerGeneratedMembers)).IsTrue();
        }

        await Assert.That(CountContaining(findings, "LoadFromWindowsOnlyLambda")).IsEqualTo(0);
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

    /// <summary>Lists each fixture type with every type nested inside it, including compiler-generated closure and state machine types.</summary>
    /// <param name="roots">The fixture types.</param>
    /// <returns>The fixture types and their nested types.</returns>
    private static List<Type> WithNestedTypes(params Type[] roots)
    {
        var types = new List<Type>();
        foreach (var root in roots)
        {
            AddWithNestedTypes(root, types);
        }

        return types;
    }

    /// <summary>Adds a type and, recursively, every type nested inside it.</summary>
    /// <param name="type">The type to add.</param>
    /// <param name="types">The list to add to.</param>
    private static void AddWithNestedTypes(Type type, List<Type> types)
    {
        types.Add(type);
        foreach (var nested in type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
        {
            AddWithNestedTypes(nested, types);
        }
    }

    /// <summary>Counts the findings that contain a text.</summary>
    /// <param name="findings">The findings to search.</param>
    /// <param name="text">The text to find.</param>
    /// <returns>The number of findings that contain the text.</returns>
    private static int CountContaining(IReadOnlyList<string> findings, string text)
    {
        var count = 0;
        foreach (var finding in findings)
        {
            if (finding.Contains(text, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Lists the compiler-generated load bodies that the fixture types declare, named as the scanner names them.</summary>
    /// <param name="types">The fixture types, including nested types.</param>
    /// <returns>The Type.Member names of the bodies whose compiler name starts with the load method name.</returns>
    private static List<string> CompilerGeneratedLoadBodies(IEnumerable<Type> types)
    {
        var bodies = new List<string>();
        foreach (var type in types)
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method.Name.StartsWith("<Load>", StringComparison.Ordinal))
                {
                    bodies.Add($"{type.FullName}.{method.Name}");
                }
            }
        }

        return bodies;
    }

    /// <summary>Checks whether a finding contains any of the texts.</summary>
    /// <param name="finding">The finding to search.</param>
    /// <param name="texts">The texts to find.</param>
    /// <returns>true when the finding contains at least one text.</returns>
    private static bool ContainsAny(string finding, IReadOnlyList<string> texts)
    {
        foreach (var text in texts)
        {
            if (finding.Contains(text, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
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

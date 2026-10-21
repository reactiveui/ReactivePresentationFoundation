// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace RPF.Wpf.Compatibility.Tests;

/// <summary>Exercises unchanged Microsoft WPF binaries in the portable loader.</summary>
public sealed class CompatibilityHostTests
{
    /// <summary>The successful fixture marker.</summary>
    private const int FixtureSuccess = 19;

    /// <summary>Compiles a direct reference while retaining the original library's Windows contract.</summary>
    /// <returns>The successful fixture marker.</returns>
    [System.Runtime.Versioning.SupportedOSPlatform("windows7.0")]
    public static int CreateTypedMicrosoftControl()
    {
        System.Windows.UIElement element = new PrecompiledMicrosoftControl();
        return element is PrecompiledMicrosoftControl { Probe: "DP roundtrip" } ? FixtureSuccess : 0;
    }

    /// <summary>Checks the compatibility identities exposed to original binaries.</summary>
    /// <returns>The number of matching identities.</returns>
    public static int ReadCompatibilityIdentities()
    {
        const int WpfMajorVersion = 10;
        var context = AssemblyLoadContext.GetLoadContext(typeof(CompatibilityHostTests).Assembly) ?? throw new InvalidOperationException();
        var count = 0;
        foreach (var name in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" })
        {
            var identity = context.LoadFromAssemblyName(new(name)).GetName();
            var expectedIdentity = name == "System.Xaml" ? "B77A5C561934E089" : "31BF3856AD364E35";
            var matchesKey = CryptographicOperations.FixedTimeEquals(identity.GetPublicKeyToken() ?? [], Convert.FromHexString(expectedIdentity));
            if (identity.Version == new Version(WpfMajorVersion, 0, 0, 0) && matchesKey)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Checks direct canonical browsability attribute ownership in the supported compatibility host context.</summary>
    /// <returns>The number of attributes whose owners and metadata match.</returns>
    public static int ReadBrowsabilityAttributeOwners()
    {
        const string FacadeIdentity = "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
        var context = AssemblyLoadContext.GetLoadContext(typeof(CompatibilityHostTests).Assembly) ?? throw new InvalidOperationException();
        var facade = context.LoadFromAssemblyName(new(new AssemblyName(FacadeIdentity).Name!));
        var engine = context.LoadFromAssemblyName(new("RPF.WindowsBase"));
        if (facade.FullName != FacadeIdentity)
        {
            throw new InvalidOperationException("WindowsBase does not expose the canonical strong assembly identity.");
        }

        if (typeof(System.Windows.DependencyObject).Assembly != facade)
        {
            throw new InvalidOperationException("DependencyObject does not belong to canonical WindowsBase.");
        }

        using var facadeStream = File.OpenRead(facade.Location);
        using var engineStream = File.OpenRead(engine.Location);
        using var facadePe = new PEReader(facadeStream);
        using var enginePe = new PEReader(engineStream);
        var facadeMetadata = facadePe.GetMetadataReader();
        var engineMetadata = enginePe.GetMetadataReader();
        var count = 0;
        foreach (var type in new[] { typeof(System.Windows.AttachedPropertyBrowsableAttribute), typeof(System.Windows.AttachedPropertyBrowsableForTypeAttribute) })
        {
            AssertBrowsabilityOwner(type, facade, engine, facadeMetadata, engineMetadata);
            count++;
        }

        return count;
    }

    /// <summary>Returns an entry point exit code.</summary>
    /// <returns>The test exit code.</returns>
    public static int ReturnExitCode() => nameof(CompatibilityHostTests).Length;

    /// <summary>Returns an asynchronous entry point exit code.</summary>
    /// <returns>The successful fixture marker.</returns>
    public static Task<int> ReturnAsyncExitCode() => Task.FromResult(FixtureSuccess);

    /// <summary>Completes an asynchronous entry without an exit code.</summary>
    /// <returns>The completed entry.</returns>
    public static Task ReturnAsyncCompletion() => Task.CompletedTask;

    /// <summary>Returns a value-task entry point exit code.</summary>
    /// <returns>The successful fixture marker.</returns>
    public static ValueTask<int> ReturnValueTaskExitCode() => ValueTask.FromResult(FixtureSuccess);

    /// <summary>Completes a value-task entry without an exit code.</summary>
    /// <returns>The completed entry.</returns>
    public static ValueTask ReturnValueTaskCompletion() => ValueTask.CompletedTask;

    /// <summary>Returns an invalid null asynchronous result.</summary>
    /// <returns>An invalid null task.</returns>
    public static Task ReturnNullTask() => null!;

    /// <summary>Throws the original asynchronous application exception.</summary>
    /// <returns>A task that fails with the fixture exception.</returns>
    public static async Task ThrowAsyncEntry()
    {
        await Task.Yield();
        throw new InvalidOperationException("async fixture failure");
    }

    /// <summary>Checks the fixture dependency property and portable assembly identities.</summary>
    /// <returns>The success marker.</returns>
    public static int CreateMicrosoftControl()
    {
        var context = AssemblyLoadContext.GetLoadContext(typeof(CompatibilityHostTests).Assembly) ?? throw new InvalidOperationException();
        var assembly = context.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "WpfPrecompiledControl.dll"));
        var type = assembly.GetType(nameof(PrecompiledMicrosoftControl), throwOnError: true) ?? throw new TypeLoadException();
        var instance = Activator.CreateInstance(type);
        var value = type.GetProperty("Probe")?.GetValue(instance);
        var baseType = type.BaseType;
        if (!Equals(value, "DP roundtrip") || baseType?.Assembly.GetName().Name != "PresentationFramework")
        {
            throw new InvalidOperationException("The unchanged Microsoft WPF fixture did not run correctly.");
        }

        var property = type.GetField("ProbeProperty")?.GetValue(null);
        if (property?.GetType().Assembly != typeof(System.Windows.DependencyObject).Assembly)
        {
            throw new InvalidOperationException("The dependency property did not bind to canonical WindowsBase.");
        }

        VerifyFacade(context, property.GetType().Assembly);

        return FixtureSuccess;
    }

    /// <summary>Throws the original application exception.</summary>
    public static void ThrowEntry() => throw new InvalidOperationException("fixture failure");

    /// <summary>Runs a void application entry.</summary>
    public static void VoidEntry() => GC.KeepAlive(typeof(CompatibilityHostTests));

    /// <summary>Returns an unsupported entry result.</summary>
    /// <returns>Whether the fixture assembly has a load context.</returns>
    public static bool InvalidEntry() => AssemblyLoadContext.GetLoadContext(typeof(CompatibilityHostTests).Assembly) is not null;

    /// <summary>Creates a dependency property control compiled against Microsoft WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnchangedMicrosoftWpfControlUsesPortableRuntime()
    {
        var path = typeof(CompatibilityHostTests).Assembly.Location;
        var result = await WpfCompatibilityHost.RunAsync(path, typeof(CompatibilityHostTests).FullName!, nameof(CreateMicrosoftControl));
        await Assert.That(result).IsEqualTo(FixtureSuccess);
    }

    /// <summary>Executes a statically typed unchanged binary on the portable runtime.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedOriginalControlCompilesAndRunsWithoutRewriting()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(CreateTypedMicrosoftControl));
        await Assert.That(result).IsEqualTo(FixtureSuccess);
    }

    /// <summary>Preserves the identities required by compile-time WPF references.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssembliesExposeOriginalWpfIdentities()
    {
        const int IdentityCount = 4;
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(ReadCompatibilityIdentities));
        await Assert.That(result).IsEqualTo(IdentityCount);
    }

    /// <summary>Requires direct canonical browsability attribute definitions in the supported compatibility host context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrowsabilityAttributesHaveCanonicalDirectOwners()
    {
        const int AttributeCount = 2;
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(ReadBrowsabilityAttributeOwners));
        await Assert.That(result).IsEqualTo(AttributeCount);
    }

    /// <summary>Checks the entry method exit code.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnsEntryExitCode()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(ReturnExitCode));
        await Assert.That(result).IsEqualTo(nameof(CompatibilityHostTests).Length);
    }

    /// <summary>Checks an asynchronous entry method exit code.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnsAsyncEntryExitCode()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ReturnAsyncExitCode));
        await Assert.That(result).IsEqualTo(FixtureSuccess);
    }

    /// <summary>Preserves the original asynchronous application exception type.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnwrapsAsyncApplicationFailure()
    {
        await Assert.That(static async () => await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ThrowAsyncEntry))).Throws<InvalidOperationException>();
    }

    /// <summary>Returns success for task entries without an exit code.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CompletesTaskEntry()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ReturnAsyncCompletion));
        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>Checks a value-task entry method exit code.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnsValueTaskEntryExitCode()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ReturnValueTaskExitCode));
        await Assert.That(result).IsEqualTo(FixtureSuccess);
    }

    /// <summary>Returns success for value-task entries without an exit code.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CompletesValueTaskEntry()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ReturnValueTaskCompletion));
        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>Preserves a synchronously thrown entry exception through the asynchronous host.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnwrapsSynchronousAsyncHostFailure()
    {
        await Assert.That(static async () => await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ThrowEntry))).Throws<InvalidOperationException>();
    }

    /// <summary>Rejects unsupported return types through the asynchronous host.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RejectsUnsupportedAsyncHostReturnType()
    {
        await Assert.That(static async () => await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(InvalidEntry))).Throws<InvalidOperationException>();
    }

    /// <summary>Rejects a null task returned by an asynchronous entry.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RejectsNullAsyncHostTask()
    {
        await Assert.That(static async () => await WpfCompatibilityHost.LaunchAsync(
            typeof(CompatibilityHostTests).Assembly,
            typeof(CompatibilityHostTests).FullName!,
            nameof(ReturnNullTask))).Throws<InvalidOperationException>();
    }

    /// <summary>Preserves the original application exception type.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnwrapsApplicationFailure()
    {
        await Assert.That(static () => WpfCompatibilityHost.Launch(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(ThrowEntry)))
            .Throws<InvalidOperationException>();
    }

    /// <summary>Returns success for void application entries.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RunsVoidEntry()
    {
        var result = await WpfCompatibilityHost.LaunchAsync(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(VoidEntry));
        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>Rejects unsupported return types before invocation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RejectsUnsupportedEntryReturnType()
    {
        await Assert.That(static () => WpfCompatibilityHost.Launch(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, nameof(InvalidEntry)))
            .Throws<InvalidOperationException>();
    }

    /// <summary>Reports a missing entry method clearly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReportsMissingEntryMethod()
    {
        await Assert.That(static () => WpfCompatibilityHost.Launch(typeof(CompatibilityHostTests).Assembly, typeof(CompatibilityHostTests).FullName!, "MissingEntry")).Throws<MissingMethodException>();
    }

    /// <summary>Reports a missing entry type clearly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReportsMissingEntryType()
    {
        await Assert.That(static () => WpfCompatibilityHost.Launch(typeof(CompatibilityHostTests).Assembly, "MissingType", nameof(VoidEntry)))
            .Throws<TypeLoadException>();
    }

    /// <summary>Rejects empty application paths at the public boundary.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RejectsEmptyApplicationPath()
    {
        await Assert.That(static () => WpfCompatibilityHost.Run(string.Empty, "Entry", "Run")).Throws<ArgumentException>();
    }

    /// <summary>Requires a single canonical definition without duplicate owners, exports or forwarders.</summary>
    /// <param name="type">The browsability attribute type.</param>
    /// <param name="facade">The canonical WindowsBase assembly.</param>
    /// <param name="engine">The portable base engine assembly.</param>
    /// <param name="facadeMetadata">The canonical assembly metadata.</param>
    /// <param name="engineMetadata">The portable engine metadata.</param>
    private static void AssertBrowsabilityOwner(Type type, Assembly facade, Assembly engine, MetadataReader facadeMetadata, MetadataReader engineMetadata)
    {
        if (type.Assembly == facade
            && facade.GetType(type.FullName!, throwOnError: true) == type
            && engine.GetType(type.FullName!, throwOnError: false) is null
            && CountTypeDefinitions(facadeMetadata, type) == 1
            && CountTypeDefinitions(engineMetadata, type) == 0
            && !ExportsType(facadeMetadata, type)
            && !ExportsType(engineMetadata, type)
            && !ForwardsType(facade, type)
            && !ForwardsType(engine, type))
        {
            return;
        }

        throw new InvalidOperationException($"{type.FullName} must have one direct canonical WindowsBase owner without an engine duplicate, export or forwarder.");
    }

    /// <summary>Counts direct definitions matching a type's namespace and name.</summary>
    /// <param name="metadata">The assembly metadata.</param>
    /// <param name="type">The type to locate.</param>
    /// <returns>The matching definition count.</returns>
    private static int CountTypeDefinitions(MetadataReader metadata, Type type)
    {
        var count = 0;
        foreach (var handle in metadata.TypeDefinitions)
        {
            var definition = metadata.GetTypeDefinition(handle);
            if (metadata.GetString(definition.Namespace) == type.Namespace && metadata.GetString(definition.Name) == type.Name)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Checks for an export matching a type's namespace and name.</summary>
    /// <param name="metadata">The assembly metadata.</param>
    /// <param name="type">The type to locate.</param>
    /// <returns>Whether the assembly exports the type.</returns>
    private static bool ExportsType(MetadataReader metadata, Type type)
    {
        foreach (var handle in metadata.ExportedTypes)
        {
            var export = metadata.GetExportedType(handle);
            if (metadata.GetString(export.Namespace) == type.Namespace && metadata.GetString(export.Name) == type.Name)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks for a forwarded type with the requested full name.</summary>
    /// <param name="assembly">The forwarding assembly.</param>
    /// <param name="type">The type to locate.</param>
    /// <returns>Whether the assembly forwards the type.</returns>
    private static bool ForwardsType(Assembly assembly, Type type)
    {
        foreach (var forwarded in assembly.GetForwardedTypes())
        {
            if (forwarded.FullName == type.FullName)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that the legacy shim forwards its types to the canonical portable owner.</summary>
    /// <param name="context">The compatibility context.</param>
    /// <param name="engine">The dependency property engine assembly.</param>
    private static void VerifyFacade(AssemblyLoadContext context, Assembly engine)
    {
        var shim = context.LoadFromAssemblyName(new("RPF.WindowsBase"));
        var forwardedTypes = new HashSet<Type>(shim.GetForwardedTypes());
        foreach (var type in forwardedTypes)
        {
            if (!HasCanonicalOwner(type, engine))
            {
                throw new InvalidOperationException($"Legacy forwarder {type.FullName} did not resolve to a canonical portable owner.");
            }
        }

        if (engine.GetName().Name == "WindowsBase"
            && shim.GetExportedTypes().Length == 0
            && forwardedTypes.Contains(typeof(System.Windows.DependencyObject))
            && forwardedTypes.Contains(typeof(System.Windows.DependencyProperty)))
        {
            return;
        }

        throw new InvalidOperationException("The legacy WindowsBase shim does not forward to the canonical portable owner.");
    }

    /// <summary>Checks a legacy type against the actual portable owner assemblies in this context.</summary>
    /// <param name="type">The forwarded type.</param>
    /// <param name="engine">The canonical dependency property owner.</param>
    /// <returns>Whether the type has a canonical portable owner.</returns>
    private static bool HasCanonicalOwner(Type type, Assembly engine) => type.Assembly == engine
        || type.Assembly == typeof(System.Windows.UIElement).Assembly
        || type.Assembly == typeof(System.Windows.Window).Assembly
        || type.Assembly == typeof(System.Windows.Markup.ContentPropertyAttribute).Assembly;
}

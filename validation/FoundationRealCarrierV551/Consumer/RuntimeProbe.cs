// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace FoundationRealCarrier.Consumer;

/// <summary>Observes runtime-selected targets using the default load context.</summary>
internal sealed class RuntimeProbe
{
    /// <summary>The command-line index of the framework.</summary>
    private const int FrameworkIndex = 2;

    /// <summary>The command-line index of the carrier role.</summary>
    private const int RoleIndex = 3;

    /// <summary>The command-line index of the carrier path.</summary>
    private const int CarrierIndex = 4;

    /// <summary>The reviewed inventory route count.</summary>
    private const int RouteCount = 25;

    /// <summary>The reviewed top-level public route count.</summary>
    private const int PublicRouteCount = 23;

    /// <summary>The number of directly observed physical route owners.</summary>
    private const int ObservedOwnerCount = 3;

    /// <summary>The minimum number of fields needed to read an inventory name.</summary>
    private const int MinimumInventoryFields = 2;

    /// <summary>The reusable receipt serialization settings.</summary>
    private static readonly JsonSerializerOptions ReceiptOptions = new() { WriteIndented = true };

    /// <summary>The reviewed runtime target pins.</summary>
    private readonly List<JsonElement> _runtime = [];

    /// <summary>The reviewed canonical and compiler provenance pins.</summary>
    private readonly JsonElement[] _provenance;

    /// <summary>The input arguments.</summary>
    private readonly string[] _arguments;

    /// <summary>The observed failures.</summary>
    private readonly List<string> _failures = [];

    /// <summary>The exact physical binding failures, separate from reflection failures.</summary>
    private readonly List<string> _bindingFailures = [];

    /// <summary>The reviewed complete route names.</summary>
    private readonly HashSet<string> _routes = [with(comparer: StringComparer.Ordinal)];

    /// <summary>The reviewed inventory digest.</summary>
    private readonly string _inventoryHash;

    /// <summary>The default-context resolution events.</summary>
    private readonly List<object> _loaderEvents = [];

    /// <summary>The reflected public forwards.</summary>
    private readonly List<object> _forwarded = [];

    /// <summary>The selected target identity observations.</summary>
    private readonly List<object> _selectedObservations = [];

    /// <summary>The reflected carrier.</summary>
    private Assembly? _carrier;

    /// <summary>Initializes a new instance of the <see cref="RuntimeProbe"/> class.</summary>
    /// <param name="root">The reviewed pins document.</param>
    /// <param name="arguments">The probe arguments.</param>
    internal RuntimeProbe(JsonElement root, string[] arguments)
    {
        _arguments = arguments;
        _provenance = [root.GetProperty("Canonical"), root.GetProperty("Compiler")];
        _inventoryHash = root.GetProperty("Inventory").GetProperty("Sha256").GetString()!;
        int matches = 0;
        foreach (JsonElement framework in root.GetProperty("Frameworks").EnumerateArray())
        {
            if (framework.GetProperty("Tfm").GetString() != arguments[FrameworkIndex])
            {
                continue;
            }

            matches++;
            _runtime.AddRange(framework.GetProperty("Runtime").EnumerateArray());
        }

        if (matches == 1)
        {
            return;
        }

        throw new InvalidOperationException("Expected exactly one reviewed framework.");
    }

    /// <summary>Executes reflection and writes its receipt.</summary>
    /// <param name="output">The receipt destination.</param>
    /// <returns>Zero when no reflection failures were observed; otherwise one.</returns>
    internal int Run(TextWriter output)
    {
        VerifyInputs();
        AssemblyLoadContext.Default.Resolving += Resolve;
        try
        {
            ObserveCarrier();
            ObserveSelectedTargets();
        }
        catch (ReflectionTypeLoadException exception)
        {
            RecordLoaderFailure(exception);
        }
        catch (Exception exception) when (exception is FileLoadException or FileNotFoundException or BadImageFormatException or TypeLoadException)
        {
            _failures.Add(exception.ToString());
        }
        finally
        {
            AssemblyLoadContext.Default.Resolving -= Resolve;
        }

        output.WriteLine(JsonSerializer.Serialize(CreateReceipt(), ReceiptOptions));
        return _failures.Count == 0 ? 0 : 1;
    }

    /// <summary>Computes a file digest for the observation receipt.</summary>
    /// <param name="path">The file to read.</param>
    /// <returns>The lowercase hexadecimal SHA-256 digest.</returns>
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    /// <summary>Describes the assemblies actually loaded in the default context.</summary>
    /// <returns>The assembly observations.</returns>
    private static List<object> DescribeLoadedAssemblies()
    {
        var observations = new List<object>();
        foreach (Assembly assembly in AssemblyLoadContext.Default.Assemblies)
        {
            observations.Add(new
            {
                assembly.FullName,
                assembly.Location,
                Mvid = assembly.IsDynamic ? (Guid?)null : assembly.ManifestModule.ModuleVersionId,
            });
        }

        return observations;
    }

    /// <summary>Checks that each physical runtime and provenance input retains its reviewed digest.</summary>
    private void VerifyInputs()
    {
        if (_arguments[RoleIndex] is not ("Compiler" or "Runtime"))
        {
            _failures.Add("Unreviewed carrier role.");
        }

        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(File.ReadAllBytes(_arguments[1])), Convert.FromHexString(_inventoryHash)))
        {
            _failures.Add("Inventory SHA256 mismatch.");
        }

        VerifyInventoryRoutes();
        VerifyPhysicalPins(_runtime);
        VerifyPhysicalPins(_provenance);
    }

    /// <summary>Checks the reviewed digests of one physical evidence group.</summary>
    /// <param name="pins">The physical input pins.</param>
    private void VerifyPhysicalPins(IEnumerable<JsonElement> pins)
    {
        foreach (JsonElement pin in pins)
        {
            string path = pin.GetProperty(nameof(Path)).GetString()!;
            byte[] actual = SHA256.HashData(File.ReadAllBytes(path));
            byte[] expected = Convert.FromHexString(pin.GetProperty("Sha256").GetString()!);
            if (!CryptographicOperations.FixedTimeEquals(actual, expected))
            {
                _failures.Add($"Runtime input hash mismatch: {path}");
            }
        }
    }

    /// <summary>Checks that the inventory contains every reviewed route exactly once.</summary>
    private void VerifyInventoryRoutes()
    {
        string[] lines = File.ReadAllLines(_arguments[1]);
        foreach (string line in lines)
        {
            string[] fields = line.Split('\t');
            if (fields.Length < MinimumInventoryFields || !_routes.Add(fields[1]))
            {
                _failures.Add("Malformed or duplicate inventory route.");
            }
        }

        if (lines.Length == RouteCount && _routes.Count == RouteCount)
        {
            return;
        }

        _failures.Add("Expected exactly 25 unique reviewed inventory routes.");
    }

    /// <summary>Resolves a unique reviewed runtime target through the requesting context.</summary>
    /// <param name="context">The default load context.</param>
    /// <param name="requested">The requested assembly identity.</param>
    /// <returns>The selected assembly, or null when the selection is ambiguous or absent.</returns>
    private Assembly? Resolve(AssemblyLoadContext context, AssemblyName requested)
    {
        JsonElement selected = default;
        int matches = 0;
        foreach (JsonElement pin in _runtime)
        {
            if (pin.GetProperty("Identity").GetProperty("Name").GetString() == requested.Name)
            {
                selected = pin;
                matches++;
            }
        }

        if (matches != 1)
        {
            return null;
        }

        string path = Path.GetFullPath(selected.GetProperty(nameof(Path)).GetString()!);
        Assembly assembly = context.LoadFromAssemblyPath(path);
        _loaderEvents.Add(new
        {
            Requested = requested.FullName,
            SelectedPath = path,
            Loaded = assembly.FullName,
            assembly.Location,
            Mvid = assembly.ManifestModule.ModuleVersionId,
        });
        return assembly;
    }

    /// <summary>Reflects the carrier forwards without constructing forwarded Windows types.</summary>
    private void ObserveCarrier()
    {
        _carrier = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(_arguments[CarrierIndex]));
        if (_carrier.FullName != "RPF.Validation.FoundationExternalCarrier, Version=10.0.0.0, Culture=neutral, PublicKeyToken=null")
        {
            _failures.Add("Wrong standalone carrier identity.");
        }

        Type[] types = _carrier.GetForwardedTypes();
        foreach (Type type in types)
        {
            _forwarded.Add(new
            {
                type.FullName,
                Owner = type.Assembly.FullName,
                type.Assembly.Location,
                Mvid = type.Assembly.ManifestModule.ModuleVersionId,
            });
        }

        VerifyPublicRoutes(types);
    }

    /// <summary>Requires one public reflected type for each public route.</summary>
    /// <param name="types">The carrier's reflected forwards.</param>
    private void VerifyPublicRoutes(Type[] types)
    {
        int publicRoutes = 0;
        foreach (string name in _routes)
        {
            if (name.Contains('+'))
            {
                continue;
            }

            publicRoutes++;

            int matches = 0;
            foreach (Type type in types)
            {
                if (type.FullName == name && type.IsPublic)
                {
                    matches++;
                }
            }

            if (matches != 1)
            {
                _failures.Add($"Missing or duplicate public forward: {name}");
            }
        }

        if (publicRoutes != PublicRouteCount)
        {
            _failures.Add("Expected exactly 23 public reviewed routes.");
        }

        VerifyExpectedForwardedTypes(types);
    }

    /// <summary>Rejects reflected forwards outside the reviewed inventory.</summary>
    /// <param name="types">The carrier's reflected forwards.</param>
    private void VerifyExpectedForwardedTypes(Type[] types)
    {
        foreach (Type type in types)
        {
            if (type.FullName is null || !_routes.Contains(type.FullName))
            {
                _failures.Add($"Unexpected forwarded type: {type.FullName}");
            }
        }
    }

    /// <summary>Records same-version target selection and host BCL unification without identity waivers.</summary>
    private void ObserveSelectedTargets()
    {
        foreach (JsonElement pin in _runtime)
        {
            string? name = pin.GetProperty("Identity").GetProperty("Name").GetString();
            if (name is "System.IO.Packaging" or "System.Security.Permissions" or "System.ObjectModel")
            {
                ObserveTarget(pin);
            }
        }
    }

    /// <summary>Records the declared and actually loaded identity of a selected target.</summary>
    /// <param name="pin">The reviewed target pin.</param>
    private void ObserveTarget(JsonElement pin)
    {
        string path = pin.GetProperty(nameof(Path)).GetString()!;
        AssemblyName declared = AssemblyName.GetAssemblyName(path);
        Assembly loaded = AssemblyLoadContext.Default.LoadFromAssemblyName(declared);
        bool exactIdentity = declared.FullName == loaded.FullName;
        bool exactPath = Path.GetFullPath(path) == Path.GetFullPath(loaded.Location);
        bool exactHash = CryptographicOperations.FixedTimeEquals(SHA256.HashData(File.ReadAllBytes(path)), SHA256.HashData(File.ReadAllBytes(loaded.Location)));
        if (!exactIdentity || !exactPath || !exactHash)
        {
            _bindingFailures.Add($"Selected target binding mismatch: {declared.FullName}");
        }

        _selectedObservations.Add(new
        {
            SelectedPath = path,
            SelectedSha256 = Hash(path),
            Declared = declared.FullName,
            Loaded = loaded.FullName,
            loaded.Location,
            LoadedSha256 = Hash(loaded.Location),
            Mvid = loaded.ManifestModule.ModuleVersionId,
            ExactIdentity = exactIdentity,
            ExactPath = exactPath,
            ExactHash = exactHash,
        });
    }

    /// <summary>Retains both the aggregate and individual reflection loader failures.</summary>
    /// <param name="exception">The reflection failure.</param>
    private void RecordLoaderFailure(ReflectionTypeLoadException exception)
    {
        _failures.Add(exception.ToString());
        foreach (Exception? loader in exception.LoaderExceptions)
        {
            if (loader is not null)
            {
                _failures.Add(loader.ToString());
            }
        }
    }

    /// <summary>Creates the observational receipt without asserting exact dependency closure.</summary>
    /// <returns>The serializable receipt.</returns>
    private object CreateReceipt()
    {
        var references = new List<string?>();
        if (_carrier is not null)
        {
            foreach (AssemblyName reference in _carrier.GetReferencedAssemblies())
            {
                references.Add(reference.FullName);
            }
        }

        return new
        {
            Schema = "rpf.foundation-real-carrier-runtime.v551",
            MigrationReceipt = false,
            Tfm = _arguments[FrameworkIndex],
            CarrierRole = _arguments[RoleIndex],
            RuntimeExecutionPass = _failures.Count == 0,
            ExactSelectedTargetBindingPass = _failures.Count == 0 && _bindingFailures.Count == 0 && _selectedObservations.Count == ObservedOwnerCount,
            ExactDependencyClosurePass = false,
            Failures = _failures,
            BindingFailures = _bindingFailures,
            Runtime = RuntimeInformation.FrameworkDescription,
            Environment.Version,
            AppContext.BaseDirectory,
            TargetFramework = AppContext.TargetFrameworkName,
            TrustedPlatformAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"),
            Carrier = _carrier?.FullName,
            CarrierPath = _carrier?.Location,
            CarrierSha256 = _carrier is null ? null : Hash(_carrier.Location),
            CarrierMvid = _carrier is null ? (Guid?)null : _carrier.ManifestModule.ModuleVersionId,
            ReviewedPinsSha256 = Hash(_arguments[0]),
            DeclaredCarrierReferences = _carrier is null ? null : references,
            ForwardedPublicTypes = _forwarded,
            SelectedTargetObservations = _selectedObservations,
            LoaderEvents = _loaderEvents,
            LoadedAssemblies = DescribeLoadedAssemblies(),
        };
    }
}

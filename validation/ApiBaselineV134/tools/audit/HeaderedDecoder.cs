// Independently authored metadata-only audit. No PE method bodies are read or invoked.
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

internal static class Program
{
    internal static readonly string[] TargetTypes =
    [
        "System.Windows.Controls.HeaderedItemsControl",
        "System.Windows.FrameworkElement",
    ];

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--capture")
        {
            return DeclarationInputCapture.Run(args[1..], TargetTypes, true);
        }

        try
        {
            var options = ParseArguments(args);
            var inputPath = Path.GetFullPath(options.Inputs);
            var inputs = JsonSerializer.Deserialize<AuditInputs>(File.ReadAllText(inputPath), JsonOptions)
                ?? throw new InvalidDataException("The input manifest is empty.");
            if (inputs.SchemaVersion != 1 || !inputs.TargetTypes.SequenceEqual(TargetTypes, StringComparer.Ordinal))
            {
                throw new InvalidDataException("The manifest must name the fixed HeaderedItemsControl and FrameworkElement template-method scopes.");
            }

            if (!inputs.Assemblies.Any(item => item.Role == "wpf") || !inputs.Assemblies.Any(item => item.Role == "rpf"))
            {
                throw new InvalidDataException("Both WPF reference metadata and RPF gate metadata are required.");
            }

            if (inputs.Assemblies.Any(item => item.Role is not ("wpf" or "rpf" or "framework") || ((item.Role is "wpf" or "framework") && !item.RequireReferenceAssembly)))
            {
                throw new InvalidDataException("Only guarded WPF/framework reference assemblies and the RPF gate are permitted.");
            }

            if (string.IsNullOrWhiteSpace(inputs.FrameworkReferenceDirectory))
            {
                throw new InvalidDataException("The reviewed framework reference-pack directory must be explicit.");
            }

            var frameworkReferenceDirectory = Path.GetFullPath(inputs.FrameworkReferenceDirectory);
            if (inputs.Assemblies.Any(item => item.Role == "framework" && !string.Equals(Path.GetDirectoryName(Path.GetFullPath(item.File.Path)), frameworkReferenceDirectory, StringComparison.Ordinal)))
            {
                throw new InvalidDataException("Every framework input must belong to the reviewed pinned reference-pack directory.");
            }

            var guards = inputs.Assemblies.Select(item => item.File).Concat(inputs.SourceEvidence).Append(inputs.Inventory).ToArray();
            foreach (var guard in guards)
            {
                ValidateFile(guard);
            }

            var outputDirectory = Path.GetFullPath(options.OutputDirectory);
            var reportPath = Path.Combine(outputDirectory, "report.json");
            var inventoryProposalPath = Path.Combine(outputDirectory, "inventory-proposal.json");
            var receiptPath = Path.Combine(outputDirectory, "execution.json");
            foreach (var output in new[] { reportPath, inventoryProposalPath, receiptPath })
            {
                if (guards.Any(guard => string.Equals(Path.GetFullPath(guard.Path), output, StringComparison.Ordinal)) || output == inputPath)
                {
                    throw new InvalidOperationException("An audit output must not overwrite any guarded input.");
                }
            }

            using var reference = new MetadataUniverse(inputs.Assemblies.Where(item => item.Role is "framework" or "wpf"), frameworkReferenceDirectory);
            using var portable = new MetadataUniverse(inputs.Assemblies.Where(item => item.Role is "framework" or "rpf"), frameworkReferenceDirectory);
            var comparisons = new List<TypeComparison>();
            foreach (var name in TargetTypes)
            {
                var referenceType = reference.DescribeTarget(name);
                var portableType = portable.DescribeTarget(name);
                if (name == "System.Windows.FrameworkElement")
                {
                    referenceType = SelectTemplateMethods(referenceType);
                    portableType = SelectTemplateMethods(portableType);
                }
                var referenceKeys = referenceType.DeclaredMembers.Select(member => member.ComparisonKey).ToHashSet(StringComparer.Ordinal);
                var portableKeys = portableType.DeclaredMembers.Select(member => member.ComparisonKey).ToHashSet(StringComparer.Ordinal);
                comparisons.Add(new(
                    name,
                    referenceType,
                    portableType,
                    referenceType.LegacyDeclaredMemberNames.Except(portableType.LegacyDeclaredMemberNames, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
                    referenceType.DeclaredMembers.Where(member => !portableKeys.Contains(member.ComparisonKey)).ToArray(),
                    portableType.DeclaredMembers.Where(member => !referenceKeys.Contains(member.ComparisonKey)).ToArray(),
                    referenceType.Ancestry.Select(item => item.FullName).SequenceEqual(portableType.Ancestry.Select(item => item.FullName), StringComparer.Ordinal),
                    referenceType.AllInterfaces.Select(item => item.FullName).SequenceEqual(portableType.AllInterfaces.Select(item => item.FullName), StringComparer.Ordinal),
                    referenceType.Accessibility == portableType.Accessibility && referenceType.Abstract == portableType.Abstract && referenceType.Sealed == portableType.Sealed));
            }

            // Verify again before producing evidence; a concurrent source or binary change aborts the audit.
            foreach (var guard in guards)
            {
                ValidateFile(guard);
            }

            var report = new
            {
                SchemaVersion = 1,
                AuditKind = "Declared accessible signatures for HeaderedItemsControl and three FrameworkElement template methods only",
                Scope = "All accessible HeaderedItemsControl declarations; only ApplyTemplate, OnApplyTemplate and GetTemplateChild for FrameworkElement. Full encoded parameter/return types, parameter names/flags/default blobs, accessibility/static/virtual shape; ancestry and interfaces. No whole-FrameworkElement declaration audit.",
                Limitations = "No runtime execution, IL body inspection, platform behavior, dependency-property metadata/default values, attribute semantics, rendering/performance or WPF parity certification. Type names are compared independently of assembly scope for portable identity substitution; assembly/forwarding identities remain visible. Nullable/dynamic/tuple/custom-attribute annotations are not compared. Legacy name gaps use the prior inventory's accessible method/field-name scope, not full signatures. Existing controls remain partial even if their declaration sets match.",
                InputManifestPath = inputPath,
                InputManifestSha256 = Hash(inputPath),
                GuardedInputs = inputs,
                AssemblyMetadata = reference.Images.Concat(portable.Images).GroupBy(item => item.Path, StringComparer.Ordinal).Select(group => group.First().Identity).OrderBy(item => item.Path, StringComparer.Ordinal).ToArray(),
                Types = comparisons,
            };
            var reportJson = JsonSerializer.Serialize(report, JsonOptions) + Environment.NewLine;
            JsonObject? inventoryProposal = options.ProposeInventory ? BuildInventoryProposal(inputs.Inventory.Path, comparisons[0], reportPath, reportJson) : null;
            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(reportPath, reportJson);
            if (inventoryProposal is not null)
            {
                File.WriteAllText(inventoryProposalPath, inventoryProposal.ToJsonString(JsonOptions) + Environment.NewLine);
            }

            File.WriteAllText(receiptPath, JsonSerializer.Serialize(new
            {
                CompletedUtc = DateTimeOffset.UtcNow,
                InputManifestSha256 = Hash(inputPath),
                ReportPath = reportPath,
                ReportSha256 = Hash(reportPath),
                InventoryProposalPath = inventoryProposal is null ? null : inventoryProposalPath,
                InventoryProposalSha256 = inventoryProposal is null ? null : Hash(inventoryProposalPath),
                LoadedWpfExecutionAssembly = false,
                InvokedTargetMembers = false,
                BehaviorParityClaimed = false,
            }, JsonOptions) + Environment.NewLine);
            foreach (var comparison in comparisons)
            {
                Console.WriteLine($"{comparison.Type}: legacy missing names={comparison.MissingDeclaredMemberNames.Length}; missing exact declarations={comparison.MissingDeclaredSignatures.Length}; extra exact declarations={comparison.AdditionalDeclaredSignatures.Length}; ancestryMatch={comparison.AncestryNamesMatch}; interfacesMatch={comparison.InterfaceNamesMatch}; typeShapeMatch={comparison.TypeShapeMatches}");
            }

            Console.WriteLine($"Metadata report: {reportPath}");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Metadata audit failed: {exception.Message}");
            return 1;
        }
    }

    private static TypeDescription SelectTemplateMethods(TypeDescription type)
    {
        var methods = type.DeclaredMembers.Where(member => member.Kind == "method" && member.Name is "ApplyTemplate" or "OnApplyTemplate" or "GetTemplateChild").ToArray();
        if (methods.Length != 3)
        {
            throw new InvalidDataException("Exactly three declared FrameworkElement template methods are required.");
        }

        return type with { DeclaredMembers = methods, LegacyDeclaredMemberNames = methods.Select(member => member.Name).Order(StringComparer.Ordinal).ToArray() };
    }

    private static Options ParseArguments(string[] args)
    {
        string? inputs = null;
        string? output = null;
        var proposeInventory = false;
        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--inputs" when index + 1 < args.Length:
                    inputs = args[++index];
                    break;
                case "--output-directory" when index + 1 < args.Length:
                    output = args[++index];
                    break;
                case "--propose-inventory":
                    proposeInventory = true;
                    break;
                default:
                    throw new ArgumentException("Usage: --inputs MANIFEST --output-directory DIRECTORY [--propose-inventory]");
            }
        }

        return new(inputs ?? throw new ArgumentException("--inputs is required."), output ?? throw new ArgumentException("--output-directory is required."), proposeInventory);
    }

    private static void ValidateFile(FileGuard guard)
    {
        var info = new FileInfo(guard.Path);
        if (!info.Exists || info.Length != guard.Bytes || !string.Equals(Hash(guard.Path), guard.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Guarded input changed or is missing: {guard.Path}");
        }
    }

    internal static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static JsonObject BuildInventoryProposal(string inputPath, TypeComparison comparison, string reportPath, string reportJson)
    {
        var inventory = JsonNode.Parse(File.ReadAllText(inputPath)) as JsonObject ?? throw new InvalidDataException("Inventory must be a JSON object.");
        var controls = inventory["controls"] as JsonArray ?? throw new InvalidDataException("Inventory controls must be a JSON array.");
        var matches = controls.OfType<JsonObject>().Where(control => control["type"]?.GetValue<string>() == comparison.Type).ToArray();
        if (matches.Length != 1)
        {
            throw new InvalidDataException("Inventory must contain exactly one HeaderedItemsControl entry.");
        }

        var control = matches[0];
        if (comparison.Type != "System.Windows.Controls.HeaderedItemsControl" || comparison.Portable.Accessibility != "public")
        {
            throw new InvalidDataException("Only an actual public HeaderedItemsControl declaration can update this inventory proposal.");
        }

        var priorStatus = control["status"]?.GetValue<string>();
        if (priorStatus is not ("missing" or "partial"))
        {
            throw new InvalidDataException("HeaderedItemsControl must transition from missing to partial or remain partial; no complete status is inferred.");
        }

        control["status"] = "partial";
        // Recount only after this one row changes; existing media evidence and every other row remain intact.
        var statuses = controls.OfType<JsonObject>().Select(item => item["status"]?.GetValue<string>()).ToArray();
        if (statuses.Length != controls.Count || statuses.Any(status => status is not ("partial" or "missing" or "complete")))
        {
            throw new InvalidDataException("Inventory status values are outside the audited catalog schema.");
        }

        inventory["controlTypeCount"] = controls.Count;
        inventory["partialTypeCount"] = statuses.Count(status => status == "partial");
        inventory["missingTypeCount"] = statuses.Count(status => status == "missing");
        inventory["implementedTypeCount"] = statuses.Count(status => status == "complete");
        control["referenceDeclaredPublicMemberCount"] = comparison.Reference.LegacyDeclaredMemberNames.Length;
        control["missingDeclaredMemberNames"] = JsonSerializer.SerializeToNode(comparison.MissingDeclaredMemberNames, JsonOptions);
        control["declaredMemberAuditStatus"] = "executed; metadata-only declared accessible method/field-name and signature audit; behavior remains partial";
        control["declaredSignatureAudit"] = JsonSerializer.SerializeToNode(new
        {
            ReportPath = reportPath,
            ReportSha256 = Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(reportJson))),
            ReferenceDeclaredSignatureCount = comparison.Reference.DeclaredMembers.Length,
            PortableDeclaredSignatureCount = comparison.Portable.DeclaredMembers.Length,
            MissingDeclaredSignatures = comparison.MissingDeclaredSignatures.Select(member => member.Signature).ToArray(),
            AdditionalDeclaredSignatures = comparison.AdditionalDeclaredSignatures.Select(member => member.Signature).ToArray(),
            comparison.AncestryNamesMatch,
            comparison.InterfaceNamesMatch,
            comparison.TypeShapeMatches,
            ReferenceAncestry = comparison.Reference.Ancestry,
            PortableAncestry = comparison.Portable.Ancestry,
            ReferenceInterfaces = comparison.Reference.AllInterfaces,
            PortableInterfaces = comparison.Portable.AllInterfaces,
            Scope = "Accessible declaration metadata only; parameter names and flags included; no behavior, property defaults, rendering, platform or performance certification.",
        }, JsonOptions);
        return inventory;
    }

    private sealed record Options(string Inputs, string OutputDirectory, bool ProposeInventory);
}

[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812",
    Justification = "System.Text.Json instantiates this nested input-manifest record during JsonSerializer.Deserialize<AuditInputs>; Main validates every deserialized file guard.")]
internal sealed record FileGuard(string Path, string Sha256, long Bytes);
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812",
    Justification = "System.Text.Json instantiates these nested AuditInputs.Assemblies records during input-manifest deserialization; they preserve the reviewed metadata roles and file guards.")]
internal sealed record AssemblyGuard(string Role, bool RequireReferenceAssembly, FileGuard File);
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Performance",
    "CA1812",
    Justification = "Main explicitly calls JsonSerializer.Deserialize<AuditInputs> to instantiate the reviewed input-manifest record; a direct new expression is intentionally unnecessary.")]
internal sealed record AuditInputs(int SchemaVersion, string[] TargetTypes, AssemblyGuard[] Assemblies, FileGuard[] SourceEvidence, FileGuard Inventory, string FrameworkReferenceDirectory);
internal sealed record AssemblyIdentity(string Path, string Name, string Version, string PublicKeyHex, string ModuleVersionId, bool ReferenceAssembly, bool MetadataOnlyForwardingFacade);
internal sealed record TypeIdentity(string FullName, string Assembly);
internal sealed record TypeReferenceInfo(string FullName, string Assembly, bool Resolved, bool? Public);
internal sealed record ParameterInfo(int Sequence, string Name, string Type, string MetadataFlags, ConstantInfo? DefaultValue);
internal sealed record ConstantInfo(string TypeCode, string BlobHex);
internal sealed record GenericParameterInfo(int Index, string Name, string MetadataFlags, string[] Constraints);
internal sealed record AccessorInfo(string Operation, string MethodName, string Accessibility, bool Static);
internal sealed record ApiMember(string Kind, string Name, string Signature, string ComparisonKey, string Accessibility, bool Static, string MetadataFlags, string Type, ParameterInfo[] Parameters, AccessorInfo[] Accessors, GenericParameterInfo[] GenericParameters, ConstantInfo? Constant);
internal sealed record TypeDescription(string FullName, AssemblyIdentity Assembly, string Accessibility, bool Abstract, bool Sealed, TypeReferenceInfo? BaseType, TypeReferenceInfo[] Ancestry, TypeReferenceInfo[] DeclaredInterfaces, TypeReferenceInfo[] AllInterfaces, ApiMember[] DeclaredMembers, string[] LegacyDeclaredMemberNames);
internal sealed record TypeComparison(string Type, TypeDescription Reference, TypeDescription Portable, string[] MissingDeclaredMemberNames, ApiMember[] MissingDeclaredSignatures, ApiMember[] AdditionalDeclaredSignatures, bool AncestryNamesMatch, bool InterfaceNamesMatch, bool TypeShapeMatches);

internal sealed class MetadataImage : IDisposable
{
    private readonly FileStream _stream;
    private readonly PEReader _pe;

    internal MetadataImage(AssemblyGuard guard, string frameworkReferenceDirectory)
    {
        Path = System.IO.Path.GetFullPath(guard.File.Path);
        _stream = File.OpenRead(Path);
        _pe = new(_stream, PEStreamOptions.LeaveOpen);
        try
        {
            if (!_pe.HasMetadata)
            {
                throw new InvalidDataException($"PE has no CLR metadata: {Path}");
            }

            Reader = _pe.GetMetadataReader();
            if (!Reader.IsAssembly)
            {
                throw new InvalidDataException($"A CLR assembly is required: {Path}");
            }

            var assembly = Reader.GetAssemblyDefinition();
            Name = Reader.GetString(assembly.Name);
            var reference = assembly.GetCustomAttributes().Any(handle => IsReferenceAssemblyAttribute(Reader.GetCustomAttribute(handle).Constructor));
            // The four WPF references still require the attribute. Only a SHA-pinned
            // framework reference-pack facade can use the body-free forwarding alternative.
            var forwardingFacade = !reference
                && guard.Role == "framework"
                && string.Equals(System.IO.Path.GetDirectoryName(Path), frameworkReferenceDirectory, StringComparison.Ordinal)
                && IsMetadataOnlyForwardingFacade();
            if (guard.RequireReferenceAssembly && !reference && !forwardingFacade)
            {
                throw new InvalidDataException($"Input lacks ReferenceAssemblyAttribute and is not an admitted pinned framework forwarding facade: {Path}");
            }

            Identity = new(Path, Name, assembly.Version.ToString(), Convert.ToHexString(Reader.GetBlobBytes(assembly.PublicKey)), Reader.GetGuid(Reader.GetModuleDefinition().Mvid).ToString(), reference, forwardingFacade);
        }
        catch
        {
            _pe.Dispose();
            _stream.Dispose();
            throw;
        }
    }

    internal string Path { get; }
    internal string Name { get; }
    internal MetadataReader Reader { get; }
    internal AssemblyIdentity Identity { get; }

    public void Dispose()
    {
        _pe.Dispose();
        _stream.Dispose();
    }

    private bool IsMetadataOnlyForwardingFacade()
    {
        // No method body, IL stream or implementation is read. Zero MethodDef rows
        // is stronger than checking that declared methods have zero body RVAs.
        if (Reader.TypeDefinitions.Count != 1 || Reader.MethodDefinitions.Count != 0
            || Reader.FieldDefinitions.Count != 0 || Reader.ExportedTypes.Count == 0)
        {
            return false;
        }

        var module = Reader.GetTypeDefinition(Reader.TypeDefinitions.First());
        if (Reader.GetString(module.Name) != "<Module>" || Reader.GetString(module.Namespace).Length != 0
            || !module.BaseType.IsNil)
        {
            return false;
        }

        foreach (var handle in Reader.ExportedTypes)
        {
            if (!IsGenuineTypeForward(handle, new HashSet<ExportedTypeHandle>()))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsGenuineTypeForward(ExportedTypeHandle handle, HashSet<ExportedTypeHandle> seen)
    {
        if (!seen.Add(handle))
        {
            return false;
        }

        var type = Reader.GetExportedType(handle);
        if (type.Implementation.Kind == HandleKind.AssemblyReference)
        {
            return type.IsForwarder;
        }

        // Nested exported types inherit their outer type's forwarding destination.
        return type.Implementation.Kind == HandleKind.ExportedType
            && IsGenuineTypeForward((ExportedTypeHandle)type.Implementation, seen);
    }

    private bool IsReferenceAssemblyAttribute(EntityHandle constructor)
    {
        if (constructor.Kind == HandleKind.MethodDefinition)
        {
            return Names.DefinitionName(Reader, Reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType()) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute";
        }

        if (constructor.Kind != HandleKind.MemberReference)
        {
            return false;
        }

        var parent = Reader.GetMemberReference((MemberReferenceHandle)constructor).Parent;
        return parent.Kind == HandleKind.TypeReference && Names.ReferenceName(Reader, (TypeReferenceHandle)parent) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute";
    }
}

internal sealed class MetadataUniverse : IDisposable
{
    private readonly List<MetadataImage> _images = [];
    private readonly Dictionary<TypeIdentity, (MetadataImage Image, TypeDefinitionHandle Handle)> _definitions = [];
    private readonly Dictionary<TypeIdentity, TypeIdentity> _forwarders = [];
    private readonly SignatureNames _signatures = new();

    internal MetadataUniverse(IEnumerable<AssemblyGuard> inputs, string frameworkReferenceDirectory)
    {
        try
        {
            foreach (var input in inputs)
            {
                var image = new MetadataImage(input, frameworkReferenceDirectory);
                _images.Add(image);
                foreach (var handle in image.Reader.TypeDefinitions)
                {
                    var key = new TypeIdentity(Names.DefinitionName(image.Reader, handle), image.Name);
                    if (!_definitions.TryAdd(key, (image, handle)))
                    {
                        throw new InvalidDataException($"Duplicate definition for {key.FullName} in {key.Assembly}.");
                    }
                }

                foreach (var handle in image.Reader.ExportedTypes)
                {
                    var exported = image.Reader.GetExportedType(handle);
                    if (exported.Implementation.Kind == HandleKind.AssemblyReference)
                    {
                        var fullName = Names.Qualified(image.Reader.GetString(exported.Namespace), image.Reader.GetString(exported.Name));
                        var destination = image.Reader.GetAssemblyReference((AssemblyReferenceHandle)exported.Implementation);
                        _forwarders[new(fullName, image.Name)] = new(fullName, image.Reader.GetString(destination.Name));
                    }
                }
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    internal IReadOnlyList<MetadataImage> Images => _images;

    public void Dispose()
    {
        foreach (var image in _images)
        {
            image.Dispose();
        }

        _images.Clear();
    }

    internal TypeDescription DescribeTarget(string name)
    {
        var targets = _definitions.Where(pair => pair.Key.FullName == name).ToArray();
        if (targets.Length != 1)
        {
            throw new InvalidDataException($"Expected one definition for requested type {name}; found {targets.Length}.");
        }

        var (image, handle) = targets[0].Value;
        var definition = image.Reader.GetTypeDefinition(handle);
        var ancestry = new List<TypeReferenceInfo>();
        var ancestryDefinitions = new List<(MetadataImage Image, TypeDefinitionHandle Handle)> { (image, handle) };
        var visited = new HashSet<TypeIdentity>();
        var cursor = EntityIdentity(image, definition.BaseType);
        while (cursor is not null)
        {
            if (!visited.Add(cursor))
            {
                throw new InvalidDataException($"Ancestry cycle at {cursor.FullName}.");
            }

            if (!TryResolve(cursor, out var ancestor))
            {
                throw new InvalidDataException($"Unresolved ancestor {cursor.FullName} [{cursor.Assembly}]; add its reference metadata to guarded inputs.");
            }

            ancestry.Add(ReferenceInfo(cursor));
            ancestryDefinitions.Add(ancestor);
            cursor = EntityIdentity(ancestor.Image, ancestor.Image.Reader.GetTypeDefinition(ancestor.Handle).BaseType);
        }

        var declaredInterfaces = definition.GetInterfaceImplementations().Select(item => EntityIdentity(image, image.Reader.GetInterfaceImplementation(item).Interface) ?? throw new InvalidDataException("Nil interface.")).Select(ReferenceInfo).OrderBy(item => item.FullName, StringComparer.Ordinal).ToArray();
        var interfaces = new Dictionary<string, TypeReferenceInfo>(StringComparer.Ordinal);
        foreach (var owner in ancestryDefinitions)
        {
            GatherInterfaces(owner.Image, owner.Handle, interfaces, new HashSet<TypeIdentity>());
        }

        var members = Members(image, definition).OrderBy(member => member.Kind, StringComparer.Ordinal).ThenBy(member => member.ComparisonKey, StringComparer.Ordinal).ToArray();
        var legacyNames = members.Where(member => member.Kind is "method" or "constructor" or "field").Select(member => member.Name).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return new(name, image.Identity, Visibility(definition.Attributes), (definition.Attributes & TypeAttributes.Abstract) != 0, (definition.Attributes & TypeAttributes.Sealed) != 0, definition.BaseType.IsNil ? null : ReferenceInfo(EntityIdentity(image, definition.BaseType)!), ancestry.ToArray(), declaredInterfaces, interfaces.Values.OrderBy(item => item.FullName, StringComparer.Ordinal).ToArray(), members, legacyNames);
    }

    private void GatherInterfaces(MetadataImage image, TypeDefinitionHandle handle, Dictionary<string, TypeReferenceInfo> result, HashSet<TypeIdentity> seen)
    {
        foreach (var implementation in image.Reader.GetTypeDefinition(handle).GetInterfaceImplementations())
        {
            var key = EntityIdentity(image, image.Reader.GetInterfaceImplementation(implementation).Interface) ?? throw new InvalidDataException("Nil interface identity.");
            if (!seen.Add(key))
            {
                continue;
            }

            var info = ReferenceInfo(key);
            result.TryAdd(info.FullName, info);
            if (!TryResolve(key, out var type))
            {
                throw new InvalidDataException($"Unresolved interface {key.FullName} [{key.Assembly}]; add its reference metadata to guarded inputs.");
            }

            GatherInterfaces(type.Image, type.Handle, result, seen);
        }
    }

    private TypeReferenceInfo ReferenceInfo(TypeIdentity key)
    {
        if (!TryResolve(key, out var resolved))
        {
            return new(key.FullName, key.Assembly, false, null);
        }

        var visibility = resolved.Image.Reader.GetTypeDefinition(resolved.Handle).Attributes & TypeAttributes.VisibilityMask;
        return new(key.FullName, key.Assembly, true, visibility is TypeAttributes.Public or TypeAttributes.NestedPublic);
    }

    private bool TryResolve(TypeIdentity key, out (MetadataImage Image, TypeDefinitionHandle Handle) result)
    {
        var seen = new HashSet<TypeIdentity>();
        while (seen.Add(key))
        {
            if (_definitions.TryGetValue(key, out result))
            {
                return true;
            }

            if (!_forwarders.TryGetValue(key, out var destination))
            {
                break;
            }

            key = destination;
        }

        result = default;
        return false;
    }

    private TypeIdentity? EntityIdentity(MetadataImage image, EntityHandle handle)
    {
        if (handle.IsNil)
        {
            return null;
        }

        if (handle.Kind == HandleKind.TypeDefinition)
        {
            return new(Names.DefinitionName(image.Reader, (TypeDefinitionHandle)handle), image.Name);
        }

        if (handle.Kind == HandleKind.TypeReference)
        {
            var type = image.Reader.GetTypeReference((TypeReferenceHandle)handle);
            var scope = type.ResolutionScope;
            while (scope.Kind == HandleKind.TypeReference)
            {
                scope = image.Reader.GetTypeReference((TypeReferenceHandle)scope).ResolutionScope;
            }

            var assembly = scope.Kind == HandleKind.AssemblyReference ? image.Reader.GetString(image.Reader.GetAssemblyReference((AssemblyReferenceHandle)scope).Name) : image.Name;
            return new(Names.ReferenceName(image.Reader, (TypeReferenceHandle)handle), assembly);
        }

        throw new InvalidDataException($"Unexpected generic/specification ancestry or interface handle ({handle.Kind}); audit must add explicit generic identity resolution before claiming completeness.");
    }

    private IEnumerable<ApiMember> Members(MetadataImage image, TypeDefinition definition)
    {
        var reader = image.Reader;
        foreach (var handle in definition.GetMethods())
        {
            var method = reader.GetMethodDefinition(handle);
            if (!Accessible(method.Attributes))
            {
                continue;
            }

            var name = reader.GetString(method.Name);
            var decoded = method.DecodeSignature(_signatures, (object?)null);
            var metadataParameters = method.GetParameters().Select(reader.GetParameter).ToDictionary(parameter => (int)parameter.SequenceNumber);
            var parameters = new List<ParameterInfo>();
            for (var index = 0; index < decoded.ParameterTypes.Length; index++)
            {
                var sequence = index + 1;
                var hasMetadata = metadataParameters.TryGetValue(sequence, out var parameter);
                parameters.Add(new(sequence, hasMetadata ? reader.GetString(parameter.Name) : "", decoded.ParameterTypes[index], hasMetadata ? parameter.Attributes.ToString() : "None", hasMetadata ? Constant(reader, parameter.GetDefaultValue()) : null));
            }

            var generics = method.GetGenericParameters().Select(item =>
            {
                var generic = reader.GetGenericParameter(item);
                return new GenericParameterInfo(generic.Index, reader.GetString(generic.Name), generic.Attributes.ToString(), generic.GetConstraints().Select(constraint => DecodeEntityType(reader, reader.GetGenericParameterConstraint(constraint).Type)).Order(StringComparer.Ordinal).ToArray());
            }).ToArray();
            var access = Visibility(method.Attributes);
            var isStatic = (method.Attributes & MethodAttributes.Static) != 0;
            var shape = method.Attributes & (MethodAttributes.Abstract | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.NewSlot);
            var parameterSignature = string.Join(", ", parameters.Select(parameter => $"{parameter.Type} {parameter.Name} [{parameter.MetadataFlags}]" + (parameter.DefaultValue is null ? "" : $" = {parameter.DefaultValue.TypeCode}:0x{parameter.DefaultValue.BlobHex}")));
            var genericSignature = string.Join(", ", generics.Select(generic => $"!!{generic.Index}:{generic.Name}[{generic.MetadataFlags}]({string.Join("&", generic.Constraints)})"));
            var returnFlags = metadataParameters.TryGetValue(0, out var returned) ? returned.Attributes.ToString() : "None";
            var signature = $"{access} {(isStatic ? "static" : "instance")} [{(shape == 0 ? "none" : shape.ToString())}] {decoded.Header.CallingConvention}[header=0x{decoded.Header.RawValue:X2}] {decoded.ReturnType} [{returnFlags}] {name}{(generics.Length == 0 ? "" : "<" + genericSignature + ">")}({parameterSignature}) [required={decoded.RequiredParameterCount}]";
            yield return new(name == ".ctor" ? "constructor" : "method", name, signature, signature, access, isStatic, method.Attributes.ToString(), decoded.ReturnType, parameters.ToArray(), [], generics, null);
        }

        foreach (var handle in definition.GetFields())
        {
            var field = reader.GetFieldDefinition(handle);
            if (!Accessible(field.Attributes))
            {
                continue;
            }

            var name = reader.GetString(field.Name);
            var type = field.DecodeSignature(_signatures, (object?)null);
            var access = Visibility(field.Attributes);
            var isStatic = (field.Attributes & FieldAttributes.Static) != 0;
            var constant = Constant(reader, field.GetDefaultValue());
            var shape = field.Attributes & (FieldAttributes.InitOnly | FieldAttributes.Literal);
            var signature = $"{access} {(isStatic ? "static" : "instance")} [{(shape == 0 ? "none" : shape.ToString())}] {type} {name}" + (constant is null ? "" : $" = {constant.TypeCode}:0x{constant.BlobHex}");
            yield return new("field", name, signature, signature, access, isStatic, field.Attributes.ToString(), type, [], [], [], constant);
        }

        foreach (var handle in definition.GetProperties())
        {
            var property = reader.GetPropertyDefinition(handle);
            var accessorHandles = property.GetAccessors();
            var accessors = Accessors(reader, [("get", accessorHandles.Getter), ("set", accessorHandles.Setter)]);
            if (accessors.Length == 0)
            {
                continue;
            }

            var decoded = property.DecodeSignature(_signatures, (object?)null);
            var name = reader.GetString(property.Name);
            var signature = $"property {decoded.ReturnType} {name}({string.Join(", ", decoded.ParameterTypes)}) {{ {string.Join("; ", accessors.Select(AccessorSignature))} }}";
            yield return new("property", name, signature, signature, string.Join("/", accessors.Select(accessor => accessor.Accessibility).Distinct(StringComparer.Ordinal)), accessors.All(accessor => accessor.Static), property.Attributes.ToString(), decoded.ReturnType, decoded.ParameterTypes.Select((type, index) => new ParameterInfo(index + 1, "", type, "PropertySignature", null)).ToArray(), accessors, [], Constant(reader, property.GetDefaultValue()));
        }

        foreach (var handle in definition.GetEvents())
        {
            var eventDefinition = reader.GetEventDefinition(handle);
            var accessorHandles = eventDefinition.GetAccessors();
            var accessors = Accessors(reader, [("add", accessorHandles.Adder), ("remove", accessorHandles.Remover), ("raise", accessorHandles.Raiser)]);
            if (accessors.Length == 0)
            {
                continue;
            }

            var name = reader.GetString(eventDefinition.Name);
            var type = DecodeEntityType(reader, eventDefinition.Type);
            var signature = $"event {type} {name} {{ {string.Join("; ", accessors.Select(AccessorSignature))} }}";
            yield return new("event", name, signature, signature, string.Join("/", accessors.Select(accessor => accessor.Accessibility).Distinct(StringComparer.Ordinal)), accessors.All(accessor => accessor.Static), eventDefinition.Attributes.ToString(), type, [], accessors, [], null);
        }
    }

    private string DecodeEntityType(MetadataReader reader, EntityHandle type) => type.Kind switch
    {
        HandleKind.TypeDefinition => _signatures.GetTypeFromDefinition(reader, (TypeDefinitionHandle)type, 0),
        HandleKind.TypeReference => _signatures.GetTypeFromReference(reader, (TypeReferenceHandle)type, 0),
        HandleKind.TypeSpecification => _signatures.GetTypeFromSpecification(reader, null, (TypeSpecificationHandle)type, 0),
        _ => throw new InvalidDataException($"Unsupported signature type handle {type.Kind}."),
    };

    private static AccessorInfo[] Accessors(MetadataReader reader, (string Operation, MethodDefinitionHandle Handle)[] values)
    {
        var accessors = new List<AccessorInfo>();
        foreach (var (operation, handle) in values)
        {
            if (handle.IsNil)
            {
                continue;
            }

            var method = reader.GetMethodDefinition(handle);
            // Preserve both public and non-public accessor visibility when at least one is accessible.
            accessors.Add(new(operation, reader.GetString(method.Name), Visibility(method.Attributes), (method.Attributes & MethodAttributes.Static) != 0));
        }

        return accessors.Any(accessor => accessor.Accessibility is "public" or "protected" or "protected internal") ? accessors.ToArray() : [];
    }

    private static string AccessorSignature(AccessorInfo accessor) => $"{accessor.Operation}: {accessor.Accessibility} {(accessor.Static ? "static" : "instance")}";
    private static ConstantInfo? Constant(MetadataReader reader, ConstantHandle handle) => handle.IsNil ? null : new(reader.GetConstant(handle).TypeCode.ToString(), Convert.ToHexString(reader.GetBlobBytes(reader.GetConstant(handle).Value)));
    private static bool Accessible(MethodAttributes attributes) => (attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
    private static bool Accessible(FieldAttributes attributes) => (attributes & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem;
    private static string Visibility(MethodAttributes attributes) => (attributes & MethodAttributes.MemberAccessMask) switch
    {
        MethodAttributes.Public => "public", MethodAttributes.Family => "protected", MethodAttributes.FamORAssem => "protected internal", MethodAttributes.FamANDAssem => "private protected", MethodAttributes.Assembly => "internal", MethodAttributes.Private => "private", _ => "private scope",
    };
    private static string Visibility(FieldAttributes attributes) => (attributes & FieldAttributes.FieldAccessMask) switch
    {
        FieldAttributes.Public => "public", FieldAttributes.Family => "protected", FieldAttributes.FamORAssem => "protected internal", FieldAttributes.FamANDAssem => "private protected", FieldAttributes.Assembly => "internal", FieldAttributes.Private => "private", _ => "private scope",
    };
    private static string Visibility(TypeAttributes attributes) => (attributes & TypeAttributes.VisibilityMask) switch
    {
        TypeAttributes.Public or TypeAttributes.NestedPublic => "public", TypeAttributes.NestedFamily => "protected", TypeAttributes.NestedFamORAssem => "protected internal", _ => "non-public",
    };
}

internal static class Names
{
    internal static string Qualified(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
    internal static string DefinitionName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        var type = reader.GetTypeDefinition(handle);
        var parent = type.GetDeclaringType();
        return parent.IsNil ? Qualified(reader.GetString(type.Namespace), reader.GetString(type.Name)) : DefinitionName(reader, parent) + "+" + reader.GetString(type.Name);
    }

    internal static string ReferenceName(MetadataReader reader, TypeReferenceHandle handle)
    {
        var type = reader.GetTypeReference(handle);
        return type.ResolutionScope.Kind == HandleKind.TypeReference ? ReferenceName(reader, (TypeReferenceHandle)type.ResolutionScope) + "+" + reader.GetString(type.Name) : Qualified(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }
}

internal sealed class SignatureNames : ISignatureTypeProvider<string, object?>
{
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + (shape.Rank == 1 ? "*" : new string(',', shape.Rank - 1)) + "]{sizes=" + string.Join(",", shape.Sizes) + ";lower=" + string.Join(",", shape.LowerBounds) + "}";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => $"delegate*[{signature.Header.CallingConvention}]<{string.Join(",", signature.ParameterTypes.Append(signature.ReturnType))}>";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => $"{unmodifiedType} {(isRequired ? "modreq" : "modopt")}({modifier})";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Void => "System.Void", PrimitiveTypeCode.Boolean => "System.Boolean", PrimitiveTypeCode.Char => "System.Char", PrimitiveTypeCode.SByte => "System.SByte", PrimitiveTypeCode.Byte => "System.Byte", PrimitiveTypeCode.Int16 => "System.Int16", PrimitiveTypeCode.UInt16 => "System.UInt16", PrimitiveTypeCode.Int32 => "System.Int32", PrimitiveTypeCode.UInt32 => "System.UInt32", PrimitiveTypeCode.Int64 => "System.Int64", PrimitiveTypeCode.UInt64 => "System.UInt64", PrimitiveTypeCode.Single => "System.Single", PrimitiveTypeCode.Double => "System.Double", PrimitiveTypeCode.String => "System.String", PrimitiveTypeCode.IntPtr => "System.IntPtr", PrimitiveTypeCode.UIntPtr => "System.UIntPtr", PrimitiveTypeCode.Object => "System.Object", PrimitiveTypeCode.TypedReference => "System.TypedReference", _ => throw new InvalidDataException($"Unknown primitive type code {typeCode}."),
    };
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => EncodedNamedType(Names.DefinitionName(reader, handle), rawTypeKind);
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => EncodedNamedType(Names.ReferenceName(reader, handle), rawTypeKind);
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    private static string EncodedNamedType(string name, byte kind) => kind switch
    {
        (byte)SignatureTypeKind.Class => "class " + name,
        (byte)SignatureTypeKind.ValueType => "valuetype " + name,
        _ => name,
    };
}

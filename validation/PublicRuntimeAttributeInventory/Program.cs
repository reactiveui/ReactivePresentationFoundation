using System.Collections.Immutable;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

// SOURCE ONLY: not compiled or run. Root must review before any metadata read.
internal static class Program
{
    private const string Package = "/dev/shm/rpf-namespace-oracle-feasibility/acquisition/microsoft.windowsdesktop.app.runtime.win-x64.10.0.13.nupkg";
    private const string PackageHash = "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2";
    private const string RefDirectory = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
    private const int MaxAssetBytes = 64 * 1024 * 1024;
    private const int MaxBlobBytes = 1024 * 1024;
    private static readonly string[] Assets = ["WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml"];
    private static readonly Dictionary<string, string> ReferenceHashes = new(StringComparer.Ordinal)
    {
        ["WindowsBase"] = "f1d0d54f72c01996d00c3b2705af5a43640e011b109b058430995c44c58a732c",
        ["PresentationCore"] = "bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5",
        ["PresentationFramework"] = "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8",
        ["System.Xaml"] = "84ed34ca62f1121c29d608f5907648a06150f24037b054db562f6b9ec013990f",
    };
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3 || args[0] is not ("preflight" or "scan"))
                throw new ArgumentException("Use preflight|scan NEW_OUTPUT_DIRECTORY ASSET[,ASSET]. Only four frozen asset names accepted.");
            var selected = args[2].Split(',');
            if (selected.Length == 0 || selected.Distinct(StringComparer.Ordinal).Count() != selected.Length || selected.Any(name => !Assets.Contains(name, StringComparer.Ordinal)))
                throw new ArgumentException("Selection must be unique exact frozen asset names.");
            var destination = Path.GetFullPath(args[1]);
            if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("Output must be a new directory.");
            if (Hash(Package) != PackageHash) throw new InvalidDataException("Official package hash mismatch; no fallback permitted.");
            using var zip = ZipFile.OpenRead(Package);
            var pairs = new List<(Image Runtime, Image Reference)>();
            try
            {
                // Complete selected preflight BEFORE creating outputs/scanning declarations.
                foreach (var name in selected.Order(StringComparer.Ordinal))
                {
                    var member = $"runtimes/win-x64/lib/net10.0/{name}.dll";
                    var entry = zip.Entries.Single(value => value.FullName == member);
                    if (entry.Length is <= 0 or > MaxAssetBytes) throw new InvalidDataException("Asset exceeds bound.");
                    using var input = entry.Open();
                    using var memory = new MemoryStream();
                    var buffer = new byte[65536];
                    int read;
                    while ((read = input.Read(buffer)) != 0)
                    {
                        if (memory.Length + read > MaxAssetBytes) throw new InvalidDataException("Decompressed asset exceeds bound.");
                        memory.Write(buffer, 0, read);
                    }
                    if (memory.Length != entry.Length || memory.Length > MaxAssetBytes) throw new InvalidDataException("Asset length mismatch.");
                    var runtime = new Image(memory.ToArray(), member, false, name);
                    Image reference;
                    try
                    {
                        var referencePath = Path.Combine(RefDirectory, name + ".dll");
                        if (new FileInfo(referencePath).Length > MaxAssetBytes || Hash(referencePath) != ReferenceHashes[name])
                            throw new InvalidDataException("Pinned public reference length/hash mismatch.");
                        reference = new Image(File.ReadAllBytes(referencePath), referencePath, true, name);
                    }
                    catch { runtime.Dispose(); throw; }
                    pairs.Add((runtime, reference));
                }
                Directory.CreateDirectory(destination);
                Write(Path.Combine(destination, "preflight.json"), new
                {
                    package = Package, packageSha256 = PackageHash,
                    pairs = pairs.Select(pair => new { runtime = pair.Runtime.Identity, reference = pair.Reference.Identity }),
                    scope = "Metadata only. Asset copy is bounded in-memory, no package extraction. Previous signature receipts remain authoritative; no revocation claim.",
                });
                if (args[0] == "preflight") return 0;
                var counts = new List<object>();
                foreach (var pair in pairs)
                {
                    var runtime = pair.Runtime.Scan();
                    var reference = pair.Reference.Scan();
                    var differences = runtime.Keys.Union(reference.Keys, StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(key =>
                    {
                        runtime.TryGetValue(key, out var left);
                        reference.TryGetValue(key, out var right);
                        var attributesEqual = left is not null && right is not null && left.Kind == right.Kind && JsonSerializer.Serialize(left.Attributes, Json) == JsonSerializer.Serialize(right.Attributes, Json);
                        var scopedSignatureEqual = left is not null && right is not null && left.ScopedSignature == right.ScopedSignature;
                        var accessorAssociationEqual = left is not null && right is not null && left.AccessorAssociation == right.AccessorAssociation;
                        return new { key, pairingProjection = "name-only declaration signature; not cross-assembly identity equality", attributesEqual, scopedSignatureEqual, accessorAssociationEqual,
                            kind = left is null ? "reference-only-declaration" : right is null ? "runtime-only-declaration" : !attributesEqual ? "declared-attribute-difference" : !scopedSignatureEqual ? "scoped-signature-difference" : !accessorAssociationEqual ? "accessor-association-difference" : "equal", runtime = left, reference = right };
                    }).Where(row => row.kind != "equal").ToArray();
                    WriteRows(Path.Combine(destination, pair.Runtime.Name + "-runtime.jsonl"), runtime.Values);
                    WriteRows(Path.Combine(destination, pair.Runtime.Name + "-reference.jsonl"), reference.Values);
                    WriteRows(Path.Combine(destination, pair.Runtime.Name + "-differences.jsonl"), differences);
                    WriteRows(Path.Combine(destination, pair.Runtime.Name + "-attribute-references.jsonl"),
                        runtime.Values.SelectMany(row => row.Attributes.Select(attribute => ReferenceRow("runtime", row.Key, attribute)))
                            .Concat(reference.Values.SelectMany(row => row.Attributes.Select(attribute => ReferenceRow("reference", row.Key, attribute)))));
                    Write(Path.Combine(destination, pair.Runtime.Name + "-transport-context.json"), new
                    {
                        runtime = pair.Runtime.TransportAttributes(), reference = pair.Reference.TransportAttributes(),
                        scope = "Declared assembly/module context only; never propagated onto public declarations.",
                    });
                    counts.Add(new
                    {
                        pair.Runtime.Name, runtimeDeclarations = runtime.Count, referenceDeclarations = reference.Count, differences = differences.Length,
                        runtimeUndecoded = runtime.Values.Sum(row => row.Attributes.Count(attribute => attribute.Unresolved is not null)),
                        referenceUndecoded = reference.Values.Sum(row => row.Attributes.Count(attribute => attribute.Unresolved is not null)),
                        runtimeExcluded = pair.Runtime.Exclusions, referenceExcluded = pair.Reference.Exclusions,
                    });
                }
                Write(Path.Combine(destination, "summary.json"), new
                {
                    selected, counts,
                    scope = "Declared custom attributes; not inherited/TypeDescriptor merged metadata, effective NRT, behavioral equivalence, or API parity percentages. Raw blobs retained. No normalization/filter.",
                    schemaLimit = "Enum-valued attributes without a public schema remain raw/unresolved; no private enum/constructor/schema traversal.",
                });
                return 0;
            }
            finally { foreach (var pair in pairs) { pair.Runtime.Dispose(); pair.Reference.Dispose(); } }
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new { error = error.GetType().FullName, error.Message }));
            return 1;
        }
    }

    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
    private static object ReferenceRow(string source, string declaration, AttributeRow attribute) => new
    {
        source, declaration, attribute.TypeNameReference, attribute.OwnerAssemblyScope, attribute.ConstructorReference, attribute.ScopedConstructorReference,
        attribute.Decoded, attribute.Unresolved,
        // These public attribute contracts accept an explicit string-or-Type dependency.
        explicitTypeNameArguments = attribute.TypeNameReference is "System.ComponentModel.TypeConverterAttribute" or "System.Windows.Markup.ValueSerializerAttribute" or "System.ComponentModel.Design.Serialization.DesignerSerializerAttribute",
        serializedAssemblyIdentity = attribute.TypeNameReference == "System.Runtime.CompilerServices.TypeForwardedFromAttribute",
        interpretation = "References only, never permission to inspect/construct converter or private target members. Exact decoded strings/Type names retained; no algorithm/availability inference.",
    };
    private static void Write<T>(string path, T value) { using var stream = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(stream, value, Json); }
    private static void WriteRows<T>(string path, IEnumerable<T> values)
    {
        using var output = new StreamWriter(new FileStream(path, FileMode.CreateNew));
        foreach (var value in values) output.WriteLine(JsonSerializer.Serialize(value, Json));
    }

    private sealed record Declaration(string Key, string Kind, string SignatureBlob, AttributeRow[] Attributes, string AccessorAssociation, string ScopedSignature);
    private sealed record AttributeRow(string TypeNameReference, string OwnerAssemblyScope, string ConstructorReference, string ScopedConstructorReference, string RawBlob, object? Decoded, string? Unresolved);

    private sealed class Image : IDisposable
    {
        private readonly MemoryStream _stream;
        private readonly PEReader _pe;
        private readonly MetadataReader _reader;
        private readonly Names _names;
        private readonly Names _scopedNames;
        private readonly Dictionary<TypeDefinitionHandle, bool> _visible = [];
        internal string Name { get; }
        internal object Identity { get; }
        internal Dictionary<string, int> Exclusions { get; } = new(StringComparer.Ordinal);

        internal Image(byte[] bytes, string path, bool reference, string expected)
        {
            if (bytes.Length > MaxAssetBytes) throw new InvalidDataException("Reference asset exceeds bound.");
            _stream = new(bytes, writable: false);
            _pe = new(_stream, PEStreamOptions.PrefetchMetadata);
            _reader = _pe.GetMetadataReader();
            _names = new(_reader);
            _scopedNames = new(_reader, scoped: true);
            var assembly = _reader.GetAssemblyDefinition();
            Name = _reader.GetString(assembly.Name);
            var token = Convert.ToHexStringLower(SHA1.HashData(_reader.GetBlobBytes(assembly.PublicKey)).TakeLast(8).Reverse().ToArray());
            var expectedToken = expected == "System.Xaml" ? "b77a5c561934e089" : "31bf3856ad364e35";
            var culture = assembly.Culture.IsNil ? "" : _reader.GetString(assembly.Culture);
            var isReference = assembly.GetCustomAttributes().Any(handle => Attribute(handle).TypeNameReference.EndsWith("System.Runtime.CompilerServices.ReferenceAssemblyAttribute", StringComparison.Ordinal));
            if (Name != expected || assembly.Version != new Version(10, 0, 0, 0) || culture.Length != 0 || token != expectedToken || isReference != reference)
                throw new InvalidDataException("Asset identity/reference provenance mismatch.");
            Identity = new { path, bytes = bytes.Length, sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)), name = Name, version = assembly.Version.ToString(), culture = "neutral", token, isReference };
        }

        internal SortedDictionary<string, Declaration> Scan()
        {
            var rows = new SortedDictionary<string, Declaration>(StringComparer.Ordinal);
            void Add(string key, string kind, CustomAttributeHandleCollection attributes, BlobHandle signature = default, string association = "", string scopedSignature = "")
            {
                var values = attributes.Select(Attribute).OrderBy(value => value.TypeNameReference, StringComparer.Ordinal).ThenBy(value => value.OwnerAssemblyScope, StringComparer.Ordinal).ThenBy(value => value.ConstructorReference, StringComparer.Ordinal).ThenBy(value => value.ScopedConstructorReference, StringComparer.Ordinal).ThenBy(value => value.RawBlob, StringComparer.Ordinal).ToArray();
                rows.Add(key, new(key, kind, signature.IsNil ? "" : Convert.ToHexStringLower(_reader.GetBlobBytes(signature)), values, association, scopedSignature));
            }
            foreach (var handle in _reader.TypeDefinitions)
            {
                var type = _reader.GetTypeDefinition(handle);
                if (!Visible(handle)) { Exclude("nonpublic-type"); continue; }
                var typeName = Name + "::" + _names.Type(handle);
                Add(typeName, "type", type.GetCustomAttributes(), scopedSignature: "base=" + (type.BaseType.IsNil ? "absent" : _scopedNames.Type(type.BaseType))
                    + ";interfaces=" + string.Join('|', type.GetInterfaceImplementations().Select(value => _scopedNames.Type(_reader.GetInterfaceImplementation(value).Interface))));
                Generic(typeName, type.GetGenericParameters());
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = _reader.GetMethodDefinition(methodHandle);
                    if (!Accessible(method.Attributes)) { Exclude("nonpublic-method-in-public-type"); continue; }
                    var signature = method.DecodeSignature(_names, (object?)null);
                    var key = typeName + "/method:" + _reader.GetString(method.Name) + "`" + signature.GenericParameterCount + "(" + string.Join(',', signature.ParameterTypes) + ")->" + signature.ReturnType + ";call=" + signature.Header.RawValue + ";required=" + signature.RequiredParameterCount;
                    Add(key, "method", method.GetCustomAttributes(), method.Signature, scopedSignature: FormatSignature(method.DecodeSignature(_scopedNames, (object?)null)));
                    Generic(key, method.GetGenericParameters());
                    foreach (var parameterHandle in method.GetParameters())
                    {
                        var parameter = _reader.GetParameter(parameterHandle);
                        Add(key + "/parameter:" + parameter.SequenceNumber, parameter.SequenceNumber == 0 ? "return" : "parameter", parameter.GetCustomAttributes());
                    }
                }
                foreach (var fieldHandle in type.GetFields())
                {
                    var field = _reader.GetFieldDefinition(fieldHandle);
                    if (!Accessible(field.Attributes)) { Exclude("nonpublic-field-in-public-type"); continue; }
                    Add(typeName + "/field:" + _reader.GetString(field.Name) + ":" + field.DecodeSignature(_names, (object?)null), "field", field.GetCustomAttributes(), field.Signature, scopedSignature: field.DecodeSignature(_scopedNames, (object?)null));
                }
                foreach (var propertyHandle in type.GetProperties())
                {
                    var property = _reader.GetPropertyDefinition(propertyHandle);
                    var accessors = property.GetAccessors();
                    if (!MethodVisible(accessors.Getter) && !MethodVisible(accessors.Setter) && !accessors.Others.Any(MethodVisible)) { Exclude("nonpublic-property"); continue; }
                    var signature = property.DecodeSignature(_names, (object?)null);
                    Add(typeName + "/property:" + _reader.GetString(property.Name) + "(" + string.Join(',', signature.ParameterTypes) + ")->" + signature.ReturnType, "property", property.GetCustomAttributes(), property.Signature,
                        "get=" + Accessor(accessors.Getter) + ";set=" + Accessor(accessors.Setter) + ";others=" + string.Join('|', accessors.Others.Select(Accessor)), FormatSignature(property.DecodeSignature(_scopedNames, (object?)null)));
                }
                foreach (var eventHandle in type.GetEvents())
                {
                    var value = _reader.GetEventDefinition(eventHandle);
                    var accessors = value.GetAccessors();
                    if (!MethodVisible(accessors.Adder) && !MethodVisible(accessors.Remover) && !MethodVisible(accessors.Raiser) && !accessors.Others.Any(MethodVisible)) { Exclude("nonpublic-event"); continue; }
                    Add(typeName + "/event:" + _reader.GetString(value.Name) + ":" + _names.Type(value.Type), "event", value.GetCustomAttributes(), scopedSignature: _scopedNames.Type(value.Type), association:
                        "add=" + Accessor(accessors.Adder) + ";remove=" + Accessor(accessors.Remover) + ";raise=" + Accessor(accessors.Raiser) + ";others=" + string.Join('|', accessors.Others.Select(Accessor)));
                }
            }
            foreach (var handle in _reader.ExportedTypes)
            {
                var type = _reader.GetExportedType(handle);
                if (!ExportVisible(handle)) { Exclude("nonpublic-export"); continue; }
                // Metadata only; raw export rows remain separate, never an empty TypeDef attribute set.
                var key = Name + "::export:" + ExportName(handle);
                rows.Add(key, new(key, "exported-type:" + type.Attributes + ":" + ExportTarget(handle), "", [], "", ExportTarget(handle)));
            }
            return rows;

            void Generic(string owner, GenericParameterHandleCollection handles)
            {
                foreach (var handle in handles)
                {
                    var parameter = _reader.GetGenericParameter(handle);
                    Add(owner + "/generic:" + parameter.Index, "generic-parameter", parameter.GetCustomAttributes());
                }
            }
        }

        internal object TransportAttributes() => new
        {
            assembly = _reader.GetAssemblyDefinition().GetCustomAttributes().Select(Attribute).ToArray(),
            module = _reader.GetModuleDefinition().GetCustomAttributes().Select(Attribute).ToArray(),
        };

        private static string FormatSignature(MethodSignature<string> signature) => "call=" + signature.Header.RawValue + ";generic=" + signature.GenericParameterCount
            + ";required=" + signature.RequiredParameterCount + "(" + string.Join(',', signature.ParameterTypes) + ")->" + signature.ReturnType;

        private string Accessor(MethodDefinitionHandle handle)
        {
            if (handle.IsNil) return "absent";
            var method = _reader.GetMethodDefinition(handle);
            if (!Accessible(method.Attributes)) return "nonpublic-schema-not-inspected";
            var signature = method.DecodeSignature(_names, (object?)null);
            return _reader.GetString(method.Name) + "`" + signature.GenericParameterCount + "(" + string.Join(',', signature.ParameterTypes) + ")->" + signature.ReturnType;
        }

        private AttributeRow Attribute(CustomAttributeHandle handle)
        {
            var attribute = _reader.GetCustomAttribute(handle);
            var bytes = _reader.GetBlobBytes(attribute.Value);
            if (bytes.Length > MaxBlobBytes) throw new InvalidDataException("Attribute blob exceeds bound.");
            string owner;
            string ownerScope;
            string constructor;
            string scopedConstructor;
            string? unavailable = null;
            if (attribute.Constructor.Kind == HandleKind.MemberReference)
            {
                var member = _reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                owner = _names.Type(member.Parent);
                ownerScope = _names.Scope(member.Parent);
                constructor = owner + "::" + _reader.GetString(member.Name) + "(" + string.Join(',', member.DecodeMethodSignature(_names, (object?)null).ParameterTypes) + ")";
                scopedConstructor = ownerScope + "::" + owner + "::" + _reader.GetString(member.Name) + ":" + FormatSignature(member.DecodeMethodSignature(_scopedNames, (object?)null));
            }
            else if (attribute.Constructor.Kind == HandleKind.MethodDefinition)
            {
                var method = _reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor);
                owner = _names.Type(method.GetDeclaringType());
                ownerScope = _names.Scope(method.GetDeclaringType());
                // Read access flags/declaring type only before excluding private/internal schemas.
                if (!Accessible(method.Attributes) || !Visible(method.GetDeclaringType()))
                {
                    constructor = owner + "::<nonpublic-schema-not-inspected>";
                    scopedConstructor = ownerScope + "::" + constructor;
                    unavailable = "Constructor/type is nonpublic; only its referenced type name and raw attribute blob retained.";
                }
                else
                {
                    constructor = owner + "::" + _reader.GetString(method.Name) + "(" + string.Join(',', method.DecodeSignature(_names, (object?)null).ParameterTypes) + ")";
                    scopedConstructor = ownerScope + "::" + owner + "::" + _reader.GetString(method.Name) + ":" + FormatSignature(method.DecodeSignature(_scopedNames, (object?)null));
                }
            }
            else throw new BadImageFormatException("Unexpected attribute constructor handle.");
            object? decoded = null;
            if (unavailable is null)
            {
                try
                {
                    var value = attribute.DecodeValue(_names);
                    decoded = new
                    {
                        fixedArguments = value.FixedArguments.Select(Argument).ToArray(),
                        namedArguments = value.NamedArguments.Select(argument => new { kind = argument.Kind.ToString(), argument.Name, argument.Type, value = Value(argument.Value) }).ToArray(),
                    };
                }
                catch (Exception error) when (error is BadImageFormatException or NotSupportedException or InvalidOperationException)
                { unavailable = error.GetType().Name + ":" + error.Message; }
            }
            return new(owner, ownerScope, constructor, scopedConstructor, Convert.ToHexStringLower(bytes), decoded, unavailable);
        }

        private static object Argument(CustomAttributeTypedArgument<string> argument) => new { argument.Type, value = Value(argument.Value) };
        private static object? Value(object? value) => value is ImmutableArray<CustomAttributeTypedArgument<string>> array ? array.Select(Argument).ToArray() : value;
        private bool Visible(TypeDefinitionHandle handle)
        {
            if (_visible.TryGetValue(handle, out var found)) return found;
            var type = _reader.GetTypeDefinition(handle);
            var flags = type.Attributes & TypeAttributes.VisibilityMask;
            var parent = type.GetDeclaringType();
            var visible = parent.IsNil ? flags == TypeAttributes.Public : (flags is TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem) && Visible(parent);
            _visible.Add(handle, visible);
            return visible;
        }
        private bool MethodVisible(MethodDefinitionHandle handle) => !handle.IsNil && Accessible(_reader.GetMethodDefinition(handle).Attributes);
        private bool ExportVisible(ExportedTypeHandle handle)
        {
            var type = _reader.GetExportedType(handle);
            var flags = type.Attributes & TypeAttributes.VisibilityMask;
            return type.Implementation.Kind == HandleKind.ExportedType
                ? (flags is TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem) && ExportVisible((ExportedTypeHandle)type.Implementation)
                : flags == TypeAttributes.Public;
        }
        private string ExportName(ExportedTypeHandle handle)
        {
            var type = _reader.GetExportedType(handle);
            return type.Implementation.Kind == HandleKind.ExportedType
                ? ExportName((ExportedTypeHandle)type.Implementation) + "+" + _reader.GetString(type.Name)
                : _reader.GetString(type.Namespace) + "." + _reader.GetString(type.Name);
        }
        private string ExportTarget(ExportedTypeHandle handle)
        {
            var type = _reader.GetExportedType(handle);
            return type.Implementation.Kind == HandleKind.ExportedType ? ExportTarget((ExportedTypeHandle)type.Implementation) : _names.Scope(type.Implementation);
        }
        private static bool Accessible(MethodAttributes flags) => (flags & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
        private static bool Accessible(FieldAttributes flags) => (flags & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem;
        private void Exclude(string kind) => Exclusions[kind] = Exclusions.GetValueOrDefault(kind) + 1;
        public void Dispose() { _pe.Dispose(); _stream.Dispose(); }
    }

    private sealed class Names(MetadataReader reader, bool scoped = false) : ISignatureTypeProvider<string, object?>, ICustomAttributeTypeProvider<string>
    {
        internal string Scope(EntityHandle handle) => handle.Kind switch
        {
            HandleKind.TypeDefinition => LocalScope(),
            HandleKind.TypeReference => Scope(reader.GetTypeReference((TypeReferenceHandle)handle).ResolutionScope),
            HandleKind.AssemblyReference => AssemblyScope((AssemblyReferenceHandle)handle),
            HandleKind.ModuleDefinition => LocalScope() + "/module:" + reader.GetString(reader.GetModuleDefinition().Name),
            HandleKind.ModuleReference => "module-reference:" + reader.GetString(reader.GetModuleReference((ModuleReferenceHandle)handle).Name),
            HandleKind.AssemblyFile => "assembly-file:" + reader.GetString(reader.GetAssemblyFile((AssemblyFileHandle)handle).Name),
            _ => "unresolved-scope:" + handle.Kind,
        };
        private string LocalScope()
        {
            var assembly = reader.GetAssemblyDefinition();
            return "local:" + reader.GetString(assembly.Name) + ", Version=" + assembly.Version + ", Culture=" + (assembly.Culture.IsNil ? "neutral" : reader.GetString(assembly.Culture))
                + ", PublicKey=" + Convert.ToHexStringLower(reader.GetBlobBytes(assembly.PublicKey)) + ", Flags=" + assembly.Flags;
        }
        private string AssemblyScope(AssemblyReferenceHandle handle)
        {
            var value = reader.GetAssemblyReference(handle);
            return reader.GetString(value.Name) + ", Version=" + value.Version + ", Culture=" + (value.Culture.IsNil ? "neutral" : reader.GetString(value.Culture))
                + ", PublicKeyOrToken=" + Convert.ToHexStringLower(reader.GetBlobBytes(value.PublicKeyOrToken)) + ", Flags=" + value.Flags;
        }
        internal string Type(EntityHandle handle) => handle.Kind switch
        {
            HandleKind.TypeDefinition => (scoped ? "[" + Scope(handle) + "]" : "") + Definition((TypeDefinitionHandle)handle),
            HandleKind.TypeReference => (scoped ? "[" + Scope(handle) + "]" : "") + Reference((TypeReferenceHandle)handle),
            HandleKind.TypeSpecification => reader.GetTypeSpecification((TypeSpecificationHandle)handle).DecodeSignature(this, (object?)null),
            _ => "<reference:" + handle.Kind + ">",
        };
        private string Definition(TypeDefinitionHandle handle)
        {
            var type = reader.GetTypeDefinition(handle);
            var parent = type.GetDeclaringType();
            return parent.IsNil ? Qualified(reader.GetString(type.Namespace), reader.GetString(type.Name)) : Definition(parent) + "+" + reader.GetString(type.Name);
        }
        private string Reference(TypeReferenceHandle handle)
        {
            var type = reader.GetTypeReference(handle);
            return type.ResolutionScope.Kind == HandleKind.TypeReference ? Reference((TypeReferenceHandle)type.ResolutionScope) + "+" + reader.GetString(type.Name) : Qualified(reader.GetString(type.Namespace), reader.GetString(type.Name));
        }
        private static string Qualified(string ns, string name) => ns.Length == 0 ? name : ns + "." + name;
        public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[rank=" + shape.Rank + ";sizes=" + string.Join(',', shape.Sizes) + ";lower=" + string.Join(',', shape.LowerBounds) + "]";
        public string GetByReferenceType(string elementType) => elementType + "&";
        public string GetFunctionPointerType(MethodSignature<string> signature) => "fn:" + signature.Header.RawValue + ":" + signature.GenericParameterCount + ":" + signature.RequiredParameterCount + "(" + string.Join(',', signature.ParameterTypes) + ")->" + signature.ReturnType;
        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(',', typeArguments) + ">";
        public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
        public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => (isRequired ? "modreq(" : "modopt(") + modifier + ")" + unmodifiedType;
        public string GetPinnedType(string elementType) => "pinned:" + elementType;
        public string GetPointerType(string elementType) => elementType + "*";
        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => "primitive:" + typeCode;
        public string GetSZArrayType(string elementType) => elementType + "[]";
        public string GetTypeFromDefinition(MetadataReader metadata, TypeDefinitionHandle handle, byte rawTypeKind) => (scoped ? "kind=" + rawTypeKind + ":" : "") + Type(handle);
        public string GetTypeFromReference(MetadataReader metadata, TypeReferenceHandle handle, byte rawTypeKind) => (scoped ? "kind=" + rawTypeKind + ":" : "") + Type(handle);
        public string GetTypeFromSpecification(MetadataReader metadata, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => Type(handle);
        public string GetSystemType() => "System.Type";
        public bool IsSystemType(string type) => type == "System.Type";
        public string GetTypeFromSerializedName(string name) => "serialized-type:" + name;
        public PrimitiveTypeCode GetUnderlyingEnumType(string type) => throw new NotSupportedException("Public enum schema unresolved; raw blob retained for " + type);
    }
}

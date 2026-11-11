using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

/// <summary>Read-only, original-package audit. Does not approve an RPF servicing switch.</summary>
[NotInParallel]
public sealed class ServicingAudit
{
    private static readonly string Packages = Environment.GetEnvironmentVariable("EXTENSIONS_AUDIT_PACKAGES")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages", "system.windows.extensions");
    private static readonly string Output = Environment.GetEnvironmentVariable("EXTENSIONS_AUDIT_OUTPUT")
        ?? throw new InvalidOperationException("Set EXTENSIONS_AUDIT_OUTPUT to a fresh receipt directory.");
    private static string Asset(string version, string tfm) => Path.Combine(Packages, version, "runtimes", "win", "lib", tfm, "System.Windows.Extensions.dll");
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Save(string name, object value)
    {
        Directory.CreateDirectory(Output);
        using var stream = new FileStream(Path.Combine(Output, name), FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }

    [Test]
    public async Task OriginalInputsAndCompleteDefinitionMetadataAreRetained()
    {
        foreach (var (version, tfm, expected) in new[]
        {
            ("10.0.13", "net10.0", "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9"),
            ("11.0.0", "net11.0", "F66A0BB1DDCBB0DA3DB411A64E1FCCB082277FCABB3A9B06F7DED82AE71DCF66"),
        })
        {
            var path = Asset(version, tfm);
            var before = Hash(path);
            await Assert.That(before).IsEqualTo(expected);
            Save($"metadata-{version}.json", Inventory(path));
            await Assert.That(Hash(path)).IsEqualTo(before);
        }
    }

    [Test]
    public async Task DrawingForwarderGraphHasTheReviewedShapeAndVersionedDestination()
    {
        var oldRows = Forwarders(Asset("10.0.13", "net10.0"), 10);
        var newRows = Forwarders(Asset("11.0.0", "net11.0"), 11);
        Save("forwarder-comparison.json", new { oldRows, newRows });
        await Assert.That(newRows).IsEquivalentTo(oldRows);
        await Assert.That(newRows).IsEquivalentTo(new[]
        {
            "System.Drawing.FontConverter -> System.Drawing.Common",
            "System.Drawing.FontConverter+FontNameConverter -> System.Drawing.Common",
            "System.Drawing.FontConverter+FontUnitConverter -> System.Drawing.Common",
            "System.Drawing.IconConverter -> System.Drawing.Common",
            "System.Drawing.ImageConverter -> System.Drawing.Common",
            "System.Drawing.ImageFormatConverter -> System.Drawing.Common",
            "System.Drawing.Printing.MarginsConverter -> System.Drawing.Common",
        });
    }

    private static string[] Forwarders(string path, int expectedMajor)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        (string Name, AssemblyReferenceHandle Owner) Resolve(ExportedTypeHandle handle)
        {
            var type = reader.GetExportedType(handle);
            var name = reader.GetString(type.Name);
            if (type.Implementation.Kind == HandleKind.ExportedType)
            {
                var parent = Resolve((ExportedTypeHandle)type.Implementation);
                return (parent.Name + "+" + name, parent.Owner);
            }

            if (!type.IsForwarder || type.Implementation.Kind != HandleKind.AssemblyReference)
                throw new InvalidDataException("Unreviewed exported-type destination.");
            return (reader.GetString(type.Namespace) + "." + name, (AssemblyReferenceHandle)type.Implementation);
        }

        return reader.ExportedTypes.Select(h =>
        {
            var row = Resolve(h);
            var reference = reader.GetAssemblyReference(row.Owner);
            if (reference.Version != new Version(expectedMajor, 0, 0, 0) ||
                Convert.ToHexString(reader.GetBlobBytes(reference.PublicKeyOrToken)) != "CC7B13FFCD2DDD51" ||
                !reference.Culture.IsNil && reader.GetString(reference.Culture) != "")
                throw new InvalidDataException("Unreviewed Drawing forwarder identity.");
            return row.Name + " -> " + reader.GetString(reference.Name);
        }).Order(StringComparer.Ordinal).ToArray();
    }

    [Test]
    public async Task OriginalAccessLevelPublicReplayAgreesAcrossVersions()
    {
        var before10 = Hash(Asset("10.0.13", "net10.0"));
        var before11 = Hash(Asset("11.0.0", "net11.0"));
        var oldRows = Replay(Asset("10.0.13", "net10.0"));
        var newRows = Replay(Asset("11.0.0", "net11.0"));
        Save("public-access-level-replay.json", new
        {
            scope = "Public original-owner factory/property/argument replay only; not all Extensions behavior or RPF package acceptance.",
            oldRows,
            newRows,
        });
        await Assert.That(JsonSerializer.Serialize(newRows)).IsEqualTo(JsonSerializer.Serialize(oldRows));
        await Assert.That(Hash(Asset("10.0.13", "net10.0"))).IsEqualTo(before10);
        await Assert.That(Hash(Asset("11.0.0", "net11.0"))).IsEqualTo(before11);
    }

    private static List<object> Replay(string path)
    {
        var context = new AssemblyLoadContext("original-extensions-" + Path.GetFileName(Path.GetDirectoryName(path)), isCollectible: true);
        try
        {
            var owner = context.LoadFromAssemblyPath(Path.GetFullPath(path));
            var type = owner.GetType("System.Xaml.Permissions.XamlAccessLevel", throwOnError: true)!;
            var rows = new List<object>();
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                var parameter = method.GetParameters().Single().ParameterType;
                var inputs = parameter == typeof(Assembly) ? new object?[] { typeof(ServicingAudit).Assembly, null }
                    : parameter == typeof(AssemblyName) ? new object?[] { new AssemblyName("Audit, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null"), new AssemblyName(), null }
                    : parameter == typeof(Type) ? new object?[] { typeof(ServicingAudit), typeof(int), typeof(int[]), null }
                    : parameter == typeof(string) ? new object?[] { typeof(ServicingAudit).AssemblyQualifiedName, "Audit.Type, Audit, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null", "Audit.Type", "", " ", null }
                    : throw new InvalidOperationException("Unreviewed public factory parameter " + parameter);
                foreach (var input in inputs)
                {
                    object outcome;
                    try
                    {
                        var access = method.Invoke(null, [input]);
                        outcome = new
                        {
                            properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance).OrderBy(p => p.Name, StringComparer.Ordinal)
                                .Select(p => new { p.Name, value = p.GetValue(access)?.ToString() }).ToArray(),
                        };
                    }
                    catch (TargetInvocationException error) when (error.InnerException is not null)
                    {
                        var actual = error.InnerException;
                        outcome = new { type = actual.GetType().FullName, actual.Message, actual.HResult, parameter = (actual as ArgumentException)?.ParamName, inner = actual.InnerException?.ToString() };
                    }
                    rows.Add(new { method = method.ToString(), input = input?.ToString(), outcome });
                }
            }
            Save("loaded-" + owner.GetName().Version + ".json", new { owner.FullName, owner.Location, mvid = owner.ManifestModule.ModuleVersionId, loadContext = context.Name, sameContext = AssemblyLoadContext.GetLoadContext(owner) == context });
            return rows;
        }
        finally
        {
            context.Unload();
        }
    }

    private static object Inventory(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        string Blob(BlobHandle blob) => Convert.ToHexString(reader.GetBlobBytes(blob));
        object Handle(EntityHandle handle) => new { kind = handle.Kind.ToString(), token = MetadataTokens.GetToken(handle) };
        object[] Attributes(CustomAttributeHandleCollection handles) => handles.Select(h =>
        {
            var a = reader.GetCustomAttribute(h);
            return (object)new { constructor = Handle(a.Constructor), value = Blob(a.Value) };
        }).ToArray();
        object[] Generics(GenericParameterHandleCollection handles) => handles.Select(h =>
        {
            var p = reader.GetGenericParameter(h);
            return (object)new { name = reader.GetString(p.Name), p.Index, flags = (int)p.Attributes, constraints = p.GetConstraints().Select(c => Handle(reader.GetGenericParameterConstraint(c).Type)).ToArray(), attributes = Attributes(p.GetCustomAttributes()) };
        }).ToArray();
        object? Constant(ConstantHandle handle)
        {
            if (handle.IsNil) return null;
            var c = reader.GetConstant(handle);
            return new { type = c.TypeCode.ToString(), value = Blob(c.Value) };
        }
        return new
        {
            scope = "Read-only ECMA metadata; no IL bodies. Includes nonpublic definitions to avoid hiding nested or signature dependencies. Raw signature tokens are assembly-local, not a canonical API equality comparison.",
            path, sha256 = Hash(path), identity = AssemblyName.GetAssemblyName(path).FullName,
            mvid = reader.GetGuid(reader.GetModuleDefinition().Mvid),
            assemblyAttributes = Attributes(reader.GetAssemblyDefinition().GetCustomAttributes()),
            references = reader.AssemblyReferences.Select(h => { var a = reader.GetAssemblyReference(h); return new { token = MetadataTokens.GetToken(h), name = reader.GetString(a.Name), version = a.Version.ToString(), culture = reader.GetString(a.Culture), flags = (int)a.Flags, key = Blob(a.PublicKeyOrToken) }; }).ToArray(),
            typeReferences = reader.TypeReferences.Select(h => { var t = reader.GetTypeReference(h); return new { token = MetadataTokens.GetToken(h), name = reader.GetString(t.Name), ns = reader.GetString(t.Namespace), scope = Handle(t.ResolutionScope) }; }).ToArray(),
            memberReferences = reader.MemberReferences.Select(h => { var m = reader.GetMemberReference(h); return new { token = MetadataTokens.GetToken(h), name = reader.GetString(m.Name), parent = Handle(m.Parent), signature = Blob(m.Signature) }; }).ToArray(),
            forwarders = reader.ExportedTypes.Select(h => { var t = reader.GetExportedType(h); return new { name = reader.GetString(t.Name), ns = reader.GetString(t.Namespace), flags = (int)t.Attributes, t.IsForwarder, implementation = Handle(t.Implementation), attributes = Attributes(t.GetCustomAttributes()) }; }).ToArray(),
            types = reader.TypeDefinitions.Select(h =>
            {
                var t = reader.GetTypeDefinition(h);
                return new
                {
                    token = MetadataTokens.GetToken(h), name = reader.GetString(t.Name), ns = reader.GetString(t.Namespace), flags = (int)t.Attributes, baseType = Handle(t.BaseType), declaringType = Handle(t.GetDeclaringType()),
                    layout = new { t.GetLayout().Size, t.GetLayout().PackingSize },
                    interfaces = t.GetInterfaceImplementations().Select(i => Handle(reader.GetInterfaceImplementation(i).Interface)).ToArray(), generics = Generics(t.GetGenericParameters()), attributes = Attributes(t.GetCustomAttributes()),
                    fields = t.GetFields().Select(f => { var v = reader.GetFieldDefinition(f); return new { name = reader.GetString(v.Name), flags = (int)v.Attributes, signature = Blob(v.Signature), constant = Constant(v.GetDefaultValue()), attributes = Attributes(v.GetCustomAttributes()) }; }).ToArray(),
                    methods = t.GetMethods().Select(m =>
                    {
                        var v = reader.GetMethodDefinition(m);
                        return new { token = MetadataTokens.GetToken(m), name = reader.GetString(v.Name), flags = (int)v.Attributes, implementationFlags = (int)v.ImplAttributes, signature = Blob(v.Signature), generics = Generics(v.GetGenericParameters()), attributes = Attributes(v.GetCustomAttributes()), parameters = v.GetParameters().Select(p => { var parameter = reader.GetParameter(p); return new { name = reader.GetString(parameter.Name), parameter.SequenceNumber, flags = (int)parameter.Attributes, constant = Constant(parameter.GetDefaultValue()), attributes = Attributes(parameter.GetCustomAttributes()) }; }).ToArray() };
                    }).ToArray(),
                    properties = t.GetProperties().Select(p => { var v = reader.GetPropertyDefinition(p); return new { name = reader.GetString(v.Name), flags = (int)v.Attributes, signature = Blob(v.Signature), constant = Constant(v.GetDefaultValue()), getter = Handle(v.GetAccessors().Getter), setter = Handle(v.GetAccessors().Setter), attributes = Attributes(v.GetCustomAttributes()) }; }).ToArray(),
                    events = t.GetEvents().Select(e => { var v = reader.GetEventDefinition(e); return new { name = reader.GetString(v.Name), flags = (int)v.Attributes, type = Handle(v.Type), adder = Handle(v.GetAccessors().Adder), remover = Handle(v.GetAccessors().Remover), raiser = Handle(v.GetAccessors().Raiser), attributes = Attributes(v.GetCustomAttributes()) }; }).ToArray(),
                    overrides = t.GetMethodImplementations().Select(m => { var v = reader.GetMethodImplementation(m); return new { body = Handle(v.MethodBody), declaration = Handle(v.MethodDeclaration) }; }).ToArray(),
                };
            }).ToArray(),
        };
    }
}

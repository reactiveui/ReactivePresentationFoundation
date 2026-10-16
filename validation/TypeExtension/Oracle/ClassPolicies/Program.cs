using System.ComponentModel;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Program
{
    private const string PackageHash = "af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2";
    private const string OfficialHash = "1c226a7f8139a5f1fd3160de173244e54d881a7bf41227060605ca27214a1908";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3) throw new ArgumentException("Use VERIFIED_MANIFEST CASE_ID NEW_REPORT; parent must impose a 10-second child timeout.");
            if (!OperatingSystem.IsLinux() || RuntimeInformation.FrameworkDescription != ".NET 10.0.12"
                || Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") != "0"
                || Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0")
                throw new InvalidOperationException("Pinned Linux CoreCLR10.0.12 with ReadyToRun disabled is required.");
            var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(args[0])) ?? throw new InvalidDataException("Missing manifest.");
            if (manifest.PackageId != "Microsoft.WindowsDesktop.App.Runtime.win-x64" || manifest.PackageVersion != "10.0.13"
                || manifest.PackageSha256 != PackageHash || manifest.Assets.Length != 1)
                throw new InvalidDataException("Unexpected acquisition manifest.");
            var asset = manifest.Assets.Single();
            if (asset.Sha256 != OfficialHash || Hash(asset.Path) != OfficialHash
                || AssemblyName.GetAssemblyName(asset.Path).FullName != asset.Identity
                || asset.Identity != "System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089")
                throw new InvalidDataException("The reviewed official managed asset changed.");
            var context = new OfficialContext(asset);
            var target = context.LoadFromAssemblyPath(asset.Path);
            var oracle = new Cases(target);
            oracle.Run(args[1]);
            var ownPath = Assembly.GetExecutingAssembly().Location;
            var core = Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory());
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Select(assembly =>
            {
                var dynamic = assembly.IsDynamic;
                var path = dynamic ? null : assembly.Location;
                var hash = path is null ? null : Hash(path);
                var owner = AssemblyLoadContext.GetLoadContext(assembly);
                var allowed = dynamic ? oracle.GeneratedAssemblies.Contains(assembly)
                    : owner == context ? path == asset.Path && hash == OfficialHash
                    : owner == AssemblyLoadContext.Default && path is not null
                        && (path == ownPath || Path.GetFullPath(path).StartsWith(core, StringComparison.Ordinal));
                return new { identity = assembly.FullName, path, sha256 = hash, context = owner?.Name,
                    isDefaultContext = owner == AssemblyLoadContext.Default, dynamic, allowed };
            }).ToArray();
            var ownersValid = AssemblyLoadContext.GetLoadContext(target) == context && target.Location == asset.Path
                && loaded.All(value => value.allowed) && Hash(asset.Path) == OfficialHash;
            var passed = ownersValid && !oracle.Blocked && oracle.HealthyPassed;
            using var report = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(report, new
            {
                passed, caseId = args[1], oracle.Blocked, oracle.HealthyPassed, ownersValid,
                operations = oracle.Operations, trace = oracle.Trace, loaded,
                manifest = Path.GetFullPath(args[0]), manifestSha256 = Hash(args[0]),
                packageSha256 = PackageHash, systemXamlSha256 = OfficialHash,
                probeSha256 = Hash(ownPath), framework = RuntimeInformation.FrameworkDescription,
                coreRuntime = core, os = RuntimeInformation.OSDescription,
                readyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"),
                comPlusReadyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),
                scope = "Public constructor/property/ProvideValue/TypeDescriptor behavior only. User DispatchProxy implements the public resolver interface; its generated dynamic assembly has no stable file hash and is identified explicitly. No Microsoft implementation bodies/private fields inspected. Linux managed10.0.12/WindowsDesktop10.0.13, not native Windows certification.",
            }, JsonOptions);
            Console.WriteLine(JsonSerializer.Serialize(new { passed, caseId = args[1], oracle.Blocked, ownersValid, report = args[2] }));
            return passed ? 0 : 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(Error(Unwrap(error)), JsonOptions));
            return 2;
        }
    }

    private sealed class Cases
    {
        private readonly Type _extension;
        private readonly Type _resolver;
        private readonly PropertyInfo _type;
        private readonly PropertyInfo _name;
        private readonly MethodInfo _provide;
        private readonly Exception _serviceError = new InvalidOperationException("user-service-sentinel");
        private readonly Exception _resolverError = new InvalidOperationException("user-resolver-sentinel");
        private object? _instance;
        internal List<object> Operations { get; } = [];
        internal List<string> Trace { get; } = [];
        internal HashSet<Assembly> GeneratedAssemblies { get; } = [];
        internal bool Blocked { get; private set; }
        internal bool HealthyPassed { get; private set; } = true;

        internal Cases(Assembly assembly)
        {
            _extension = assembly.GetType("System.Windows.Markup.TypeExtension", true) ?? throw new TypeLoadException();
            _resolver = assembly.GetType("System.Windows.Markup.IXamlTypeResolver", true) ?? throw new TypeLoadException();
            _type = _extension.GetProperty("Type", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                ?? throw new MissingMemberException("Public Type property absent.");
            _name = _extension.GetProperty("TypeName", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                ?? throw new MissingMemberException("Public TypeName property absent.");
            _provide = _extension.GetMethod("ProvideValue", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly,
                binder: null, [typeof(IServiceProvider)], modifiers: null) ?? throw new MissingMethodException("Public ProvideValue absent.");
        }

        internal void Run(string id)
        {
            switch (id)
            {
                case "healthy-type":
                    Construct(typeof(Type), typeof(string));
                    HealthyPassed = ReferenceEquals(Operation("provide-null", () => Provide(null)), typeof(string));
                    break;
                case "healthy-name":
                    Construct(typeof(string), "sample:Type");
                    HealthyPassed = ReferenceEquals(Operation("provide-resolver", () => Provide(Provider("healthy", typeof(int)))), typeof(int));
                    break;
                case "default-null-provider": Construct(); Operation("provide-null", () => Provide(null)); break;
                case "default-provider": Construct(); Operation("provide", () => Provide(Provider("p", typeof(int)))); break;
                case "ctor-name-null": Construct(typeof(string), null); break;
                case "ctor-name-empty": NameConstructor(string.Empty); break;
                case "ctor-name-whitespace": NameConstructor(" \t "); break;
                case "ctor-name-value": NameConstructor("sample:Type"); break;
                case "ctor-type-null": Construct(typeof(Type), null); break;
                case "ctor-type-value": Construct(typeof(Type), typeof(string)); Operation("provide-null", () => Provide(null)); break;
                case "set-type-null":
                    Construct(typeof(string), "old:Type"); SetType(null); Operation("provide", () => Provide(Provider("p", typeof(int)))); break;
                case "set-name-null":
                    Construct(typeof(Type), typeof(string)); SetName(null); Operation("provide-null", () => Provide(null)); break;
                case "set-type-null-default": Construct(); SetType(null); break;
                case "set-name-null-default": Construct(); SetName(null); break;
                case "type-then-name":
                    Construct(typeof(Type), typeof(string)); SetName("second:Type"); Operation("provide", () => Provide(Provider("p", typeof(int)))); break;
                case "name-then-type":
                    Construct(typeof(string), "first:Type"); SetType(typeof(double)); Operation("provide-null", () => Provide(null)); break;
                case "set-name-empty":
                    Construct(typeof(Type), typeof(string)); SetName(string.Empty); Operation("provide", () => Provide(Provider("p", typeof(int)))); break;
                case "set-name-whitespace":
                    Construct(typeof(Type), typeof(string)); SetName(" \t "); Operation("provide", () => Provide(Provider("p", typeof(int)))); break;
                case "provider-null": Construct(typeof(string), "sample:Type"); Operation("provide-null", () => Provide(null)); break;
                case "service-missing": ServiceFailure("missing"); break;
                case "service-wrong": ServiceFailure("wrong"); break;
                case "service-throw": ServiceFailure("throw"); break;
                case "resolver-null": ResolverFailure(false); break;
                case "resolver-throw": ResolverFailure(true); break;
                case "repeat-provider":
                    Construct(typeof(string), "first:Type");
                    var first = Provider("first", typeof(string));
                    Operation("first", () => Provide(first)); Operation("same-provider", () => Provide(first));
                    Operation("second-provider", () => Provide(Provider("second", typeof(int)))); break;
                case "rename-after-resolution":
                    Construct(typeof(string), "first:Type"); Operation("first", () => Provide(Provider("first", typeof(string))));
                    SetName("second:Type"); Operation("second", () => Provide(Provider("second", typeof(int)))); break;
                case "type-after-resolution":
                    Construct(typeof(string), "first:Type"); Operation("first", () => Provide(Provider("first", typeof(string))));
                    SetType(typeof(double)); Operation("provide-null", () => Provide(null));
                    Operation("second", () => Provide(Provider("second", typeof(int)))); break;
                case "getservice-mutate-name": Mutation(service: true, setType: false); break;
                case "getservice-mutate-type": Mutation(service: true, setType: true); break;
                case "resolve-mutate-name": Mutation(service: false, setType: false); break;
                case "resolve-mutate-type": Mutation(service: false, setType: true); break;
                case "getservice-reenter": Reenter(service: true); break;
                case "resolve-reenter": Reenter(service: false); break;
                case "descriptor": Descriptor(); break;
                case "cached-null-provider":
                    Construct(typeof(string), "first:Type"); Operation("first", () => Provide(Provider("first", typeof(string))));
                    Operation("cached-null-provider", () => Provide(null)); break;
                case "equal-name-after-cache":
                    Construct(typeof(string), "first:Type"); Operation("first", () => Provide(Provider("first", typeof(string))));
                    SetName("first:Type"); Operation("after-equal-name", () => Provide(Provider("second", typeof(int)))); break;
                case "equal-type-after-cache":
                    Construct(typeof(string), "first:Type"); Operation("first", () => Provide(Provider("first", typeof(string))));
                    SetType(typeof(string)); Operation("after-equal-type", () => Provide(null)); break;
                case "getservice-type-throw": FailureMutation(service: true, throwError: true, setName: false); break;
                case "resolve-type-throw": FailureMutation(service: false, throwError: true, setName: false); break;
                case "resolve-type-null": FailureMutation(service: false, throwError: false, setName: false); break;
                case "resolve-name-null": FailureMutation(service: false, throwError: false, setName: true); break;
                case "resolve-nested-then-null": NestedThenNull(); break;
                case "getservice-type-missing": FailureMutation(service: true, throwError: false, setName: false); break;
                default: throw new ArgumentException("Unknown finite case.", nameof(id));
            }
        }

        private void NameConstructor(string value)
        {
            Construct(typeof(string), value);
            Operation("provide-first", () => Provide(Provider("first", typeof(string))));
            Operation("provide-second", () => Provide(Provider("second", typeof(int))));
        }

        private void FailureMutation(bool service, bool throwError, bool setName)
        {
            Construct(typeof(string), "original:Type");
            void Change() { if (setName) SetName("changed:Type"); else SetType(typeof(double)); }
            var resolver = Resolver("outer", _ =>
            {
                if (service) return typeof(string);
                Change();
                return throwError ? throw _resolverError : null;
            });
            var provider = new UserProvider(requested =>
            {
                Trace.Add("outer.GetService:" + requested.FullName);
                if (!service) return requested == _resolver ? resolver : null;
                Change();
                return throwError ? throw _serviceError : null;
            });
            Operation("outer-provide", () => Provide(provider));
            Operation("later-null-provider", () => Provide(null));
            Operation("later-real-provider", () => Provide(Provider("later", typeof(int))));
        }

        private void NestedThenNull()
        {
            Construct(typeof(string), "original:Type");
            var resolver = Resolver("outer", _ =>
            {
                Operation("nested-provide", () => Provide(Provider("nested", typeof(int))));
                return null;
            });
            Operation("outer-provide", () => Provide(Service("outer", resolver)));
            Operation("later-real-provider", () => Provide(Provider("later", typeof(double))));
        }

        private void ServiceFailure(string kind)
        {
            Construct(typeof(string), "sample:Type");
            var provider = new UserProvider(requested =>
            {
                Trace.Add("bad.GetService:" + requested.FullName);
                return kind switch { "missing" => null, "wrong" => new object(), "throw" => throw _serviceError,
                    _ => throw new InvalidOperationException() };
            });
            Operation("provide-bad", () => Provide(provider));
            Operation("provide-after-failure", () => Provide(Provider("recovery", typeof(int))));
        }

        private void ResolverFailure(bool throws)
        {
            Construct(typeof(string), "sample:Type");
            var resolver = Resolver("bad", _ => throws ? throw _resolverError : null);
            var provider = Service("bad", resolver);
            Operation("provide-bad-first", () => Provide(provider));
            Operation("provide-bad-second", () => Provide(provider));
            Operation("provide-after-failure", () => Provide(Provider("recovery", typeof(int))));
        }

        private void Mutation(bool service, bool setType)
        {
            Construct(typeof(string), "original:Type");
            void Change() { if (setType) SetType(typeof(double)); else SetName("changed:Type"); }
            var resolver = Resolver("outer", _ => { if (!service) Change(); return typeof(string); });
            var provider = new UserProvider(requested =>
            {
                Trace.Add("outer.GetService:" + requested.FullName);
                if (service) Change();
                return requested == _resolver ? resolver : null;
            });
            Operation("outer-provide", () => Provide(provider));
            Operation("later-provide", () => Provide(Provider("later", typeof(int))));
        }

        private void Reenter(bool service)
        {
            Construct(typeof(string), "original:Type");
            var entered = false;
            void Nested()
            {
                if (entered) return;
                entered = true;
                Operation("nested-provide", () => Provide(Provider("nested", typeof(int))));
            }
            var resolver = Resolver("outer", _ => { if (!service) Nested(); return typeof(string); });
            var provider = new UserProvider(requested =>
            {
                Trace.Add("outer.GetService:" + requested.FullName);
                if (service) Nested();
                return requested == _resolver ? resolver : null;
            });
            Operation("outer-provide", () => Provide(provider));
            Operation("later-provide", () => Provide(Provider("later", typeof(double))));
        }

        private void Descriptor()
        {
            Construct(typeof(string), "sample:Type");
            Operation("descriptor", () =>
            {
                var instance = _instance ?? throw new InvalidOperationException("Descriptor instance absent.");
                var properties = TypeDescriptor.GetProperties(instance);
                var converter = TypeDescriptor.GetConverter(instance);
                return new
                {
                    converterType = converter.GetType().AssemblyQualifiedName,
                    fromString = converter.CanConvertFrom(typeof(string)), toString = converter.CanConvertTo(typeof(string)),
                    properties = new[] { "Type", "TypeName" }.Select(name =>
                    {
                        var property = properties[name] ?? throw new MissingMemberException(name);
                        return new { property.Name, type = property.PropertyType.AssemblyQualifiedName, property.IsReadOnly,
                            attributes = property.Attributes.Cast<Attribute>().Select(attribute => attribute.GetType().AssemblyQualifiedName).ToArray() };
                    }).ToArray(),
                };
            });
        }

        private void Construct(Type? parameterType = null, object? value = null) => Operation("constructor", () =>
        {
            var parameters = parameterType is null ? Type.EmptyTypes : new[] { parameterType };
            var constructor = _extension.GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, parameters, null)
                ?? throw new MissingMethodException("Public constructor absent.");
            _instance = Invoke(() => constructor.Invoke(parameterType is null ? [] : [value]));
            return _instance;
        });

        private void SetType(Type? value) => Operation("set-Type:" + value?.FullName, () => { Invoke(() => { _type.SetValue(_instance, value); return null; }); return value; });
        private void SetName(string? value) => Operation("set-TypeName:" + value, () => { Invoke(() => { _name.SetValue(_instance, value); return null; }); return value; });
        private object? Provide(IServiceProvider? provider) => Invoke(() => _provide.Invoke(_instance, [provider]));
        private UserProvider Provider(string label, Type result) => Service(label, Resolver(label, _ => result));
        private UserProvider Service(string label, object resolver) => new(requested =>
        {
            Trace.Add(label + ".GetService:" + requested.FullName);
            return requested == _resolver ? resolver : null;
        });
        private object Resolver(string label, Func<string?, Type?> resolve)
        {
            var proxy = (ResolverProxy)DispatchProxy.Create(_resolver, typeof(ResolverProxy));
            GeneratedAssemblies.Add(proxy.GetType().Assembly);
            proxy.Resolve = name => { Trace.Add(label + ".Resolve:" + JsonSerializer.Serialize(name)); return resolve(name); };
            return proxy;
        }

        private object? Operation(string label, Func<object?> action)
        {
            if (Blocked)
            {
                Operations.Add(new { label, skipped = "Prior loader/native failure; no further target operation." });
                return null;
            }
            var start = Trace.Count;
            Trace.Add("operation.begin:" + label);
            var before = Snapshot();
            object? value = null;
            object? failure = null;
            try { value = action(); }
            catch (Exception error)
            {
                var actual = Unwrap(error);
                Trace.Add("operation.error:" + label + ":" + actual.GetType().FullName);
                failure = new { actual = Error(actual), sameServiceError = ReferenceEquals(actual, _serviceError), sameResolverError = ReferenceEquals(actual, _resolverError) };
                if (actual is BadImageFormatException or DllNotFoundException or EntryPointNotFoundException
                    or PlatformNotSupportedException or TypeInitializationException or FileLoadException or FileNotFoundException or TypeLoadException) Blocked = true;
            }
            var after = Blocked ? null : Snapshot();
            Trace.Add("operation.end:" + label);
            Operations.Add(new { label, before, result = Describe(value), failure, after, traceStart = start, traceEnd = Trace.Count });
            return value;
        }

        private object? Snapshot()
        {
            if (_instance is null) return null;
            return new { type = ReadProperty(_type), typeName = ReadProperty(_name) };
        }

        private object? ReadProperty(PropertyInfo property)
        {
            if (Blocked) return new { skipped = "Prior loader/native failure." };
            Trace.Add("snapshot.get:" + property.Name);
            try { return Describe(Invoke(() => property.GetValue(_instance))); }
            catch (Exception error)
            {
                var actual = Unwrap(error);
                if (actual is BadImageFormatException or DllNotFoundException or EntryPointNotFoundException
                    or PlatformNotSupportedException or TypeInitializationException or FileLoadException or FileNotFoundException or TypeLoadException) Blocked = true;
                return new { getterError = Error(actual) };
            }
        }

        private static object? Describe(object? value) => value switch
        {
            null => null,
            Type type => new { type = type.AssemblyQualifiedName },
            string text => text,
            _ when value.GetType().Assembly == typeof(Cases).Assembly && value.GetType().Name.StartsWith("<>f__AnonymousType", StringComparison.Ordinal) => value,
            _ => new { instanceType = value.GetType().AssemblyQualifiedName },
        };
    }

    private static object? Invoke(Func<object?> action)
    {
        try { return action(); }
        catch (Exception error) { ExceptionDispatchInfo.Capture(Unwrap(error)).Throw(); throw; }
    }
    private static Exception Unwrap(Exception error) { while (error is TargetInvocationException { InnerException: { } inner }) error = inner; return error; }
    private static object Error(Exception error) => new { type = error.GetType().FullName, error.Message, parameter = (error as ArgumentException)?.ParamName };
    private static string Hash(string path) { using var input = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(input)); }
    private sealed record Asset(string Path, string Sha256, string Identity);
    private sealed record Manifest(string PackageId, string PackageVersion, string PackagePath, string PackageSha256, Asset[] Assets);
    private sealed class UserProvider(Func<Type, object?> getService) : IServiceProvider { public object? GetService(Type serviceType) => getService(serviceType); }

    private sealed class OfficialContext(Asset asset) : AssemblyLoadContext("Official-TypeExtension-public-oracle", false)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            if (name.Name is null || name.Name.StartsWith("RPF", StringComparison.Ordinal)) throw new FileLoadException("RPF/unnamed dependency prohibited.");
            if (name.Name == "System.Xaml")
            {
                if (Hash(asset.Path) != OfficialHash) throw new InvalidDataException("Official asset changed.");
                return LoadFromAssemblyPath(asset.Path);
            }
            if (name.Name is "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Printing" or "ReachFramework")
                throw new FileNotFoundException("Unpinned desktop dependency prohibited.");
            var shared = Default.LoadFromAssemblyName(name);
            if (GetLoadContext(shared) != Default || !Path.GetFullPath(shared.Location).StartsWith(Path.GetFullPath(RuntimeEnvironment.GetRuntimeDirectory()), StringComparison.Ordinal))
                throw new FileLoadException("Only installed core runtime dependencies may be shared.");
            return shared;
        }
    }
}

/// <summary>User code implementing only the public resolver service through DispatchProxy.</summary>
public class ResolverProxy : DispatchProxy
{
    public Func<string?, Type?>? Resolve { get; set; }
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod?.Name != "Resolve" || args is null || args.Length != 1)
            throw new InvalidOperationException("Unexpected public service invocation.");
        return (Resolve ?? throw new InvalidOperationException("User callback absent."))((string?)args[0]);
    }
}

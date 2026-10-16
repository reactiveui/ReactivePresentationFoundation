using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Windows.Markup;

public sealed class Contracts
{
    [Test]
    public void LoadedActorMatchesRootProduct()
    {
        var expected = Environment.GetEnvironmentVariable("RPF_SERVICE_EXPECTED_PRODUCT");
        if (expected is null) return;
        var assembly = typeof(ServiceProviders).Assembly;
        using var reader = new PEReader(File.OpenRead(expected));
        var metadata = reader.GetMetadataReader();
        var expectedMvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        Require(assembly.GetName().Name == "RPF.WindowsBase");
        Require(assembly.ManifestModule.ModuleVersionId == expectedMvid);
        Require(assembly.Location == Environment.GetEnvironmentVariable("RPF_SERVICE_RUNTIME_PATH"));
        File.WriteAllText(Environment.GetEnvironmentVariable("RPF_SERVICE_RUNTIME_EVIDENCE")!, System.Text.Json.JsonSerializer.Serialize(new { assembly.Location, identity = assembly.FullName, mvid = assembly.ManifestModule.ModuleVersionId, expectedMvid, runtimeDiskSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) }));
    }

    [Test]
    public void EmptyAndIndependentProvidersHaveNoImplicitServices()
    {
        var first = new ServiceProviders();
        Require(first.GetService(typeof(string)) is null);
        Require(first.GetService(typeof(IServiceProvider)) is null);
        var service = new object();
        first.AddService(typeof(string), service);
        Require(new ServiceProviders().GetService(typeof(string)) is null);
        Require(first.GetService(typeof(object)) is null);
        Require(ReferenceEquals(first.GetService(typeof(string)), service));
    }

    [Test]
    public void ValidationOrderAndParametersMatchCanonicalContract()
    {
        var provider = new ServiceProviders();
        Throws<ArgumentNullException>(() => provider.GetService(null), "key");
        Throws<ArgumentNullException>(() => provider.AddService(null, null), "serviceType");
        Throws<ArgumentNullException>(() => provider.AddService(null, new object()), "serviceType");
        Throws<ArgumentNullException>(() => provider.AddService(typeof(int), null), "service");
        var service = new object();
        provider.AddService(typeof(int), service);
        Throws<ArgumentNullException>(() => provider.GetService(null), "key");
        Throws<ArgumentNullException>(() => provider.AddService(typeof(int), null), "service");
        Require(ReferenceEquals(provider.GetService(typeof(int)), service));
    }

    [Test]
    public void RegistrationUsesServiceIdentityAndPreservesOriginalAfterFailure()
    {
        var provider = new ServiceProviders();
        var first = new EqualService();
        provider.AddService(typeof(string), first);
        provider.AddService(typeof(string), first);
        Require(ReferenceEquals(((IServiceProvider)provider).GetService(typeof(string)), first));
        Throws<ArgumentException>(() => provider.AddService(typeof(string), new EqualService()), "serviceType");
        Require(ReferenceEquals(provider.GetService(typeof(string)), first));
        Throws<ArgumentException>(() => provider.AddService(typeof(string), new object()), "serviceType");
        Require(ReferenceEquals(provider.GetService(typeof(string)), first));
        provider.AddService(typeof(IServiceProvider), provider);
        Require(ReferenceEquals(provider.GetService(typeof(IServiceProvider)), provider));
    }

    [Test]
    public void RegistrationsUseExactTypeKeysAndExpandWithoutLosingValues()
    {
        var provider = new ServiceProviders();
        var types = new[] { typeof(int), typeof(string), typeof(bool), typeof(object), typeof(Uri), typeof(DateTime), typeof(decimal), typeof(long), typeof(short), typeof(byte), typeof(float), typeof(double) };
        var values = types.Select(_ => new object()).ToArray();
        for (var i = 0; i < types.Length; i++) provider.AddService(types[i], values[i]);
        for (var i = 0; i < types.Length; i++) Require(ReferenceEquals(provider.GetService(types[i]), values[i]));
        Require(provider.GetService(typeof(uint)) is null);
    }

    [Test]
    public void TypeDelegatorPreservesDirectionalTypeEquality()
    {
        var provider = new ServiceProviders();
        var type = new TypeDelegator(typeof(string));
        var first = new object();
        var second = new object();
        provider.AddService(typeof(string), first);
        Require(provider.GetService(type) is null);
        provider.AddService(type, second);
        Require(ReferenceEquals(provider.GetService(typeof(string)), second));
        Require(ReferenceEquals(provider.GetService(type), second));
        var other = new ServiceProviders();
        other.AddService(type, first);
        Require(ReferenceEquals(other.GetService(typeof(string)), first));
    }

    [Test]
    public void CustomTypeHashCallbacksMayReenterProvider()
    {
        var provider = new ServiceProviders();
        var type = new CallbackType(typeof(int));
        var service = new object();
        type.Callback = () => provider.GetService(typeof(string));
        provider.AddService(type, service);
        Require(type.Calls == 1);
        provider.AddService(type, service);
        Require(type.Calls == 3);
        Require(ReferenceEquals(provider.GetService(type), service));
        Require(type.Calls == 5);
    }

    [Test]
    public void SubclassesRetainBaseInterfaceImplementation()
    {
        var provider = new DerivedProvider();
        var service = new object();
        provider.AddService(typeof(int), service);
        Require(ReferenceEquals(((IServiceProvider)provider).GetService(typeof(int)), service));
        var map = typeof(ServiceProviders).GetInterfaceMap(typeof(IServiceProvider));
        Require(map.TargetMethods.Length == 1);
        Require(map.TargetMethods[0].IsFinal && map.TargetMethods[0].IsVirtual);
    }

    private static void Require(bool value)
    {
        if (!value) throw new InvalidOperationException("ServiceProviders contract assertion failed.");
    }
    private static void Throws<T>(Action action, string parameter) where T : ArgumentException
    {
        try { action(); }
        catch (T error) { Require(error.GetType() == typeof(T)); Require(error.ParamName == parameter); return; }
        throw new InvalidOperationException("Expected " + typeof(T).FullName);
    }
    private sealed class DerivedProvider : ServiceProviders;
    private sealed class EqualService
    {
        public override bool Equals(object? other) => other is EqualService;
        public override int GetHashCode() => 1;
    }
    private sealed class CallbackType(Type type) : TypeDelegator(type)
    {
        public Func<object?>? Callback { get; set; }
        public int Calls { get; private set; }
        public override int GetHashCode() { Calls++; _ = Callback?.Invoke(); return base.GetHashCode(); }
    }
}

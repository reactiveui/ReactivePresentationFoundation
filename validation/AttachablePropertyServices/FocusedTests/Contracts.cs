using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Xaml;

public sealed class Contracts
{
    private static readonly AttachableMemberIdentifier Id = new(typeof(Contracts), "Value");

    [Test]
    public void LoadedProductMatchesExpectedAssemblyAndPortableSymbols()
    {
        var expected = Environment.GetEnvironmentVariable("RPF_ATTACHABLE_EXPECTED_PRODUCT");
        if (expected is null) return;
        var assembly = typeof(AttachablePropertyServices).Assembly;
        Require(assembly.GetName().Name == "System.Xaml");
        Require(assembly.GetName().Version == new Version(10, 0, 0, 0));
        Require(Convert.ToHexStringLower(assembly.GetName().GetPublicKeyToken()!) == "b77a5c561934e089");
        using var image = new PEReader(File.OpenRead(expected));
        var metadata = image.GetMetadataReader();
        var expectedMvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid);
        Require(assembly.ManifestModule.ModuleVersionId == expectedMvid);
        Require(assembly.Location == Environment.GetEnvironmentVariable("RPF_ATTACHABLE_RUNTIME_PATH"));
        File.WriteAllText(Environment.GetEnvironmentVariable("RPF_ATTACHABLE_RUNTIME_EVIDENCE")!, System.Text.Json.JsonSerializer.Serialize(new { assembly.Location, identity = assembly.FullName, mvid = assembly.ManifestModule.ModuleVersionId, expectedMvid, note = "Collector may instrument the copied DLL; prelaunch DLL/PDB byte identity is checked before collection.", runtimeDiskSha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(assembly.Location))) }));
    }

    [Test]
    public void NullAndUninitializedInstancesIgnoreArguments()
    {
        foreach (var instance in new object?[] { null, new object() })
        {
            Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 0);
            AttachablePropertyServices.CopyPropertiesTo(instance, null, -1);
            Require(!AttachablePropertyServices.RemoveProperty(instance, null));
            Require(!AttachablePropertyServices.TryGetProperty(instance, null, out object value) && value is null);
            Require(!AttachablePropertyServices.TryGetProperty<int>(instance, Id, out var number) && number == 0);
        }
        AttachablePropertyServices.SetProperty(null, null, null);
        Throws<ArgumentNullException>(() => AttachablePropertyServices.SetProperty(new object(), null, 1), "name");
    }

    [Test]
    public void StorageUsesInstanceIdentityAndValueEqualIdentifiers()
    {
        var first = new EqualInstance();
        var second = new EqualInstance();
        var equalId = new AttachableMemberIdentifier(typeof(Contracts), new string("Value".ToCharArray()));
        var other = new AttachableMemberIdentifier(typeof(Contracts), "Other");
        AttachablePropertyServices.SetProperty(first, Id, "first");
        AttachablePropertyServices.SetProperty(second, Id, "second");
        AttachablePropertyServices.SetProperty(first, equalId, "updated");
        AttachablePropertyServices.SetProperty(first, other, null);
        Require(AttachablePropertyServices.GetAttachedPropertyCount(first) == 2);
        Require(AttachablePropertyServices.TryGetProperty(first, Id, out object value) && Equals(value, "updated"));
        Require(AttachablePropertyServices.TryGetProperty(second, Id, out value) && Equals(value, "second"));
        Require(!AttachablePropertyServices.TryGetProperty(first, other, out value) && value is null);
        var array = new KeyValuePair<AttachableMemberIdentifier, object>[4];
        AttachablePropertyServices.CopyPropertiesTo(first, array, 1);
        Require(array[0].Key is null && array[3].Key is null);
        Require(array[1].Key.Equals(Id) && Equals(array[1].Value, "updated"));
        Require(array[2].Key.Equals(other) && array[2].Value is null);
        Require(AttachablePropertyServices.RemoveProperty(first, equalId));
        Require(!AttachablePropertyServices.RemoveProperty(first, Id));
        Require(AttachablePropertyServices.RemoveProperty(first, other));
        Require(AttachablePropertyServices.GetAttachedPropertyCount(first) == 0);
        Require(AttachablePropertyServices.GetAttachedPropertyCount(second) == 1);
        AttachablePropertyServices.CopyPropertiesTo(first, [], 0);
        Throws<ArgumentNullException>(() => AttachablePropertyServices.TryGetProperty(first, null, out object _), "key");
        Throws<ArgumentNullException>(() => AttachablePropertyServices.RemoveProperty(first, null), "key");
        Throws<ArgumentNullException>(() => AttachablePropertyServices.CopyPropertiesTo(first, null, 0), "array");
    }

    [Test]
    public void PopulatedCopyValidatesInCanonicalOrder()
    {
        var instance = new object();
        AttachablePropertyServices.SetProperty(instance, Id, 4);
        Throws<ArgumentNullException>(() => AttachablePropertyServices.CopyPropertiesTo(instance, null, -1), "array");
        Throws<ArgumentOutOfRangeException>(() => AttachablePropertyServices.CopyPropertiesTo(instance, [], -1), "index");
        Throws<ArgumentOutOfRangeException>(() => AttachablePropertyServices.CopyPropertiesTo(instance, [], 1), "index");
        Throws<ArgumentException>(() => AttachablePropertyServices.CopyPropertiesTo(instance, [], 0), null);
        Throws<ArgumentException>(() => AttachablePropertyServices.CopyPropertiesTo(instance, new KeyValuePair<AttachableMemberIdentifier, object>[1], 1), null);
    }

    [Test]
    public void ServiceProviderAloneUsesOrdinaryInstanceStorage()
    {
        var instance = new ServiceProvider();
        AttachablePropertyServices.SetProperty(instance, Id, "attached");
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 1);
        Require(AttachablePropertyServices.TryGetProperty(instance, Id, out object value) && Equals(value, "attached"));
        Require(AttachablePropertyServices.RemoveProperty(instance, Id));
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 0);
    }

    [Test]
    public void TypedRetrievalUsesTypeTestsAndClearsFailedResults()
    {
        foreach (var supplied in new object?[] { null, "text", 23, (short)3 })
        {
            var instance = new object();
            AttachablePropertyServices.SetProperty(instance, Id, supplied);
            Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 1);
            Require(AttachablePropertyServices.TryGetProperty(instance, Id, out object value) == (supplied is not null));
            Require(Equals(value, supplied));
            Require(AttachablePropertyServices.TryGetProperty<string>(instance, Id, out var text) == (supplied is string));
            Require(text == supplied as string);
            Require(AttachablePropertyServices.TryGetProperty<int>(instance, Id, out var number) == (supplied is int));
            Require(number == (supplied is int i ? i : 0));
            Require(AttachablePropertyServices.TryGetProperty<int?>(instance, Id, out var nullable) == (supplied is int));
            Require(nullable == (supplied is int j ? j : null));
            Require(AttachablePropertyServices.TryGetProperty<IComparable>(instance, Id, out var comparable) == (supplied is IComparable));
            Require(ReferenceEquals(comparable, supplied));
        }
    }

    [Test]
    public void OwnStoreReceivesExactArgumentsAndControlsResults()
    {
        var store = new Store();
        Require(AttachablePropertyServices.GetAttachedPropertyCount(store) == -17 && store.Calls == "count;");
        AttachablePropertyServices.CopyPropertiesTo(store, null, -10);
        Require(store.Array is null && store.Index == -10);
        var array = new KeyValuePair<AttachableMemberIdentifier, object>[2];
        AttachablePropertyServices.CopyPropertiesTo(store, array, 1);
        Require(ReferenceEquals(array, store.Array) && store.Index == 1);
        Require(AttachablePropertyServices.RemoveProperty(store, null));
        Require(store.Key is null);
        store.Found = false;
        Require(!AttachablePropertyServices.RemoveProperty(store, Id));
        Require(ReferenceEquals(store.Key, Id));
        var before = store.Calls;
        Throws<ArgumentNullException>(() => AttachablePropertyServices.SetProperty(store, null, 1), "name");
        Require(before == store.Calls);
        AttachablePropertyServices.SetProperty(store, Id, null);
        Require(ReferenceEquals(store.Key, Id) && store.Value is null);
        foreach (var found in new[] { false, true })
        foreach (var supplied in new object?[] { null, "text", 4 })
        {
            store.Found = found;
            store.Value = supplied;
            Require(AttachablePropertyServices.TryGetProperty(store, null, out object value) == (found && supplied is not null));
            Require(Equals(value, found ? supplied : null) && store.Key is null);
            Require(AttachablePropertyServices.TryGetProperty<int>(store, Id, out var number) == (found && supplied is int));
            Require(number == (found && supplied is int i ? i : 0));
        }
        var exception = new InvalidOperationException("owned");
        store.Error = exception;
        Action[] calls = [() => AttachablePropertyServices.GetAttachedPropertyCount(store), () => AttachablePropertyServices.CopyPropertiesTo(store, null, 0), () => AttachablePropertyServices.RemoveProperty(store, Id), () => AttachablePropertyServices.SetProperty(store, Id, 1), () => AttachablePropertyServices.TryGetProperty(store, Id, out object _)];
        foreach (var call in calls)
        {
            try { call(); throw new Exception("Missing store exception."); }
            catch (InvalidOperationException actual) { Require(ReferenceEquals(actual, exception)); }
        }
    }

    [Test]
    public void ReentrantIdentifierCallbacksRetryWithoutLosingUpdates()
    {
        var instance = new object();
        var identifier = new CallbackIdentifier();
        identifier.Callback = () => AttachablePropertyServices.SetProperty(instance, Id, "during-set");
        AttachablePropertyServices.SetProperty(instance, identifier, "outer");
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 2);
        Require(AttachablePropertyServices.TryGetProperty(instance, Id, out object value) && Equals(value, "during-set"));
        identifier.Callback = () => AttachablePropertyServices.SetProperty(instance, Id, "during-remove");
        Require(AttachablePropertyServices.RemoveProperty(instance, identifier));
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 1);
        Require(AttachablePropertyServices.TryGetProperty(instance, Id, out value) && Equals(value, "during-remove"));
    }

    [Test]
    public void ConcurrentWritersPreserveAllProperties()
    {
        var instance = new object();
        Parallel.For(0, 96, i => AttachablePropertyServices.SetProperty(instance, new AttachableMemberIdentifier(typeof(Contracts), i.ToString()), i));
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 96);
        Parallel.For(0, 96, i =>
        {
            var key = new AttachableMemberIdentifier(typeof(Contracts), i.ToString());
            Require(AttachablePropertyServices.TryGetProperty<int>(instance, key, out var value) && value == i);
            Require(AttachablePropertyServices.RemoveProperty(instance, key));
        });
        Require(AttachablePropertyServices.GetAttachedPropertyCount(instance) == 0);
    }

    [Test]
    public void StorageDoesNotRootAnInstanceOrItsSelfReferencingValue()
    {
        var weak = CreateCollectible();
        for (var attempt = 0; attempt < 10 && weak.IsAlive; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Require(!weak.IsAlive);
    }

    [Test]
    public void PublicContractAndInterfaceImplementationFlagsMatch()
    {
        var nrt = new NullabilityInfoContext();
        Require(typeof(AttachablePropertyServices).IsAbstract && typeof(AttachablePropertyServices).IsSealed);
        Require(typeof(IAttachedPropertyStore).IsInterface);
        Require(typeof(IAttachedPropertyStore).GetProperty("PropertyCount")!.SetMethod is null);
        foreach (var type in new[] { typeof(AttachablePropertyServices), typeof(IAttachedPropertyStore) })
        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static))
        foreach (var parameter in method.GetParameters())
        {
            if (!parameter.ParameterType.IsValueType) Require(nrt.Create(parameter).ReadState == NullabilityState.Unknown);
        }
        var generic = typeof(AttachablePropertyServices).GetMethods().Single(m => m.IsGenericMethodDefinition);
        Require(generic.GetGenericArguments()[0].GetGenericParameterConstraints().Length == 0);
        var map = typeof(Store).GetInterfaceMap(typeof(IAttachedPropertyStore));
        Require(map.TargetMethods.Length == 5);
        foreach (var method in map.TargetMethods) Require(method.IsPublic && method.IsFinal && method.IsVirtual && method.IsHideBySig);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateCollectible()
    {
        var instance = new object();
        AttachablePropertyServices.SetProperty(instance, Id, new[] { instance });
        return new WeakReference(instance);
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Attached property contract mismatch.");
    }

    private static void Throws<T>(Action action, string? parameter) where T : ArgumentException
    {
        try { action(); }
        catch (T error) { Require(error.GetType() == typeof(T) && error.ParamName == parameter); return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }

    private sealed class EqualInstance
    {
        public override bool Equals(object? obj) => obj is EqualInstance;
        public override int GetHashCode() => 1;
    }

    private sealed class ServiceProvider : IServiceProvider
    {
        public object GetService(Type serviceType) => throw new InvalidOperationException("Unexpected service lookup.");
    }

    private sealed class CallbackIdentifier() : AttachableMemberIdentifier(typeof(Contracts), "Callback")
    {
        public Action? Callback;
        public override int GetHashCode()
        {
            Interlocked.Exchange(ref Callback, null)?.Invoke();
            return base.GetHashCode();
        }
    }

    private sealed class Store : IAttachedPropertyStore
    {
        public string Calls = "";
        public KeyValuePair<AttachableMemberIdentifier, object>[]? Array;
        public int Index;
        public AttachableMemberIdentifier? Key;
        public object? Value;
        public bool Found = true;
        public Exception? Error;
        public int PropertyCount { get { Called("count"); return -17; } }
        public void CopyPropertiesTo(KeyValuePair<AttachableMemberIdentifier, object>[] array, int index) { Called("copy"); Array = array; Index = index; }
        public bool RemoveProperty(AttachableMemberIdentifier attachableMemberIdentifier) { Called("remove"); Key = attachableMemberIdentifier; return Found; }
        public void SetProperty(AttachableMemberIdentifier attachableMemberIdentifier, object value) { Called("set"); Key = attachableMemberIdentifier; Value = value; }
        public bool TryGetProperty(AttachableMemberIdentifier attachableMemberIdentifier, out object? value) { Called("get"); Key = attachableMemberIdentifier; value = Value; return Found; }
        private void Called(string method) { Calls += method + ";"; if (Error is not null) throw Error; }
    }
}

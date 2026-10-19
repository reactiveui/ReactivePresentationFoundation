using System.Collections.Specialized;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Printing;

public sealed class Contracts
{
    [Test]
    public void RuntimeValuesPreserveIdentityMutationAndNull()
    {
        var names = new StringCollection { "QueueStatus", "Comment" };
        var first = new PrintSystemObjectPropertiesChangedEventArgs(names);
        var empty = new PrintSystemObjectPropertiesChangedEventArgs([]);
        var nullValue = new PrintSystemObjectPropertiesChangedEventArgs(null!);

        Require(first is EventArgs, "EventArgs inheritance");
        Require(first is IDisposable, "IDisposable implementation");
        Require(ReferenceEquals(names, first.PropertiesNames), "Collection reference identity");
        names.Add("Location");
        Require(first.PropertiesNames.Count == 3 && first.PropertiesNames[2] == "Location", "Live collection mutation");
        Require(empty.PropertiesNames.Count == 0, "Empty collection preservation");
        Require(nullValue.PropertiesNames is null, "Oblivious null preservation");
    }

    [Test]
    public void DisposalUsesTheCanonicalVirtualPath()
    {
        var names = new StringCollection { "Name" };
        var args = new TrackingArgs(names);
        args.Dispose();
        ((IDisposable)args).Dispose();

        Require(args.DisposingValues.Count == 2, "Repeated disposal remains observable to overrides");
        Require(args.DisposingValues.All(static value => value), "Public disposal passes true");
        Require(ReferenceEquals(names, args.PropertiesNames), "Disposal preserves payload");

        var basePath = new BasePathArgs(names);
        basePath.CallBase(false);
        basePath.CallBase(true);
        Require(ReferenceEquals(names, basePath.PropertiesNames), "Both protected base paths preserve payload");
    }

    [Test]
    public void ConcurrentReadsRemainStable()
    {
        var names = new StringCollection { "DefaultPriority" };
        var args = new PrintSystemObjectPropertiesChangedEventArgs(names);
        var failures = 0;

        Parallel.For(0, 1024, _ =>
        {
            if (!ReferenceEquals(names, args.PropertiesNames))
            {
                Interlocked.Increment(ref failures);
            }
        });

        Require(failures == 0, "Concurrent reads retain the stored reference");
    }

    [Test]
    public void PublicAndProtectedMetadataMatchesReferenceContract()
    {
        var type = typeof(PrintSystemObjectPropertiesChangedEventArgs);
        Require(type.Assembly.GetName().Name == "System.Printing", "Physical assembly owner");
        Require(type.Namespace == "System.Printing", "Namespace");
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed, "Open public class shape");
        Require(type.IsAutoLayout && type.BaseType == typeof(EventArgs), "Layout and base type");
        Require(type.GetInterfaces().SequenceEqual([typeof(IDisposable)]), "Single IDisposable interface");
        Require(!HasNullableMetadata(type), "Type nullability is oblivious");

        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 1, "Exactly one public constructor");
        var constructorParameter = constructors[0].GetParameters().Single();
        Require(constructorParameter.Name == "events" && constructorParameter.ParameterType == typeof(StringCollection), "Constructor signature");
        Require(!HasNullableMetadata(constructors[0]) && !HasNullableMetadata(constructorParameter), "Constructor nullability is oblivious");

        var property = type.GetProperty(nameof(PrintSystemObjectPropertiesChangedEventArgs.PropertiesNames), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        Require(property.PropertyType == typeof(StringCollection) && property.CanRead && !property.CanWrite, "Getter-only StringCollection property");
        Require(!HasNullableMetadata(property) && !HasNullableMetadata(property.GetMethod!), "Property nullability is oblivious");

        var publicDispose = type.GetMethod(nameof(IDisposable.Dispose), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly, [])!;
        Require(publicDispose.ReturnType == typeof(void), "Public Dispose return type");
        Require(publicDispose.IsVirtual && publicDispose.IsFinal && publicDispose.GetParameters().Length == 0, "Final interface slot");

        var protectedDispose = type.GetMethod(nameof(IDisposable.Dispose), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly, [typeof(bool)])!;
        var disposingParameter = protectedDispose.GetParameters().Single();
        Require(protectedDispose.IsFamily && protectedDispose.IsVirtual && !protectedDispose.IsFinal, "Protected virtual disposal slot");
        Require(protectedDispose.GetBaseDefinition() == protectedDispose, "New protected slot");
        Require(disposingParameter.Name == "A_0", "Canonical protected parameter name");
        Require(disposingParameter.GetCustomAttribute<MarshalAsAttribute>() is null, "Reference metadata has no marshal descriptor");

        var declaredFields = type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(declaredFields.Length == 1 && declaredFields[0].Name == "propertiesNames", "Canonical private storage name");
        Require(declaredFields[0].FieldType == typeof(StringCollection) && !declaredFields[0].IsInitOnly, "Canonical mutable collection storage metadata");
        Require(type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "No declared events");
    }

    [Test]
    public void CandidateIlRetainsRuntimeDisposalAndStorageOperations()
    {
        var type = typeof(PrintSystemObjectPropertiesChangedEventArgs);
        var constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single();
        var getter = type.GetProperty(nameof(PrintSystemObjectPropertiesChangedEventArgs.PropertiesNames))!.GetMethod!;
        var publicDispose = type.GetMethod(nameof(IDisposable.Dispose), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly, [])!;

        Require(ContainsOpCode(constructor, 0x7D), "Constructor stores the payload field");
        Require(ContainsOpCode(getter, 0x7B), "Getter reads the payload field");

        var calls = GetCalledMethods(publicDispose);
        Require(calls.Count == 3, "Public Dispose has exactly three calls");
        Require(calls[0].DeclaringType == type && calls[0].Name == nameof(IDisposable.Dispose) && calls[0].GetParameters().Single().ParameterType == typeof(bool), "Dispose(true) virtual call");
        Require(calls[1].DeclaringType == typeof(GC) && calls[1].Name == nameof(GC.SuppressFinalize), "SuppressFinalize call");
        Require(calls[2].DeclaringType == typeof(GC) && calls[2].Name == nameof(GC.KeepAlive), "KeepAlive call");
    }

    private static bool ContainsOpCode(MethodBase method, byte value) =>
        method.GetMethodBody()!.GetILAsByteArray()!.Contains(value);

    private static List<MethodBase> GetCalledMethods(MethodInfo method)
    {
        var body = method.GetMethodBody()!.GetILAsByteArray()!;
        var calls = new List<MethodBase>();
        for (var index = 0; index < body.Length; index++)
        {
            if (body[index] is not (0x28 or 0x6F))
            {
                continue;
            }

            var token = BitConverter.ToInt32(body, index + 1);
            calls.Add(method.Module.ResolveMethod(token)!);
            index += sizeof(int);
        }

        return calls;
    }

    private static bool HasNullableMetadata(ICustomAttributeProvider provider) =>
        provider.GetCustomAttributes(inherit: false).Any(static attribute =>
            attribute.GetType().FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute");

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class TrackingArgs(StringCollection events) : PrintSystemObjectPropertiesChangedEventArgs(events)
    {
        internal List<bool> DisposingValues { get; } = [];

        protected override void Dispose(bool A_0)
        {
            DisposingValues.Add(A_0);
            base.Dispose(A_0);
        }
    }

    private sealed class BasePathArgs(StringCollection events) : PrintSystemObjectPropertiesChangedEventArgs(events)
    {
        internal void CallBase(bool disposing) => base.Dispose(disposing);
    }
}

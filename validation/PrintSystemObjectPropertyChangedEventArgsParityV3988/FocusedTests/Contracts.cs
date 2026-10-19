using System.Reflection;
using System.Runtime.InteropServices;
using System.Printing;

public sealed class Contracts
{
    [Test]
    public void RuntimeValuesPreserveIdentityAndNull()
    {
        var value = new string(['P', 'r', 'o', 'p', '\0', '\u03A9']);
        var first = new PrintSystemObjectPropertyChangedEventArgs(value);
        var second = new PrintSystemObjectPropertyChangedEventArgs(string.Empty);
        var nullValue = new PrintSystemObjectPropertyChangedEventArgs(null!);

        Require(first is EventArgs, "EventArgs inheritance");
        Require(first is IDisposable, "IDisposable implementation");
        Require(ReferenceEquals(value, first.PropertyName), "String reference identity");
        Require(second.PropertyName.Length == 0, "Empty string preservation");
        Require(nullValue.PropertyName is null, "Oblivious null preservation");
        Require(ReferenceEquals(value, first.PropertyName), "Independent instance state");
    }

    [Test]
    public void DisposalUsesTheCanonicalVirtualPath()
    {
        var args = new TrackingArgs("tracked");
        args.Dispose();
        ((IDisposable)args).Dispose();

        Require(args.DisposingValues.Count == 2, "Repeated disposal remains observable to overrides");
        Require(args.DisposingValues.All(static value => value), "Public disposal passes true");
        Require(args.PropertyName == "tracked", "Disposal preserves payload");

        var basePath = new BasePathArgs("base");
        basePath.CallBase(false);
        basePath.CallBase(true);
        Require(basePath.PropertyName == "base", "Both protected base paths preserve payload");
    }

    [Test]
    public void ConcurrentReadsRemainStable()
    {
        var value = Guid.NewGuid().ToString("D");
        var args = new PrintSystemObjectPropertyChangedEventArgs(value);
        var failures = 0;

        Parallel.For(0, 1024, _ =>
        {
            if (!ReferenceEquals(value, args.PropertyName))
            {
                Interlocked.Increment(ref failures);
            }
        });

        Require(failures == 0, "Concurrent reads retain the stored reference");
    }

    [Test]
    public void PublicAndProtectedMetadataMatchesReferenceContract()
    {
        var type = typeof(PrintSystemObjectPropertyChangedEventArgs);
        Require(type.Assembly.GetName().Name == "System.Printing", "Physical assembly owner");
        Require(type.Namespace == "System.Printing", "Namespace");
        Require(type.IsPublic && !type.IsAbstract && !type.IsSealed, "Open public class shape");
        Require(type.IsAutoLayout && type.BaseType == typeof(EventArgs), "Layout and base type");
        Require(type.GetInterfaces().SequenceEqual([typeof(IDisposable)]), "Single IDisposable interface");
        Require(!HasNullableMetadata(type), "Type nullability is oblivious");

        var constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(constructors.Length == 1, "Exactly one public constructor");
        var constructorParameter = constructors[0].GetParameters().Single();
        Require(constructorParameter.Name == "eventName" && constructorParameter.ParameterType == typeof(string), "Constructor signature");
        Require(!HasNullableMetadata(constructors[0]) && !HasNullableMetadata(constructorParameter), "Constructor nullability is oblivious");

        var property = type.GetProperty(nameof(PrintSystemObjectPropertyChangedEventArgs.PropertyName), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        Require(property.PropertyType == typeof(string) && property.CanRead && !property.CanWrite, "Getter-only string property");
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
        Require(declaredFields.Length == 1 && declaredFields[0].Name == "propertyName", "Canonical private storage name");
        Require(declaredFields[0].FieldType == typeof(string) && !declaredFields[0].IsInitOnly, "Canonical mutable string storage metadata");
        Require(type.GetEvents(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length == 0, "No declared events");
    }

    [Test]
    public void CandidateIlRetainsRuntimeDisposalAndStorageOperations()
    {
        var type = typeof(PrintSystemObjectPropertyChangedEventArgs);
        var constructor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Single();
        var getter = type.GetProperty(nameof(PrintSystemObjectPropertyChangedEventArgs.PropertyName))!.GetMethod!;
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

    private sealed class TrackingArgs(string eventName) : PrintSystemObjectPropertyChangedEventArgs(eventName)
    {
        internal List<bool> DisposingValues { get; } = [];

        protected override void Dispose(bool A_0)
        {
            DisposingValues.Add(A_0);
            base.Dispose(A_0);
        }
    }

    private sealed class BasePathArgs(string eventName) : PrintSystemObjectPropertyChangedEventArgs(eventName)
    {
        internal void CallBase(bool disposing) => base.Dispose(disposing);
    }
}

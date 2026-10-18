using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;
using Caller = MarkupPrimitivesContractReferenceCallerV1859;

#nullable disable

public static class Fixture
{
    public static readonly Dictionary<string, object> Values = new(StringComparer.Ordinal);
    public static IEnumerable<MarkupProperty> PropertyResult;
    public static Exception PropertyFailure;
    public static Exception ContextFailure;
    public static IValueSerializerContext LastContext;
    public static bool LastMap;
    public static int PropertyCalls;
    public static int ContextCalls;
    public static int VerificationCalls;

    public static void VerifySerializableOverride() => VerificationCalls++;

    public static object Read(string key) => Values[key];

    public static IEnumerable<MarkupProperty> GetProperties(bool mapToConstructorArgs)
    {
        PropertyCalls++;
        LastMap = mapToConstructorArgs;
        if (PropertyFailure is not null) throw PropertyFailure;
        return PropertyResult;
    }

    public static void AssignContext(IValueSerializerContext context)
    {
        ContextCalls++;
        LastContext = context;
        if (ContextFailure is not null) throw ContextFailure;
    }

    internal static void Verify()
    {
        Caller.VerifyOwners();
        var item = (MarkupObject)Create(typeof(MarkupObject), false);
        var property = (MarkupProperty)Create(typeof(MarkupProperty), false);
        var overrideItem = (MarkupObject)Create(typeof(MarkupObject), true);
        var overrideProperty = (MarkupProperty)Create(typeof(MarkupProperty), true);
        var attributes = new AttributeCollection(new DescriptionAttribute("sentinel"));
        var instance = new object();
        var references = new Unenumerable<Type>();
        var items = new Unenumerable<MarkupObject>();
        var properties = new Unenumerable<MarkupProperty>();
        Values["MarkupObject.get_ObjectType"] = typeof(Fixture);
        Values["MarkupObject.get_Instance"] = instance;
        Values["MarkupObject.get_Attributes"] = attributes;
        Caller.VerifyObject(item, typeof(Fixture), instance, attributes);
        foreach (var key in new[] { "get_ObjectType", "get_Instance", "get_Attributes" }) Values["MarkupObject." + key] = null;
        Caller.VerifyObject(item, null, null, null);

        PropertyResult = properties;
        Require(ReferenceEquals(Caller.Properties(item), properties), "base Properties preserves enumerable identity");
        Require(LastMap && PropertyCalls == 1, "base Properties calls actual internal override once with true");
        PropertyResult = null;
        Require(Caller.Properties(item) is null && PropertyCalls == 2, "base Properties preserves null");
        var failure = new SentinelException();
        PropertyFailure = failure;
        ExpectSame(() => _ = Caller.Properties(item), failure);
        PropertyFailure = null;
        Require(PropertyCalls == 3 && LastMap, "base Properties propagates exact override exception");
        Values["Override.get_Properties"] = properties;
        Require(ReferenceEquals(Caller.Properties(overrideItem), properties) && PropertyCalls == 3, "Properties public override dispatch");

        var internalGet = typeof(MarkupObject).GetMethod("GetProperties", BindingFlags.NonPublic | BindingFlags.Instance);
        Require(internalGet.IsAbstract && internalGet.IsAssembly, "internal abstract GetProperties slot");
        PropertyResult = properties;
        Require(ReferenceEquals(internalGet.Invoke(item, [false]), properties) && !LastMap && PropertyCalls == 4, "internal false argument identity");

        var context = new PoisonContext();
        Caller.AssignRootContext(item, context);
        Require(ReferenceEquals(LastContext, context) && ContextCalls == 1, "root context identity dispatch");
        Caller.AssignRootContext(item, null);
        Require(LastContext is null && ContextCalls == 2, "null context dispatch");
        ContextFailure = failure;
        ExpectSame(() => Caller.AssignRootContext(item, context), failure);
        ContextFailure = null;

        Values["MarkupProperty.get_Name"] = "name";
        Values["MarkupProperty.get_PropertyType"] = typeof(Fixture);
        Values["MarkupProperty.get_Value"] = instance;
        Values["MarkupProperty.get_StringValue"] = "text";
        Values["MarkupProperty.get_TypeReferences"] = references;
        Values["MarkupProperty.get_Items"] = items;
        Values["MarkupProperty.get_Attributes"] = attributes;
        Caller.VerifyProperty(property, "name", typeof(Fixture), instance, "text", references, items, attributes);
        Caller.VerifyDefaults(property);
        foreach (var key in Values.Keys.Where(k => k.StartsWith("MarkupProperty.", StringComparison.Ordinal)).ToArray()) Values[key] = null;
        Caller.VerifyProperty(property, null, null, null, null, null, null, null);
        Caller.VerifyDefaults(property);

        var descriptor = TypeDescriptor.GetProperties(typeof(DescriptorOwner))[nameof(DescriptorOwner.Value)];
        var dependency = DependencyProperty.Register("MarkupPrimitive1859", typeof(string), typeof(DescriptorOwner));
        Values["Override.get_PropertyDescriptor"] = descriptor;
        Values["Override.get_DependencyProperty"] = dependency;
        foreach (var name in new[] { "IsAttached", "IsConstructorArgument", "IsValueAsString", "IsContent", "IsKey", "IsComposite" }) Values["Override.get_" + name] = true;
        Caller.VerifyOverrides(overrideProperty, descriptor, dependency);

        var collection = typeof(MarkupProperty).GetProperty("IsCollectionProperty", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var (type, expected) in new (Type, bool)[]
        {
            (typeof(ArrayList), true), (typeof(Hashtable), true), (typeof(int[]), true),
            (typeof(int[,]), true), (typeof(string), false), (typeof(IEnumerable<int>), false),
        })
        {
            Values["MarkupProperty.get_PropertyType"] = type;
            Require((bool)collection.GetValue(property) == expected, "actual internal IsCollectionProperty: " + type);
        }
        // This adversarial Type makes the third OR term reachable independently of IList.
        Values["MarkupProperty.get_PropertyType"] = new ArrayOnlyType();
        Require((bool)collection.GetValue(property), "array-only third term");
        Values["MarkupProperty.get_PropertyType"] = null;
        try { _ = collection.GetValue(property); throw new InvalidOperationException("Expected null PropertyType exception"); }
        catch (TargetInvocationException ex) when (ex.InnerException is NullReferenceException) { }
        var verify = typeof(MarkupProperty).GetMethod("VerifyOnlySerializableTypes", BindingFlags.NonPublic | BindingFlags.Instance);
        verify.Invoke(property, null);
        Require(VerificationCalls == 0, "actual internal verification default is no-op");
        verify.Invoke(overrideProperty, null);
        Require(VerificationCalls == 1, "internal virtual verification override dispatch");
        Console.WriteLine("PASS: actual constructors, all nine public default getters, internal collection branches/no-op, abstract dispatch, identities, nulls, exceptions and overrides through pinned SDK consumer.");
    }

    private static object Create(Type baseType, bool overrideDefaults)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("MarkupPrimitivesProbe" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run);
        var attribute = typeof(System.Runtime.CompilerServices.IgnoresAccessChecksToAttribute).GetConstructor([typeof(string)]);
        assembly.SetCustomAttribute(new CustomAttributeBuilder(attribute, ["WindowsBase"]));
        var type = assembly.DefineDynamicModule("Probe").DefineType("Probe", TypeAttributes.Public | TypeAttributes.Sealed, baseType);
        var baseConstructor = baseType.GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
        Require(baseConstructor is not null && baseConstructor.IsAssembly, "canonical internal constructor");
        var constructor = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, Type.EmptyTypes).GetILGenerator();
        constructor.Emit(OpCodes.Ldarg_0);
        constructor.Emit(OpCodes.Call, baseConstructor);
        constructor.Emit(OpCodes.Ret);
        foreach (var method in baseType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.IsAbstract || (overrideDefaults && m.IsVirtual && (m.IsPublic || m.Name == "VerifyOnlySerializableTypes"))))
        {
            var parameters = method.GetParameters().Select(p => p.ParameterType).ToArray();
            var flags = (method.IsPublic ? MethodAttributes.Public : MethodAttributes.Assembly) | MethodAttributes.Virtual | MethodAttributes.HideBySig;
            if (method.IsSpecialName) flags |= MethodAttributes.SpecialName;
            var builder = type.DefineMethod(method.Name, flags, method.ReturnType, parameters);
            var il = builder.GetILGenerator();
            if (method.Name == "GetProperties")
            {
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Call, typeof(Fixture).GetMethod(nameof(GetProperties)));
            }
            else if (method.Name == "VerifyOnlySerializableTypes")
            {
                il.Emit(OpCodes.Call, typeof(Fixture).GetMethod(nameof(VerifySerializableOverride)));
            }
            else if (method.Name == "AssignRootContext")
            {
                il.Emit(OpCodes.Ldarg_1);
                il.Emit(OpCodes.Call, typeof(Fixture).GetMethod(nameof(AssignContext)));
            }
            else
            {
                il.Emit(OpCodes.Ldstr, (method.IsAbstract ? baseType.Name : "Override") + "." + method.Name);
                il.Emit(OpCodes.Call, typeof(Fixture).GetMethod(nameof(Read)));
                il.Emit(method.ReturnType.IsValueType ? OpCodes.Unbox_Any : OpCodes.Castclass, method.ReturnType);
            }
            il.Emit(OpCodes.Ret);
            type.DefineMethodOverride(builder, method);
        }
        return Activator.CreateInstance(type.CreateType());
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static void ExpectSame(Action action, Exception expected)
    {
        try { action(); }
        catch (Exception actual) when (ReferenceEquals(actual, expected)) { return; }
        throw new InvalidOperationException("Expected original exception identity");
    }

    private sealed class SentinelException : Exception { }
    private sealed class Unenumerable<T> : IEnumerable<T>
    {
        public IEnumerator<T> GetEnumerator() => throw new InvalidOperationException("Unexpected enumeration");
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class ArrayOnlyType() : TypeDelegator(typeof(object))
    {
        protected override bool IsArrayImpl() => true;
    }

    public sealed class DescriptorOwner { public string Value { get; set; } }

    private sealed class PoisonContext : IValueSerializerContext
    {
        public IContainer Container => throw new InvalidOperationException("Unexpected context use");
        public object Instance => throw new InvalidOperationException("Unexpected context use");
        public PropertyDescriptor PropertyDescriptor => throw new InvalidOperationException("Unexpected context use");
        public object GetService(Type serviceType) => throw new InvalidOperationException("Unexpected context use");
        public void OnComponentChanged() => throw new InvalidOperationException("Unexpected context use");
        public bool OnComponentChanging() => throw new InvalidOperationException("Unexpected context use");
        public ValueSerializer GetValueSerializerFor(PropertyDescriptor descriptor) => throw new InvalidOperationException("Unexpected context use");
        public ValueSerializer GetValueSerializerFor(Type type) => throw new InvalidOperationException("Unexpected context use");
    }
}

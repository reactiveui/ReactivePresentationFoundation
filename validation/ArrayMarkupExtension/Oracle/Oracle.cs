using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Windows.Markup;

namespace ArrayNullAdmission;

// SOURCE ONLY. Finite public observations; no runtime type implementation, private reflection or descriptor Invoke.
public static class Oracle
{
    private static readonly object First = new();
    private static readonly object Second = new();
    private static readonly Exception ProviderError = new MarkerException("provider");
    private static readonly List<object> Trace = new();

    public static object Run(string kind, string name, string expectedPath, string expectedSha)
    {
        var owner = typeof(MarkupExtension).Assembly;
        var path = Path.GetFullPath(owner.Location);
        var sha = System.Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        if (path != Path.GetFullPath(expectedPath) || sha != expectedSha
            || AssemblyLoadContext.CurrentContextualReflectionContext != AssemblyLoadContext.GetLoadContext(owner))
        {
            throw new GuardException("Require exact implementation and actual owning contextual scope.");
        }

        ArrayExtension? array = null;
        object? outcome;
        if (name == "identity") outcome = Identity(kind == "null" ? typeof(NullExtension) : typeof(ArrayExtension));
        else outcome = Capture(() => kind == "null" ? NullCase(name) : ArrayCase(name, out array));
        return new { kind, caseName = name, assembly = new { path, sha256 = sha, identity = owner.FullName },
            context = AssemblyLoadContext.CurrentContextualReflectionContext?.Name, thread = Environment.CurrentManagedThreadId,
            outcome, arrayAfter = array is null ? null : State(array), trace = Trace.ToArray() };
    }

    private static object NullCase(string name)
    {
        var extension = new NullExtension();
        var provider = new Services();
        return name switch
        {
            "provide-null" => Describe(extension.ProvideValue(null!)),
            "provider-count" => Describe(extension.ProvideValue(provider)),
            "provider-throws" => Describe(extension.ProvideValue(new Services { Throw = true })),
            "repeated" => new { first = Describe(extension.ProvideValue(provider)), second = Describe(extension.ProvideValue(provider)) },
            "virtual-slot" => Describe(((MarkupExtension)new DerivedNull()).ProvideValue(provider)),
            "descriptor-default" => Convert(typeof(NullExtension), extension, typeof(InstanceDescriptor)),
            "descriptor-wrong" => Convert(typeof(NullExtension), new object(), typeof(InstanceDescriptor)),
            "descriptor-destination-null" => Convert(typeof(NullExtension), extension, null!),
            "from-string" => Describe(TypeDescriptor.GetConverter(typeof(NullExtension)).ConvertFromInvariantString("sample")),
            "to-string" => Convert(typeof(NullExtension), extension, typeof(string)),
            _ => throw new GuardException("Unreviewed null case."),
        };
    }

    private static object ArrayCase(string name, out ArrayExtension? extension)
    {
        extension = null;
        switch (name)
        {
            case "default-state": extension = new ArrayExtension(); return State(extension);
            case "ctor-null-array": extension = new ArrayExtension((Array)null!); return State(extension);
            case "ctor-null-type": extension = new ArrayExtension((Type)null!); return State(extension);
            case "empty-typed": extension = new ArrayExtension(typeof(string)); break;
            case "provide-untyped": extension = new ArrayExtension(); extension.AddChild(First); break;
            case "set-null-type": extension = new ArrayExtension(typeof(object)); extension.Type = null!; return State(extension);
            case "items-stable":
                extension = new ArrayExtension(typeof(object));
                var items = extension.Items;
                items.Add(First);
                var same = ReferenceEquals(items, extension.Items);
                items[0] = Second;
                return new { same, state = State(extension), result = Describe(extension.ProvideValue(null!)) };
            case "item-add-children": extension = new ArrayExtension(typeof(object)); extension.AddChild(First); extension.Items.Add(Second); break;
            case "addtext-null-whitespace": extension = new ArrayExtension(typeof(string)); extension.AddText(null!); extension.AddText("  "); break;
            case "ctor-vector": extension = new ArrayExtension(new[] { 31, 47 }); break;
            case "ctor-snapshot":
                var input = new[] { 31, 47 };
                extension = new ArrayExtension(input);
                input[0] = 61;
                return new { input = Describe(input), state = State(extension), result = Describe(extension.ProvideValue(null!)) };
            case "ctor-reference": extension = new ArrayExtension(new[] { First, Second }); break;
            case "ctor-rectangular": extension = new ArrayExtension(new[,] { { 31, 47 }, { 52, 61 } }); break;
            case "ctor-nonzero-lower":
                var lower = Array.CreateInstance(typeof(int), new[] { 2 }, new[] { 3 });
                lower.SetValue(31, 3); lower.SetValue(47, 4);
                extension = new ArrayExtension(lower); break;
            case "type-mismatch": extension = new ArrayExtension(typeof(int)); extension.AddChild("sample"); break;
            case "value-type-null": extension = new ArrayExtension(typeof(int)); extension.AddChild(null!); break;
            case "provide-repeat":
                extension = new ArrayExtension(typeof(object)); extension.AddChild(First);
                var first = extension.ProvideValue(null!); var second = extension.ProvideValue(null!);
                return new { same = ReferenceEquals(first, second), first = Describe(first), second = Describe(second) };
            case "provider-throws": extension = new ArrayExtension(typeof(object)); extension.AddChild(First); return Describe(extension.ProvideValue(new Services { Throw = true }));
            case "virtual-slot": extension = new DerivedArray(); return Describe(((MarkupExtension)extension).ProvideValue(null!));
            case "typecallback-mutate-items":
            case "typecallback-change-type":
                var target = new ArrayExtension();
                extension = target;
                target.AddChild(First);
                var type = new CallbackType(typeof(object));
                target.Type = type;
                type.Callback = name == "typecallback-mutate-items" ? () => target.Items.Add(Second) : () => target.Type = typeof(string);
                return new { result = Describe(target.ProvideValue(null!)), typeCallbacks = type.Calls, state = State(target) };
            case "descriptor-default": extension = new ArrayExtension(); return Convert(typeof(ArrayExtension), extension, typeof(InstanceDescriptor));
            case "descriptor-typed": extension = new ArrayExtension(typeof(object)); extension.AddChild(First); return Convert(typeof(ArrayExtension), extension, typeof(InstanceDescriptor));
            case "descriptor-wrong": return Convert(typeof(ArrayExtension), new object(), typeof(InstanceDescriptor));
            case "descriptor-destination-null": extension = new ArrayExtension(typeof(object)); return Convert(typeof(ArrayExtension), extension, null!);
            default: throw new GuardException("Unreviewed array case.");
        }
        return Describe(extension.ProvideValue(null!));
    }

    private static object Identity(Type type)
    {
        var converter = TypeDescriptor.GetConverter(type);
        return new { type = type.AssemblyQualifiedName, flags = type.Attributes.ToString(), baseType = type.BaseType?.AssemblyQualifiedName,
            interfaces = type.GetInterfaces().Select(value => value.AssemblyQualifiedName).ToArray(),
            attributes = Attributes(type.GetCustomAttributesData()),
            properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(property => new
            { property.Name, type = property.PropertyType.AssemblyQualifiedName, attributes = Attributes(property.GetCustomAttributesData()),
                converter = TypeDescriptor.GetProperties(type)[property.Name]?.Converter.GetType().AssemblyQualifiedName }).ToArray(),
            converter = new { identity = converter.GetType().AssemblyQualifiedName, owner = converter.GetType().Assembly.Location,
                visible = converter.GetType().IsVisible, fromString = converter.CanConvertFrom(typeof(string)),
                fromDescriptor = converter.CanConvertFrom(typeof(InstanceDescriptor)), toString = converter.CanConvertTo(typeof(string)),
                toDescriptor = converter.CanConvertTo(typeof(InstanceDescriptor)) } };
    }

    private static object Convert(Type type, object value, Type destination) =>
        Describe(TypeDescriptor.GetConverter(type).ConvertTo(null, CultureInfo.InvariantCulture, value, destination));

    private static object State(ArrayExtension extension) => new { type = extension.Type?.AssemblyQualifiedName,
        itemsType = extension.Items.GetType().AssemblyQualifiedName, extension.Items.Count, extension.Items.IsReadOnly,
        extension.Items.IsFixedSize, items = extension.Items.Cast<object?>().Select(Describe).ToArray() };

    private static object Capture(Func<object?> action)
    {
        try { return new { success = true, result = action() }; }
        catch (Exception error) { return new { success = false, error = Error(error) }; }
    }

    private static object Error(Exception error) => new { type = error.GetType().AssemblyQualifiedName,
        guardFailure = error is GuardException, error.HResult, parameter = (error as ArgumentException)?.ParamName,
        error.Message, originalProviderError = ReferenceEquals(error, ProviderError), inner = error.InnerException is null ? null : Error(error.InnerException) };

    private static object Describe(object? value)
    {
        if (value is null) return new { kind = "null" };
        if (ReferenceEquals(value, First)) return new { kind = "first-sentinel" };
        if (ReferenceEquals(value, Second)) return new { kind = "second-sentinel" };
        if (value is Type type) return new { kind = "type", identity = type.AssemblyQualifiedName };
        if (value is string text) return new { kind = "string", value = text };
        if (value is int number) return new { kind = "int32", value = number };
        if (value is Array array) return new { kind = "array", type = array.GetType().AssemblyQualifiedName,
            array.Rank, lengths = Enumerable.Range(0, array.Rank).Select(array.GetLength).ToArray(),
            lowerBounds = Enumerable.Range(0, array.Rank).Select(array.GetLowerBound).ToArray(), items = array.Cast<object?>().Select(Describe).ToArray() };
        if (value is InstanceDescriptor descriptor)
        {
            var member = descriptor.MemberInfo;
            object signature = member switch
            {
                ConstructorInfo ctor when ctor.IsPublic => new { kind = "constructor", declaringType = ctor.DeclaringType?.AssemblyQualifiedName,
                    parameters = ctor.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray() } as object,
                MethodInfo method when method.IsPublic && method.IsStatic => new { kind = "static-method", declaringType = method.DeclaringType?.AssemblyQualifiedName,
                    method.Name, returns = method.ReturnType.AssemblyQualifiedName, parameters = method.GetParameters().Select(parameter => parameter.ParameterType.AssemblyQualifiedName).ToArray() },
                _ => throw new GuardException("Unexpected descriptor member; only public construction/static factory metadata is in scope."),
            };
            return new { kind = "descriptor", signature, descriptor.IsComplete, arguments = descriptor.Arguments.Cast<object?>().Select(Describe).ToArray() };
        }
        return new { kind = "other-public-type", type = value.GetType().AssemblyQualifiedName };
    }

    private static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(attribute => new
    { type = attribute.AttributeType.AssemblyQualifiedName, constructor = attribute.Constructor.ToString(),
        arguments = attribute.ConstructorArguments.Select(argument => new { type = argument.ArgumentType.AssemblyQualifiedName,
            value = argument.Value is Type type ? type.AssemblyQualifiedName : argument.Value }).ToArray(),
        named = attribute.NamedArguments.Select(argument => new { argument.MemberName, argument.IsField, type = argument.TypedValue.ArgumentType.AssemblyQualifiedName,
            value = argument.TypedValue.Value is Type type ? type.AssemblyQualifiedName : argument.TypedValue.Value }).ToArray() }).Cast<object>().ToArray();

    private sealed class Services : IServiceProvider
    {
        public bool Throw { get; init; }
        public object? GetService(Type serviceType)
        {
            Trace.Add(new { point = "service", requested = serviceType.AssemblyQualifiedName, thread = Environment.CurrentManagedThreadId });
            if (Throw) throw ProviderError;
            return null;
        }
    }
    private sealed class DerivedNull : NullExtension
    {
        public override object ProvideValue(IServiceProvider serviceProvider) { Trace.Add(new { point = "derived-null" }); return 31; }
    }
    private sealed class DerivedArray : ArrayExtension
    {
        public override object ProvideValue(IServiceProvider serviceProvider) { Trace.Add(new { point = "derived-array" }); return 47; }
    }
    private sealed class CallbackType(Type type) : TypeDelegator(type)
    {
        public Action? Callback { get; set; }
        public int Calls { get; private set; }
        public override Type UnderlyingSystemType
        {
            get
            {
                Calls++;
                var callback = Callback; Callback = null;
                Trace.Add(new { point = "underlying-system-type", Calls, thread = Environment.CurrentManagedThreadId });
                callback?.Invoke();
                return base.UnderlyingSystemType;
            }
        }
    }
    private sealed class MarkerException(string message) : Exception(message);
    public sealed class GuardException(string message) : Exception(message);
}

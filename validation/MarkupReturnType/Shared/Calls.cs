using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace MarkupReturnTypeFixture;

public static class Calls
{
    public static int Run()
    {
        var empty = new MarkupExtensionReturnTypeAttribute();
        Type emptyType = empty.ReturnType;
        Type nullType = new MarkupExtensionReturnTypeAttribute(null).ReturnType;
        Check(emptyType is null && nullType is null, "Unset/null return types were changed.");
        Check(new MarkupExtensionReturnTypeAttribute(typeof(string)).ReturnType == typeof(string), "The supplied return type was lost.");
        Check(typeof(Derived).GetCustomAttribute<MarkupExtensionReturnTypeAttribute>()!.ReturnType == typeof(string), "Inherited metadata was lost.");
        Check(typeof(Replaced).GetCustomAttribute<MarkupExtensionReturnTypeAttribute>()!.ReturnType == typeof(int), "Local metadata did not replace inherited metadata.");
        var described = (MarkupExtensionReturnTypeAttribute)TypeDescriptor.GetAttributes(typeof(Derived))[typeof(MarkupExtensionReturnTypeAttribute)]!;
        Check(described.ReturnType == typeof(string), "Component-model retrieval did not preserve metadata.");
        var usage = typeof(MarkupExtensionReturnTypeAttribute).GetCustomAttribute<AttributeUsageAttribute>()!;
        Check(usage.ValidOn == AttributeTargets.Class && usage.Inherited && !usage.AllowMultiple, "Attribute usage differs from the public WPF contract.");
        Check(typeof(MarkupExtensionReturnTypeAttribute).IsSealed && typeof(MarkupExtensionReturnTypeAttribute).BaseType == typeof(Attribute), "Attribute inheritance differs from WPF.");
        var nullability = new NullabilityInfoContext();
        Check(nullability.Create(typeof(MarkupExtensionReturnTypeAttribute).GetProperty("ReturnType")!).ReadState == NullabilityState.Unknown, "ReturnType gained nullable annotations.");
        Check(nullability.Create(typeof(MarkupExtensionReturnTypeAttribute).GetConstructor([typeof(Type)])!.GetParameters()[0]).ReadState == NullabilityState.Unknown, "The returnType parameter gained nullable annotations.");
#pragma warning disable CS0618 // Exercise the canonical legacy declarations, including null input.
        var legacy = new MarkupExtensionReturnTypeAttribute(typeof(int), typeof(IDisposable));
        Check(legacy.ReturnType == typeof(int) && legacy.ExpressionType == typeof(IDisposable), "Legacy constructor metadata was lost.");
        Check(new MarkupExtensionReturnTypeAttribute(null, null).ExpressionType is null && empty.ExpressionType is null, "Legacy null/default metadata changed.");
#pragma warning restore CS0618
        var obsoleteConstructor = typeof(MarkupExtensionReturnTypeAttribute).GetConstructor([typeof(Type), typeof(Type)])!.GetCustomAttribute<ObsoleteAttribute>()!;
        var obsoleteProperty = typeof(MarkupExtensionReturnTypeAttribute).GetProperty("ExpressionType")!.GetCustomAttribute<ObsoleteAttribute>()!;
        Check(!obsoleteConstructor.IsError && obsoleteConstructor.Message == "The expressionType argument is not used by the XAML parser. To specify the expected return type, use MarkupExtensionReturnTypeAttribute(Type). To specify custom handling for expression types, use XamlSetMarkupExtensionAttribute.", "The legacy constructor diagnostic differs.");
        Check(!obsoleteProperty.IsError && obsoleteProperty.Message == "This is not used by the XAML parser. Please look at XamlSetMarkupExtensionAttribute.", "The legacy property diagnostic differs.");
        Check(typeof(MarkupExtensionReturnTypeAttribute).GetProperty("ExpressionType")!.GetMethod!.GetCustomAttribute<ObsoleteAttribute>() is null, "Obsolete was incorrectly added to the getter.");
        return 31;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

[MarkupExtensionReturnType(typeof(string))]
public class Annotated;
public sealed class Derived : Annotated;
[MarkupExtensionReturnType(typeof(int))]
public sealed class Replaced : Annotated;

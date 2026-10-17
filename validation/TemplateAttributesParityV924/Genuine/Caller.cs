using System.Reflection;
using System.Windows;

/// <summary>Calls declarations using references emitted against the genuine 10.0.13 contract.</summary>
public static class Caller
{
    public static void Verify()
    {
        var part = new TemplatePartAttribute();
        Check(part.Name is null && part.Type is null);
        foreach (var name in new string?[] { "", "PART_Content", "状态", null })
        foreach (var type in new Type?[] { typeof(string), typeof(List<>), typeof(int).MakeByRefType(), null })
        {
            part.Name = name!;
            part.Type = type!;
            Check(ReferenceEquals(name, part.Name) && ReferenceEquals(type, part.Type));
        }

        var state = new TemplateVisualStateAttribute();
        Check(state.Name is null && state.GroupName is null);
        foreach (var name in new string?[] { "", "Active", "状态", null })
        foreach (var group in new string?[] { "", "CommonStates", null })
        {
            state.Name = name!;
            state.GroupName = group!;
            Check(ReferenceEquals(name, state.Name) && ReferenceEquals(group, state.GroupName));
        }

        var style = new StyleTypedPropertyAttribute();
        Check(style.Property is null && style.StyleTargetType is null);
        foreach (var name in new string?[] { "", "ItemContainerStyle", null })
        foreach (var type in new Type?[] { typeof(object), typeof(Dictionary<,>), null })
        {
            style.Property = name!;
            style.StyleTargetType = type!;
            Check(ReferenceEquals(name, style.Property) && ReferenceEquals(type, style.StyleTargetType));
        }

        var nullability = new NullabilityInfoContext();
        foreach (var type in new[] { typeof(TemplatePartAttribute), typeof(TemplateVisualStateAttribute), typeof(StyleTypedPropertyAttribute) })
        {
            Check(type.IsSealed && type.BaseType == typeof(Attribute));
            var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
            Check(usage.ValidOn == AttributeTargets.Class && usage.AllowMultiple && usage.Inherited);
            Check(typeof(Child).GetCustomAttributes(type, true).Length == 3);
            Check(typeof(Child).GetCustomAttributes(type, false).Length == 1);
            var instance = Activator.CreateInstance(type)!;
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                Check(property.GetValue(instance) is null);
                Check(nullability.Create(property).ReadState == NullabilityState.Unknown && nullability.Create(property).WriteState == NullabilityState.Unknown);
                object value = property.PropertyType == typeof(Type) ? typeof(Caller) : "reflection";
                property.SetValue(instance, value);
                Check(ReferenceEquals(property.GetValue(instance), value));
                property.SetValue(instance, null);
                Check(property.GetValue(instance) is null);
            }
        }
    }

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Template attribute contract failed.");
    }

    [TemplatePart(Name = "A", Type = typeof(string))]
    [TemplatePart(Name = "B", Type = typeof(int))]
    [TemplateVisualState(Name = "A", GroupName = "G")]
    [TemplateVisualState(Name = "B", GroupName = "G")]
    [StyleTypedProperty(Property = "A", StyleTargetType = typeof(string))]
    [StyleTypedProperty(Property = "B", StyleTargetType = typeof(int))]
    private class Parent;

    [TemplatePart]
    [TemplateVisualState]
    [StyleTypedProperty]
    private sealed class Child : Parent;
}

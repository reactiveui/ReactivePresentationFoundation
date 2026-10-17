using System.Reflection;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Resources;

[assembly: AssemblyAssociatedContentFile("assets/../RAW File.txt")]
[assembly: AssemblyAssociatedContentFile(null)]
[assembly: ThemeInfo((ResourceDictionaryLocation)(-7), ResourceDictionaryLocation.ExternalAssembly)]

public static class Caller
{
    public static void Verify()
    {
        foreach (var path in new string?[] { null, "", " ", "a/../B\\C", "内容/%20.txt" })
        {
            var value = new AssemblyAssociatedContentFileAttribute(path!);
            Check(ReferenceEquals(path, value.RelativeContentFilePath));
        }
        foreach (var theme in new[] { int.MinValue, -1, 0, 1, 2, 3, int.MaxValue })
        foreach (var generic in new[] { int.MinValue, -1, 0, 1, 2, 3, int.MaxValue })
        {
            var value = new ThemeInfoAttribute((ResourceDictionaryLocation)theme, (ResourceDictionaryLocation)generic);
            Check((int)value.ThemeDictionaryLocation == theme && (int)value.GenericDictionaryLocation == generic);
        }
        var editing = new TextElementEditingBehaviorAttribute();
        Check(!editing.IsMergeable && !editing.IsTypographicOnly);
        foreach (var merge in new[] { true, false })
        foreach (var typo in new[] { true, false })
        {
            editing.IsMergeable = merge;
            editing.IsTypographicOnly = typo;
            Check(editing.IsMergeable == merge && editing.IsTypographicOnly == typo);
        }
        CheckUsage(typeof(AssemblyAssociatedContentFileAttribute), AttributeTargets.Assembly, true);
        CheckUsage(typeof(ThemeInfoAttribute), AttributeTargets.Assembly, false);
        CheckUsage(typeof(TextElementEditingBehaviorAttribute), AttributeTargets.Class, false);
        var assembly = typeof(Caller).Assembly;
        var contents = assembly.GetCustomAttributes<AssemblyAssociatedContentFileAttribute>().ToArray();
        Check(contents.Length == 2 && contents[0].RelativeContentFilePath == "assets/../RAW File.txt" && contents[1].RelativeContentFilePath is null);
        var themeInfo = assembly.GetCustomAttribute<ThemeInfoAttribute>()!;
        Check((int)themeInfo.ThemeDictionaryLocation == -7 && themeInfo.GenericDictionaryLocation == ResourceDictionaryLocation.ExternalAssembly);
        var inherited = typeof(Child).GetCustomAttribute<TextElementEditingBehaviorAttribute>(true)!;
        Check(inherited.IsMergeable && !inherited.IsTypographicOnly);
        Check(typeof(Child).GetCustomAttribute<TextElementEditingBehaviorAttribute>(false) is null);
        var overridden = typeof(Override).GetCustomAttribute<TextElementEditingBehaviorAttribute>(true)!;
        Check(!overridden.IsMergeable && overridden.IsTypographicOnly);
        var nullability = new NullabilityInfoContext();
        Check(nullability.Create(typeof(AssemblyAssociatedContentFileAttribute).GetProperty("RelativeContentFilePath")!).ReadState == NullabilityState.Unknown);
        Check(nullability.Create(typeof(AssemblyAssociatedContentFileAttribute).GetConstructors()[0].GetParameters()[0]).ReadState == NullabilityState.Unknown);
        foreach (var property in typeof(TextElementEditingBehaviorAttribute).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            var instance = new TextElementEditingBehaviorAttribute();
            Check(Equals(property.GetValue(instance), false));
            property.SetValue(instance, true);
            Check(Equals(property.GetValue(instance), true));
            property.SetValue(instance, false);
            Check(Equals(property.GetValue(instance), false));
        }
        Check(typeof(ThemeInfoAttribute).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).All(p => p.SetMethod is null));
        Check(typeof(AssemblyAssociatedContentFileAttribute).GetProperty("RelativeContentFilePath")!.SetMethod is null);
    }

    private static void CheckUsage(Type type, AttributeTargets targets, bool multiple)
    {
        Check(type.IsPublic && type.IsSealed && type.BaseType == typeof(Attribute));
        var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
        Check(usage.ValidOn == targets && usage.AllowMultiple == multiple && usage.Inherited);
    }

    private static void Check(bool value)
    {
        if (!value) throw new InvalidOperationException("Content metadata attribute contract failed.");
    }

    [TextElementEditingBehavior(IsMergeable = true)]
    private class Parent;
    private sealed class Child : Parent;
    [TextElementEditingBehavior(IsTypographicOnly = true)]
    private sealed class Override : Parent;
}

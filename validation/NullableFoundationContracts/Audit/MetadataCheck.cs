using System.Reflection;

namespace NullableFoundationAudit;

internal static class MetadataCheck
{
    private static readonly (string Assembly, string Type, string Method)[] Selection =
    [
        ("WindowsBase", "System.Windows.Freezable", "CreateInstanceCore"),
        ("WindowsBase", "System.Windows.PropertyMetadata", "OnApply"),
        ("System.Xaml", "System.Windows.Markup.MarkupExtension", "ProvideValue"),
        ("System.Xaml", "System.Windows.Markup.IUriContext", "get_BaseUri"),
        ("System.Xaml", "System.Windows.Markup.IUriContext", "set_BaseUri"),
        ("System.Xaml", "System.Windows.Markup.IProvideValueTarget", "get_TargetObject"),
        ("System.Xaml", "System.Windows.Markup.IProvideValueTarget", "get_TargetProperty"),
        ("PresentationCore", "System.Windows.Media.Animation.DoubleAnimation", "CreateInstanceCore"),
        ("PresentationCore", "System.Windows.Media.MediaPlayer", "CreateInstanceCore"),
        ("PresentationCore", "System.Windows.Media.MediaTimeline", "CreateInstanceCore"),
        ("PresentationCore", "System.Windows.Media.Visual", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.FrameworkElement", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.Controls.Panel", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.Controls.Decorator", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.Controls.Grid", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.Controls.TextBlock", "GetVisualChild"),
        ("PresentationFramework", "System.Windows.Controls.Viewport3D", "GetVisualChild"),
    ];

    internal static int Run(string wpf, string framework, string candidate, string output)
    {
        var referencePaths = new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Select(n => Path.Combine(wpf, n + ".dll")).ToArray();
        var candidatePaths = new[] { "RPF.Core", "RPF.WindowsBase", "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml" }.Select(n => Path.Combine(candidate, n + ".dll")).ToArray();
        using var referenceContext = Context(referencePaths, wpf, framework);
        using var candidateContext = Context(candidatePaths, wpf, framework);
        var referenceAssemblies = referencePaths.Select(referenceContext.LoadFromAssemblyPath).ToDictionary(a => a.GetName().Name!);
        var candidates = candidatePaths.Select(candidateContext.LoadFromAssemblyPath).ToArray();
        var nullability = new NullabilityInfoContext();
        var rows = new List<object>();
        var differences = 0;
        foreach (var (assembly, typeName, methodName) in Selection)
        {
            var referenceType = referenceAssemblies[assembly].GetType(typeName, true)!;
            var candidateType = candidates.Select(a => a.GetType(typeName, false)).FirstOrDefault(t => t is not null) ?? throw new InvalidDataException("Missing candidate: " + typeName);
            var expected = Find(referenceType, methodName);
            var actual = Find(candidateType, methodName);
            var expectedStates = expected.GetParameters().Prepend(expected.ReturnParameter).Select(p => Describe(nullability, p)).ToArray();
            var actualStates = actual.GetParameters().Prepend(actual.ReturnParameter).Select(p => Describe(nullability, p)).ToArray();
            var matches = expectedStates.SequenceEqual(actualStates);
            if (!matches) differences++;
            rows.Add(new { type = typeName, method = methodName, referenceOwner = referenceType.Assembly.GetName().Name, candidateOwner = candidateType.Assembly.GetName().Name, referenceDeclaringType = expected.DeclaringType!.FullName, candidateDeclaringType = actual.DeclaringType!.FullName, expectedStates, actualStates, matches });
        }

        Program.Write(output, new { scope = "Selected public/protected declaration nullability metadata only; inherited candidate slots allowed. No target assembly execution-loading or Microsoft method-body reading; not full API, declaration-placement or behavior certification.", reference = referencePaths.Select(Program.Guard), candidate = candidatePaths.Select(Program.Guard), comparedRows = rows.Count, differences, passed = differences == 0, rows });
        Console.WriteLine($"Nullable declaration rows: {rows.Count}; differences: {differences}");
        return differences == 0 ? 0 : 1;
    }

    private static MethodInfo Find(Type type, string method) => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Single(m => m.Name == method && (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly));

    private static string Describe(NullabilityInfoContext context, ParameterInfo parameter) => Tree(context.Create(parameter));

    private static string Tree(NullabilityInfo info) => $"{info.ReadState}/{info.WriteState}[{string.Join(',', info.GenericTypeArguments.Select(Tree))}]" + (info.ElementType is null ? "" : "element=" + Tree(info.ElementType));

    private static MetadataLoadContext Context(IEnumerable<string> primary, string wpf, string framework)
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in primary.Concat(Directory.GetFiles(wpf, "*.dll")).Concat(Directory.GetFiles(framework, "*.dll"))) paths.TryAdd(AssemblyName.GetAssemblyName(path).Name!, path);
        return new(new PathAssemblyResolver(paths.Values), "System.Runtime");
    }
}

#pragma warning disable CS0618, CA1812
using System.Reflection;
using System.Windows.Markup;

[assembly: RootNamespace("Caller.Root")]

public static class Calls
{
    public static string[] Run()
    {
        var rows = new List<string>();
        string Show(object? value) => value is null ? "<null>" : value is char c ? ((int)c).ToString() : value.ToString()!;
        void Observe(string name, Func<object?> action)
        {
            try { rows.Add(name + "=" + Show(action())); }
            catch (Exception ex) { rows.Add(name + "=!" + ex.GetType().FullName + ":" + (ex is ArgumentException a ? a.ParamName : "") + ":" + ex.Message); }
        }
        foreach (string? name in new string?[] { null, "", "Scope", " ", "a.b", "\0", "é", "😀" })
        {
            string key = "scope:" + Show(name);
            Observe(key, () => { var value = new NameScopePropertyAttribute(name!); return Show(value.Name) + "/" + Show(value.Type); });
            foreach (Type? type in new Type?[] { null, typeof(object), typeof(string), typeof(int), typeof(Generic<>), typeof(int[]) })
                Observe(key + ":" + Show(type), () => { var value = new NameScopePropertyAttribute(name!, type!); return Show(value.Name) + "/" + Show(value.Type); });
        }
        foreach (char opening in new[] { '\0', '(', ')', '[', ']', 'a', ' ', '\ud800', '\uffff' })
        foreach (char closing in new[] { '\0', '(', ')', '[', ']', 'a', ' ', '\udfff', '\uffff' })
            Observe("bracket:" + (int)opening + ":" + (int)closing, () => { var value = new MarkupExtensionBracketCharactersAttribute(opening, closing); return Show(value.OpeningBracket) + "/" + Show(value.ClosingBracket); });
        foreach (Type? initial in new Type?[] { null, typeof(object), typeof(string), typeof(int), typeof(Generic<>), typeof(int[]) })
        {
            var value = new AcceptedMarkupExtensionExpressionTypeAttribute(initial!);
            Observe("accepted:initial:" + Show(initial), () => value.Type);
            foreach (Type? replacement in new Type?[] { null, typeof(string), typeof(Generic<>), typeof(int[]), initial })
                Observe("accepted:set:" + Show(initial) + ":" + Show(replacement), () => { value.Type = replacement!; return value.Type; });
        }
        foreach (string? name in new string?[] { null, "", "Root", " ", "a.b", "\0", "é", "😀" })
            Observe("root:" + Show(name), () => new RootNamespaceAttribute(name!).Namespace);
        Attribute[] samples = { new NameScopePropertyAttribute(null!), new NameScopePropertyAttribute("Scope"), new NameScopePropertyAttribute("Scope", typeof(string)), new MarkupExtensionBracketCharactersAttribute('(', ')'), new AcceptedMarkupExtensionExpressionTypeAttribute(null!), new AcceptedMarkupExtensionExpressionTypeAttribute(typeof(string)), new RootNamespaceAttribute(null!), new RootNamespaceAttribute("Root") };
        foreach (Attribute left in samples)
        {
            object?[] peers = { null, "other", left, Clone(left), samples[(Array.IndexOf(samples, left) + 1) % samples.Length] };
            for (int index = 0; index < peers.Length; index++)
            {
                object? right = peers[index];
                Observe(left.GetType().Name + ":" + Array.IndexOf(samples, left) + ":equals:" + index, () => left.Equals(right));
                Observe(left.GetType().Name + ":" + Array.IndexOf(samples, left) + ":match:" + index, () => left.Match(right));
            }
            Observe(left.GetType().Name + ":typeid:" + Array.IndexOf(samples, left), () => ReferenceEquals(left.TypeId, left.GetType()));
            Observe(left.GetType().Name + ":default:" + Array.IndexOf(samples, left), () => left.IsDefaultAttribute());
            Observe(left.GetType().Name + ":hash:" + Array.IndexOf(samples, left), () => left.GetHashCode() == Clone(left).GetHashCode());
        }
        foreach (Type type in new[] { typeof(NameScopePropertyAttribute), typeof(MarkupExtensionBracketCharactersAttribute), typeof(AcceptedMarkupExtensionExpressionTypeAttribute), typeof(RootNamespaceAttribute) })
        {
            var usage = type.GetCustomAttribute<AttributeUsageAttribute>()!;
            Observe(type.Name + ":usage", () => $"{(int)usage.ValidOn}/{usage.AllowMultiple}/{usage.Inherited}");
        }
        Observe("consumer:scope:inherited", () => { var value = typeof(Child).GetCustomAttribute<NameScopePropertyAttribute>(true)!; return value.Name + "/" + value.Type; });
        Observe("consumer:scope:replacement", () => { var value = typeof(Replacement).GetCustomAttribute<NameScopePropertyAttribute>(true)!; return value.Name + "/" + Show(value.Type); });
        Observe("consumer:brackets", () => string.Join(";", typeof(Host).GetProperty(nameof(Host.Value))!.GetCustomAttributes<MarkupExtensionBracketCharactersAttribute>().Select(a => ((int)a.OpeningBracket) + "/" + ((int)a.ClosingBracket))));
        Observe("consumer:accepted", () => typeof(Host).GetCustomAttributes<AcceptedMarkupExtensionExpressionTypeAttribute>().First().Type);
        Observe("consumer:root", () => typeof(Calls).Assembly.GetCustomAttribute<RootNamespaceAttribute>()!.Namespace);
        Observe("consumer:accepted:inherited", () => string.Join(";", typeof(AcceptedChild).GetCustomAttributes<AcceptedMarkupExtensionExpressionTypeAttribute>(true).Select(a => a.Type)));
        Observe("consumer:accepted:derivedEquality", () => new AcceptedDerived(typeof(string)).Equals(new AcceptedMarkupExtensionExpressionTypeAttribute(typeof(string))));
        Observe("consumer:accepted:derivedTypeId", () => ReferenceEquals(new AcceptedDerived(typeof(string)).TypeId, typeof(AcceptedDerived)));
        return rows.ToArray();
    }
    private static Attribute Clone(Attribute value) => value switch
    {
        NameScopePropertyAttribute a => new NameScopePropertyAttribute(a.Name, a.Type),
        MarkupExtensionBracketCharactersAttribute a => new MarkupExtensionBracketCharactersAttribute(a.OpeningBracket, a.ClosingBracket),
        AcceptedMarkupExtensionExpressionTypeAttribute a => new AcceptedMarkupExtensionExpressionTypeAttribute(a.Type),
        RootNamespaceAttribute a => new RootNamespaceAttribute(a.Namespace),
        _ => throw new InvalidOperationException(),
    };
    private sealed class Generic<T>;
    [AcceptedMarkupExtensionExpressionType(typeof(object)), AcceptedMarkupExtensionExpressionType(typeof(string))]
    private class AcceptedParent;
    [AcceptedMarkupExtensionExpressionType(typeof(int))]
    private sealed class AcceptedChild : AcceptedParent;
    private sealed class AcceptedDerived(Type type) : AcceptedMarkupExtensionExpressionTypeAttribute(type);
    [NameScopeProperty("Scope", typeof(Host))] private class Parent;
    private sealed class Child : Parent;
    [NameScopeProperty("Replacement")] private sealed class Replacement : Parent;
    [AcceptedMarkupExtensionExpressionType(typeof(string)), AcceptedMarkupExtensionExpressionType(typeof(int))]
    private sealed class Host
    {
        [MarkupExtensionBracketCharacters('(', ')'), MarkupExtensionBracketCharacters('[', ']')]
        public string? Value { get; set; }
    }
}

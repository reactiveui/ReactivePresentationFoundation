using System.Windows;
using System.Windows.Markup;

namespace OrdinaryWpfNameScopeNullableInputs;

public static class Caller
{
    public static object InterfaceLookup(INameScope scope, string? name) => scope.FindName(name);

    public static object ConcreteLookup(NameScope scope, string? name) => scope.FindName(name);

    public static void InterfaceRegistration(INameScope scope, string? name, object? value) => scope.RegisterName(name, value);

    public static void ConcreteRegistration(NameScope scope, string? name, object? value) => scope.RegisterName(name, value);

    public static void InterfaceRemoval(INameScope scope, string? name) => scope.UnregisterName(name);

    public static void ConcreteRemoval(NameScope scope, string? name) => scope.UnregisterName(name);

    public static INameScope AttachedLookup(DependencyObject? owner) => NameScope.GetNameScope(owner);

    public static void AttachedReplacement(DependencyObject? owner, INameScope? value) => NameScope.SetNameScope(owner, value);

    public static ICollection<string?> Keys(NameScope scope) => scope.Keys;

    public static ICollection<object?> Values(NameScope scope) => scope.Values;

    public static object Indexer(NameScope scope, string? key) => scope[key];

    public static void Copy(NameScope scope, KeyValuePair<string?, object?>[]? destination) => scope.CopyTo(destination, 0);
}

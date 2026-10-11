using System.Windows;
using System.Windows.Markup;

namespace OrdinaryWpfNameScopeNullableSignatures;

public static class Caller
{
    public static object RegisteredInterfaceLookup(INameScope scope)
    {
        var value = new object();
        scope.RegisterName("Known", value);
        return scope.FindName("Known");
    }

    public static object RegisteredConcreteLookup()
    {
        var scope = new NameScope();
        var value = new object();
        scope.RegisterName("Known", value);
        return scope.FindName("Known");
    }

    public static INameScope RegisteredAttachedLookup()
    {
        var owner = new DependencyObject();
        var scope = new NameScope();
        NameScope.SetNameScope(owner, scope);
        return NameScope.GetNameScope(owner);
    }
}

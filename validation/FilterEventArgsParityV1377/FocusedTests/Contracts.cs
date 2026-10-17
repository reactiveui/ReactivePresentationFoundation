using System.Reflection;
using System.Windows.Data;

public sealed class Contracts
{
    [Test]
    public void ExactInternalConstructorAndPublicContract()
    {
        var type = typeof(FilterEventArgs);
        Require(type.IsPublic && !type.IsSealed && type.BaseType == typeof(EventArgs), "Public unsealed EventArgs");
        Require(type.GetConstructors().Length == 0, "No public constructors");
        var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Require(constructors.Length == 1, "Exactly one constructor");
        var constructor = constructors.Single();
        Require(constructor.IsAssembly && !constructor.IsFamily && !constructor.IsFamilyOrAssembly, "Exactly internal accessibility");
        var parameters = constructor.GetParameters();
        Require(parameters.Length == 1 && parameters[0].ParameterType == typeof(object) && parameters[0].Name == "item" && !parameters[0].IsOptional, "Canonical item parameter");
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Require(properties.Length == 2, "Only two properties");
        Require(type.GetProperty("Item")!.PropertyType == typeof(object) && type.GetProperty("Item")!.GetMethod!.IsPublic && type.GetProperty("Item")!.SetMethod is null, "Read-only object Item");
        var accepted = type.GetProperty("Accepted")!;
        Require(accepted.PropertyType == typeof(bool) && accepted.GetMethod!.IsPublic && accepted.SetMethod!.IsPublic, "Read-write bool Accepted");
        foreach (var item in new object?[] { null, new object(), "value", 42 })
        {
            var args = (FilterEventArgs)constructor.Invoke(new[] { item });
            Require(ReferenceEquals(FilterEventArgsGenuineCalls.Item(args), item), "Exact reference identity, including null and boxed values");
            Require(FilterEventArgsGenuineCalls.Accepted(args), "Initially accepted");
            foreach (var value in new[] { false, false, true, true, false, true })
            {
                FilterEventArgsGenuineCalls.SetAccepted(args, value);
                Require(FilterEventArgsGenuineCalls.Accepted(args) == value, "Accepted round trip");
                Require(ReferenceEquals(FilterEventArgsGenuineCalls.Item(args), item), "Item unchanged");
            }
        }
        var first = (FilterEventArgs)constructor.Invoke(new object?[] { null });
        var second = (FilterEventArgs)constructor.Invoke(new object?[] { null });
        first.Accepted = false;
        Require(!first.Accepted && second.Accepted, "Independent instances");
    }

    private static void Require(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }
}

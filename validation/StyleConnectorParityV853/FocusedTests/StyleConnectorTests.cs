using System.Reflection;
using System.Windows.Markup;

public sealed class StyleConnectorTests
{
    [Test]
    public void GenuineReferenceCompiledConsumerDispatchesToProductInterface()
    {
        if (StyleConnectorReferenceCalls.Run() != "three-dispatches-identity-and-null-preserved")
            throw new InvalidOperationException("Reference consumer failed dispatch validation.");
    }

    [Test]
    public void InterfaceHasOnlyTheDeclaredObliviousConnectContract()
    {
        var type = typeof(IStyleConnector);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        if (!type.IsPublic || !type.IsInterface || type.GetInterfaces().Length != 0 || methods.Length != 1)
            throw new InvalidOperationException("Unexpected interface shape.");
        var method = methods[0];
        var parameters = method.GetParameters();
        if (method.Name != "Connect" || method.ReturnType != typeof(void) || !method.IsAbstract || parameters.Length != 2
            || parameters[0].Name != "connectionId" || parameters[0].ParameterType != typeof(int)
            || parameters[1].Name != "target" || parameters[1].ParameterType != typeof(object)
            || parameters.Any(p => p.HasDefaultValue || p.IsOptional || p.IsIn || p.IsOut)
            || new NullabilityInfoContext().Create(parameters[1]).ReadState != NullabilityState.Unknown)
            throw new InvalidOperationException("Unexpected Connect signature.");
    }
}

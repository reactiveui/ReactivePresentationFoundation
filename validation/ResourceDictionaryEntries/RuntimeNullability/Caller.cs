using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

public static class ResourceDictionaryEntryCalls
{
    public static object ReflectionObservation()
    {
        var type = typeof(System.Windows.ResourceDictionary);
        var property = type.GetProperty("Item")!;
        var context = new NullabilityInfoContext();
        return new
        {
            implementation = new { type.Assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(type.Assembly.Location))), context = AssemblyLoadContext.GetLoadContext(type.Assembly)?.Name, isDefault = AssemblyLoadContext.GetLoadContext(type.Assembly) == AssemblyLoadContext.Default },
            typeAttributes = type.CustomAttributes.Select(a => a.ToString()).ToArray(),
            property = new { runtimeMemberType = property.GetType().FullName, state = context.Create(property).ReadState.ToString(), attributes = property.CustomAttributes.Select(a => a.ToString()).ToArray() },
            indexParameters = property.GetIndexParameters().Select(p => Describe(p, context)).ToArray(),
            getter = new { attributes = property.GetMethod!.CustomAttributes.Select(a => a.ToString()).ToArray(), parameters = property.GetMethod.GetParameters().Select(p => Describe(p, context)).ToArray(), returns = Describe(property.GetMethod.ReturnParameter, context) },
            setter = new { attributes = property.SetMethod!.CustomAttributes.Select(a => a.ToString()).ToArray(), parameters = property.SetMethod.GetParameters().Select(p => Describe(p, context)).ToArray() },
        };
    }

    private static object Describe(ParameterInfo parameter, NullabilityInfoContext context) => new { parameter.Name, member = parameter.Member.ToString(), memberRuntimeType = parameter.Member.GetType().FullName, readState = context.Create(parameter).ReadState.ToString(), writeState = context.Create(parameter).WriteState.ToString(), rawAttributes = parameter.CustomAttributes.Select(a => a.ToString()).ToArray() };
}

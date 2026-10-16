using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Input;
using System.Windows.Markup;
using ModifierKeysSerializerValidation;

public sealed class Contracts
{
    [Test]
    public void IndependentPrelaunchIdentityAndPublicContract()
    {
        var actor = typeof(ModifierKeysValueSerializer).Assembly;
        Equal(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXPECTED_ACTOR_PATH"),actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXPECTED_MVID")!),actor.ManifestModule.ModuleVersionId);
        var caller = typeof(Calls).Assembly;
        Equal(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXPECTED_CALLER_PATH"),caller.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXPECTED_CALLER_MVID")!),caller.ManifestModule.ModuleVersionId);
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXECUTION_RECEIPT")!));
        var coverage = Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_COVERAGE") == "1";
        Equal(coverage,receipt.RootElement.GetProperty("coverage").GetBoolean());
        if(!coverage) Equal(receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString(),Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
        var type = typeof(ModifierKeysValueSerializer);
        Equal(typeof(ValueSerializer),type.BaseType);
        Equal(false,type.IsSealed);
        Equal(true,type.GetConstructor(Type.EmptyTypes)!.IsPublic);
        Equal(0,type.GetInterfaces().Length);
        Equal(0,type.GetFields(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Length);
        Equal(0,type.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Length);
        var methods = type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).ToArray();
        Equal(4,methods.Length);
        var nullability = new NullabilityInfoContext();
        foreach(var method in methods)
        {
            Equal(true,method.IsVirtual);
            Equal(false,method.IsFinal);
            Equal(false,method.IsStatic);
            Equal("value,context",string.Join(",",method.GetParameters().Select(p => p.Name)));
            foreach(var parameter in method.GetParameters()) Equal(NullabilityState.Unknown,nullability.Create(parameter).ReadState);
            if(!method.ReturnType.IsValueType) Equal(NullabilityState.Unknown,nullability.Create(method.ReturnParameter).ReadState);
        }
        var attribute = typeof(ModifierKeys).GetCustomAttributesData().Single(a => a.AttributeType == typeof(ValueSerializerAttribute));
        Equal(typeof(Type),attribute.Constructor.GetParameters().Single().ParameterType);
        Equal(type,attribute.ConstructorArguments.Single().Value);
        Equal(type,Calls.Discover()!.GetType());
        Equal(type,ValueSerializer.GetSerializerFor(System.ComponentModel.TypeDescriptor.GetProperties(typeof(Shortcut))[nameof(Shortcut.Modifiers)]!)!.GetType());
    }

    [Test]
    public void GenuineTypedCallerAndProviderOracle()
    {
        using var expected = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_ORACLE")!));
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_EXECUTION_RECEIPT")!));
        Equal(receipt.RootElement.GetProperty("oracleHash").GetString(),Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_ORACLE")!))));
        using var actual = JsonDocument.Parse(SerializerMatrix.Run());
        Equal(expected.RootElement.GetProperty("observations").GetRawText(),actual.RootElement.GetProperty("observations").GetRawText());
        File.WriteAllText(Environment.GetEnvironmentVariable("MODIFIER_SERIALIZER_OBSERVATION")!,actual.RootElement.GetRawText());
    }

    private static void Equal(object? expected,object? actual) { if(!Equals(expected,actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    public sealed class Shortcut { public ModifierKeys Modifiers { get; set; } }
}

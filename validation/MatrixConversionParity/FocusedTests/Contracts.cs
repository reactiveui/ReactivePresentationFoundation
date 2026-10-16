using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Converters;
using System.Windows.Markup;
using MatrixConversionValidation;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public void IndependentPrelaunchIdentityAndPublicContract()
    {
        var actor = typeof(MatrixValueSerializer).Assembly;
        Equal(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_ACTOR_PATH"),actor.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_MVID")!),actor.ManifestModule.ModuleVersionId);
        var caller = typeof(Calls).Assembly;
        Equal(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_PATH"),caller.Location);
        Equal(Guid.Parse(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXPECTED_CALLER_MVID")!),caller.ManifestModule.ModuleVersionId);
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXECUTION_RECEIPT")!));
        var coverage = Environment.GetEnvironmentVariable("MATRIX_CONVERSION_COVERAGE") == "1";
        Equal(coverage,receipt.RootElement.GetProperty("coverage").GetBoolean());
        if(!coverage) Equal(receipt.RootElement.GetProperty("files").GetProperty(actor.Location).GetString(),Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actor.Location))));
        foreach(var type in new[] { typeof(MatrixValueSerializer), typeof(MatrixConverter) })
        {
            Equal(type == typeof(MatrixConverter) ? typeof(System.ComponentModel.TypeConverter) : typeof(ValueSerializer),type.BaseType);
            Equal(type == typeof(MatrixConverter),type.IsSealed);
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
                foreach(var parameter in method.GetParameters()) Equal(NullabilityState.Unknown,nullability.Create(parameter).ReadState);
                if(!method.ReturnType.IsValueType) Equal(NullabilityState.Unknown,nullability.Create(method.ReturnParameter).ReadState);
            }
        }
        var attribute = typeof(Matrix).GetCustomAttributesData().Single(a => a.AttributeType == typeof(ValueSerializerAttribute));
        Equal(typeof(Type),attribute.Constructor.GetParameters().Single().ParameterType);
        Equal(typeof(MatrixValueSerializer),attribute.ConstructorArguments.Single().Value);
        Equal(typeof(MatrixValueSerializer),Calls.Discover()!.GetType());
        Equal(typeof(MatrixValueSerializer),ValueSerializer.GetSerializerFor(System.ComponentModel.TypeDescriptor.GetProperties(typeof(Bounds))[nameof(Bounds.Value)]!)!.GetType());
        var matrixNullability = new NullabilityInfoContext();
        foreach(var method in typeof(Matrix).GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly))
        {
            foreach(var parameter in method.GetParameters().Where(p => !p.ParameterType.IsValueType)) Equal(NullabilityState.Unknown,matrixNullability.Create(parameter).ReadState);
            if(!method.ReturnType.IsValueType) Equal(NullabilityState.Unknown,matrixNullability.Create(method.ReturnParameter).ReadState);
        }
    }

    [Test]
    public void GenuineTypedCallerAndProviderOracle()
    {
        using var expected = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_ORACLE")!));
        using var receipt = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_EXECUTION_RECEIPT")!));
        Equal(receipt.RootElement.GetProperty("oracleHash").GetString(),Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_ORACLE")!))));
        using var actual = JsonDocument.Parse(SerializerMatrix.Run());
        File.WriteAllText(Environment.GetEnvironmentVariable("MATRIX_CONVERSION_OBSERVATION")!,actual.RootElement.GetRawText());
        var expectedRows = expected.RootElement.GetProperty("observations").EnumerateArray().ToArray();
        var actualRows = actual.RootElement.GetProperty("observations").EnumerateArray().ToArray();
        Equal(expectedRows.Length,actualRows.Length);
        var errors = expectedRows.Zip(actualRows).Select((pair,index) => pair.First.GetRawText() == pair.Second.GetRawText() ? null : $"row {index}: expected {pair.First}; actual {pair.Second}").Where(s => s is not null).ToArray();
        if(errors.Length != 0) throw new InvalidOperationException(string.Join(Environment.NewLine,errors));
    }

    private static void Equal(object? expected,object? actual) { if(!Equals(expected,actual)) throw new InvalidOperationException($"Expected {expected ?? "<null>"}; got {actual ?? "<null>"}."); }
    public sealed class Bounds { public Matrix Value { get; set; } }
}

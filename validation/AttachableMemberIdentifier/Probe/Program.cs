using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Xaml.AttachableMemberIdentifier", true)!;
object New(Type? owner, string? name) => Activator.CreateInstance(type, [owner, name])!;
object? Call(object value, string method, Type[] signature, params object?[] arguments) => type.GetMethod(method, signature)!.Invoke(value, arguments);
object Capture(Func<object?> action)
{
    try { return new { value = action() }; }
    catch (Exception error) { var actual = error is TargetInvocationException tie ? tie.InnerException! : error; return new { error = actual.GetType().FullName, parameter = (actual as ArgumentException)?.ParamName, actual.Message }; }
}
var owners = new Type?[] { null, typeof(string), typeof(int), typeof(List<>), typeof(List<string>), typeof(Nested), typeof(int[]), new NamedType(0, "Synthetic.Full", "SyntheticText"), new NamedType(17, null, "SyntheticText"), new NamedType(int.MaxValue,"Max","Max"), new NamedType(int.MinValue,"Min","Min") };
var names = new string?[] { null, "", "Name", "name", "A.B", " white space ", "\0", "😀" };
var rows = new List<object>();
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
foreach (var owner in owners)
foreach (var name in names)
{
    rows.Add(new { kind = "value", owner = owner?.ToString(), name, result = Capture(() =>
    {
        var instance = New(owner, name);
        return new { ownerSame = ReferenceEquals(owner, type.GetProperty("DeclaringType")!.GetValue(instance)), nameSame = ReferenceEquals(name, type.GetProperty("MemberName")!.GetValue(instance)), text = Capture(() => instance.ToString()), hash = Capture(() => instance.GetHashCode()), hashFormula = instance.GetHashCode() == unchecked(((owner?.GetHashCode() ?? 0) * 33) ^ (name?.GetHashCode() ?? 0)) };
    }) });
}
var values = new object?[] { null, New(null,null), New(null,null), New(typeof(string),null), New(null,"Name"), New(typeof(string),"Name"), New(typeof(string),new string("Name".ToCharArray())), New(typeof(int),"Name"), New(typeof(string),"name"), New(new NamedType(11,"A","A"),"Name"), New(new NamedType(11,"A","A"),"Name") };
for (var l = 0; l < values.Length; l++)
for (var r = 0; r < values.Length; r++)
{
    var left = values[l]; var right = values[r];
    rows.Add(new { kind = "equality", l, r, typed = left is null ? null : Capture(() => Call(left, "Equals", [type], right)), objects = left is null ? null : Capture(() => Call(left,"Equals",[typeof(object)],right)), eq = Capture(() => type.GetMethod("op_Equality")!.Invoke(null,[left,right])), ne = Capture(() => type.GetMethod("op_Inequality")!.Invoke(null,[left,right])) });
}
foreach (var other in new object[] { "Name", typeof(string), 1, new object() }) rows.Add(new { kind = "unrelated", other = other.GetType().FullName, result = Capture(() => Call(values[5]!, "Equals", [typeof(object)], other)) });
var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("IdentifierDerivedProbe"), AssemblyBuilderAccess.Run).DefineDynamicModule("Probe");
var builder = module.DefineType("DerivedIdentifier", TypeAttributes.Public, type);
var ctor = builder.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, [typeof(Type), typeof(string)]);
var il = ctor.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldarg_2); il.Emit(OpCodes.Call,type.GetConstructor([typeof(Type),typeof(string)])!); il.Emit(OpCodes.Ret);
var equals = builder.DefineMethod("Equals",MethodAttributes.Public|MethodAttributes.Virtual|MethodAttributes.HideBySig,typeof(bool),[typeof(object)]);
il = equals.GetILGenerator(); il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Ret);
builder.DefineMethodOverride(equals,typeof(object).GetMethod("Equals",[typeof(object)])!);
var derivedType = builder.CreateType()!;
var derived = Activator.CreateInstance(derivedType,[typeof(string),"Other"])!;
foreach (var pair in new[] { new object?[] {derived,values[5]},new object?[] {values[5],derived},new object?[] {derived,null},new object?[] {null,derived} })
rows.Add(new { kind="derived", leftDerived=ReferenceEquals(pair[0],derived), rightDerived=ReferenceEquals(pair[1],derived), typed=pair[0] is null ? null : Capture(()=>Call(pair[0]!,"Equals",[type],pair[1])), objects=pair[0] is null ? null : Capture(()=>Call(pair[0]!,"Equals",[typeof(object)],pair[1])), eq=Capture(()=>type.GetMethod("op_Equality")!.Invoke(null,pair)), ne=Capture(()=>type.GetMethod("op_Inequality")!.Invoke(null,pair)) });
File.WriteAllText(args[1],JsonSerializer.Serialize(new { assembly = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), rows },new JsonSerializerOptions {WriteIndented=true}));
public class Nested { }
public sealed class NamedType(int hash, string? fullName, string text) : TypeDelegator(typeof(string)), IFormattable
{
    public override int GetHashCode() => hash;
    public override string? FullName => fullName;
    public override string ToString() => text;
    public string ToString(string? format, IFormatProvider? provider) => provider is CultureInfo culture ? "Formatted:" + culture.Name : "ProviderNull:" + provider?.GetType().FullName;
}

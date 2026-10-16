using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var path = Path.GetFullPath(args[0]);
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
var type = assembly.GetType("System.Xaml.XamlSchemaContextSettings", true)!;
var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).OrderBy(p => p.Name, StringComparer.Ordinal).ToArray();
object New() => Activator.CreateInstance(type)!;
object Copy(object? source) => Activator.CreateInstance(type, [source])!;
bool[] Read(object settings) => properties.Select(p => (bool)p.GetValue(settings)!).ToArray();
void Write(object settings, int mask)
{
    for (var i = 0; i < properties.Length; i++) properties[i].SetValue(settings, (mask & (1 << i)) != 0);
}
var rows = new List<object> { new { name = "default", state = Read(New()) } };
try { rows.Add(new { name = "null-copy", state = Read(Copy(null)) }); }
catch (TargetInvocationException error) { rows.Add(new { name = "null-copy", error = error.InnerException!.GetType().FullName, parameter = (error.InnerException as ArgumentException)?.ParamName }); }
// Define our own subclass through public metadata; never read target implementation bodies or private fields.
var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("SchemaProbeDerived"), AssemblyBuilderAccess.Run).DefineDynamicModule("Probe");
var builder = module.DefineType("DerivedSettings", TypeAttributes.Public, type);
builder.DefineDefaultConstructor(MethodAttributes.Public);
var copyConstructor = builder.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, [type]);
var constructorBody = copyConstructor.GetILGenerator();
constructorBody.Emit(OpCodes.Ldarg_0);
constructorBody.Emit(OpCodes.Ldarg_1);
constructorBody.Emit(OpCodes.Call, type.GetConstructor([type])!);
constructorBody.Emit(OpCodes.Ret);
foreach (var property in properties)
{
    var hidden = builder.DefineProperty(property.Name, PropertyAttributes.None, typeof(bool), null);
    var getter = builder.DefineMethod("get_" + property.Name, MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig, typeof(bool), Type.EmptyTypes);
    var il = getter.GetILGenerator();
    il.Emit(OpCodes.Ldc_I4_1);
    il.Emit(OpCodes.Ret);
    hidden.SetGetMethod(getter);
}
var derivedType = builder.CreateType()!;
foreach (var derived in new[] { false, true })
for (var mask = 0; mask < 4; mask++)
{
    var source = derived ? Activator.CreateInstance(derivedType)! : New();
    Write(source, mask);
    var copy = Copy(source);
    var before = Read(copy);
    var inheritedCopy = Activator.CreateInstance(derivedType, [source])!;
    var inheritedCopyState = Read(inheritedCopy);
    Write(source, mask ^ 3);
    var afterSourceChange = Read(copy);
    Write(copy, mask ^ 3);
    var sourceAfterCopyChange = Read(source);
    rows.Add(new { name = "copy", derived, mask, before, inheritedCopyState, afterSourceChange, sourceAfterCopyChange, distinct = !ReferenceEquals(source, copy), exactCopyType = copy.GetType() == type });
}
rows.Add(new { name = "derived-null-copy", state = Read(Activator.CreateInstance(derivedType, [null])!) });
File.WriteAllText(args[1], JsonSerializer.Serialize(new { assembly = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), properties = properties.Select(p => p.Name), rows }, new JsonSerializerOptions { WriteIndented = true }));

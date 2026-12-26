using System.Reflection;

// Usage: MissingApiInventory --members <rpfDir> <wpfRefDir> <fxRefDir> [assembly.dll ...]
// Compares kind, base type, interfaces and visible members of every public WPF type, including
// nested and forwarded types, with the RPF assembly of the same name.
if (args is ["--members", ..])
{
    return MemberDiff.Run(args);
}

// Usage: MissingApiInventory --dump <wpfRefDir> <fxRefDir> <assembly.dll> [typeNameFilter]
// Prints the declarations of matching public reference types, for use when implementing a missing type.
if (args is ["--dump", ..])
{
    return MemberDiff.Dump(args);
}

// Usage: MissingApiInventory --skeleton <rpfDir> <wpfRefDir> <fxRefDir> <assembly.dll> <outputDir> [typeNameFilter]
// Writes C# declarations for the public reference types that the RPF assemblies do not define.
if (args is ["--skeleton", ..])
{
    return SkeletonGenerator.Run(args);
}


// Usage: MissingApiInventory <rpfAssemblyPath> <wpfAssemblyFileName>
// Lists the public top-level WPF types that RPF does not define, with each type's member count.
// Reference directories come from RPF_WPF_REF_DIR and RPF_FX_REF_DIR when set, otherwise from the
// Windows 11.0.0 reference packs.
var wpfDir = Environment.GetEnvironmentVariable("RPF_WPF_REF_DIR") ?? @"C:\Program Files\dotnet\packs\Microsoft.WindowsDesktop.App.Ref\11.0.0\ref\net11.0";
var fxDir = Environment.GetEnvironmentVariable("RPF_FX_REF_DIR") ?? @"C:\Program Files\dotnet\packs\Microsoft.NETCore.App.Ref\11.0.0\ref\net11.0";
const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

static string Ty(Type t) => t.IsGenericType && !t.IsGenericTypeDefinition
    ? (t.Name.IndexOf((char)96) < 0 ? t.Name : t.Name[..t.Name.IndexOf((char)96)]) + "<" + string.Join(",", t.GetGenericArguments().Select(Ty)) + ">"
    : t.IsArray ? Ty(t.GetElementType()!) + "[]"
    : t.IsByRef ? "ref " + Ty(t.GetElementType()!)
    : t.IsGenericParameter ? "!" + t.Name
    : t.Name;

static string Sig(MethodBase m) => (m.IsStatic ? "static " : "") + (m is MethodInfo mi ? Ty(mi.ReturnType) + " " : "")
    + m.Name + (m.IsGenericMethod ? "<" + string.Join(",", m.GetGenericArguments().Select(g => g.Name)) + ">" : "")
    + "(" + string.Join(",", m.GetParameters().Select(p => (p.IsOut ? "out " : "") + Ty(p.ParameterType))) + ")";

static bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;

static HashSet<string> Members(Type t)
{
    var set = new HashSet<string>();
    foreach (var m in t.GetMethods(flags))
    {
        if (m.IsSpecialName || !Visible(m)) continue;
        set.Add("M " + Sig(m) + (m.IsVirtual && !m.IsFinal ? " virtual" : "") + (m.IsAbstract ? " abstract" : ""));
    }
    foreach (var c in t.GetConstructors(flags)) if (Visible(c)) set.Add("C " + Sig(c));
    foreach (var p in t.GetProperties(flags)) { var gv = p.GetMethod is { } g && Visible(g); var sv = p.SetMethod is { } s && Visible(s); if (gv || sv) set.Add($"P {Ty(p.PropertyType)} {p.Name} get={gv} set={sv}"); }
    foreach (var e in t.GetEvents(flags)) if (e.AddMethod is { } a && Visible(a)) set.Add($"E {Ty(e.EventHandlerType!)} {e.Name}");
    foreach (var f in t.GetFields(flags)) if (f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly) set.Add($"F {Ty(f.FieldType)} {f.Name} static={f.IsStatic} literal={f.IsLiteral}");
    return set;
}

// Prints MISSING|fullName|kind|memberCount for public top-level WPF types that RPF does not define.
var rpfPathArg = args[0];
var wpfFiles = Directory.GetFiles(wpfDir, "*.dll");
var reference = MemberDiff.FindAssembly(wpfFiles, args[1]);
if (reference is null)
{
    Console.Error.WriteLine("Expected an assembly file name from the WPF reference directory.");
    return 2;
}

var refs = wpfFiles.Concat(Directory.GetFiles(fxDir, "*.dll")).ToArray();
var refCtx = new MetadataLoadContext(new PathAssemblyResolver(refs));
var rpfCtx = new MetadataLoadContext(new PathAssemblyResolver(refs.Append(rpfPathArg)));
var wpfTypesAsm = refCtx.LoadFromAssemblyPath(reference);
var rpfAsmArg = rpfCtx.LoadFromAssemblyPath(rpfPathArg);
var have = new HashSet<string>(rpfAsmArg.GetTypes().Where(t => t.IsPublic).Select(t => t.FullName!));
foreach (var wt in wpfTypesAsm.GetTypes().Where(t => t.IsPublic && !t.IsNested).OrderBy(t => t.FullName))
{
    if (have.Contains(wt.FullName!)) continue;
    var kind = wt.IsInterface ? "interface" : wt.IsEnum ? "enum" : wt.IsValueType ? "struct" : wt.BaseType == typeof(MulticastDelegate) || wt.BaseType?.FullName == "System.MulticastDelegate" ? "delegate" : "class";
    Console.WriteLine($"MISSING|{wt.FullName}|{kind}|{Members(wt).Count}");
}

return 0;

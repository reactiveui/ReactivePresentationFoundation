using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 1)
{
    throw new ArgumentException("Supply the candidate PresentationCore.dll path.");
}

var assemblyPath = Path.GetFullPath(args[0]);
var directory = Path.GetDirectoryName(assemblyPath)!;
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var dependency = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(dependency) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(dependency) : null;
};

var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(assemblyPath);
var flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
var rows = new List<(string Row, IList<CustomAttributeData> Attributes)>();
foreach (var typeName in new[] { "System.Windows.GiveFeedbackEventArgs", "System.Windows.GiveFeedbackEventHandler" })
{
    var type = assembly.GetType(typeName, throwOnError: true)!;
    rows.Add(("TYPE " + type.FullName, type.GetCustomAttributesData()));
    rows.AddRange(type.GetMembers(flags).Select(member => ($"{member.MemberType} {type.FullName}.{member.Name}", member.GetCustomAttributesData())));
    foreach (var method in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags)))
    {
        rows.AddRange(method.GetParameters().Select(parameter => ($"PARAMETER {type.FullName}.{method.Name}:{parameter.Name}", parameter.GetCustomAttributesData())));
        if (method is MethodInfo info)
        {
            rows.Add(($"RETURN {type.FullName}.{method.Name}", info.ReturnParameter.GetCustomAttributesData()));
        }
    }
}

foreach (var row in rows.OrderBy(value => value.Row, StringComparer.Ordinal))
{
    Console.WriteLine(row.Row + "\t" + string.Join(',', row.Attributes.Select(attribute => attribute.AttributeType.FullName).OrderBy(name => name, StringComparer.Ordinal)));
}

if (rows.SelectMany(row => row.Attributes).Any(attribute => attribute.AttributeType.FullName == "System.Diagnostics.CodeAnalysis.SuppressMessageAttribute"))
{
    throw new InvalidOperationException("A selected contract row emitted SuppressMessageAttribute.");
}

Console.WriteLine("PASS: no selected contract row emitted SuppressMessageAttribute.");

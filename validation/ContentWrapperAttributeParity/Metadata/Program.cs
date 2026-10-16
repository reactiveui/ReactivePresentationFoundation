// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;

_ = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[2]));

Read(args, new JsonSerializerOptions { WriteIndented = true });

[MethodImpl(MethodImplOptions.NoInlining)]
static void Read(string[] arguments, JsonSerializerOptions options)
{
    var paths = new List<string>();
    var target = arguments.Length == 5 ? arguments[4] : Path.Combine(arguments[0], "System.Xaml.dll");
    paths.Add(target);
    paths.AddRange(Directory.GetFiles(arguments[0], "*.dll"));
    paths.AddRange(Directory.GetFiles(arguments[1], "*.dll"));
    using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
    var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(target));
    var rows = new List<object>();
    var nullable = new NullabilityInfoContext();
    foreach (var name in new[] { "ContentWrapperAttribute" })
    {
        var type = assembly.GetType($"System.Windows.Markup.{name}", true)!;
        var members = ReadMembers(type, nullable);
        var typeAttributes = new List<string>();
        foreach (var attribute in type.GetCustomAttributesData())
        {
            typeAttributes.Add(DescribeAttribute(attribute));
        }

        rows.Add(new { type.FullName, Assembly = type.Assembly.FullName, Flags = type.Attributes.ToString(), Base = type.BaseType?.FullName, Interfaces = type.GetInterfaces().Select(i => i.FullName).Order().ToArray(), Attributes = typeAttributes, Members = members });
    }

    File.WriteAllText(arguments[3], JsonSerializer.Serialize(rows, options));
}

static List<object> ReadMembers(Type type, NullabilityInfoContext nullable)
{
    var members = new List<object>();
    foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => m is MethodBase mb ? mb.IsPublic || mb.IsFamily || mb.IsFamilyOrAssembly : m is PropertyInfo pi && (pi.GetMethod?.IsPublic == true || pi.GetMethod?.IsFamily == true)))
    {
        var attributes = new List<string>();
        foreach (var attribute in member.GetCustomAttributesData())
        {
            attributes.Add(DescribeAttribute(attribute));
        }

        var parameters = new List<object>();
        if (member is MethodBase method)
        {
            foreach (var parameter in method.GetParameters())
            {
                parameters.Add(new
                {
                    parameter.Name,
                    Type = parameter.ParameterType.FullName,
                    Flags = parameter.Attributes.ToString(),
                    Nullable = nullable.Create(parameter).ReadState.ToString(),
                });
            }
        }

        members.Add(new
        {
            member.Name,
            Kind = member.MemberType.ToString(),
            Declaration = member.ToString(),
            Flags = member is MethodBase callable ? callable.Attributes.ToString() : null,
            Nullable = member is PropertyInfo property ? nullable.Create(property).ReadState.ToString() : null,
            ReturnNullable = member is MethodInfo getter ? nullable.Create(getter.ReturnParameter).ReadState.ToString() : null,
            Attributes = attributes,
            Parameters = parameters,
        });
    }

    return members;
}

static string DescribeAttribute(CustomAttributeData attribute)
{
    var result = new System.Text.StringBuilder(attribute.AttributeType.FullName + "|ctor:" + attribute.Constructor);
    foreach (var argument in attribute.ConstructorArguments)
    {
        _ = result.Append(System.Globalization.CultureInfo.InvariantCulture, $"|{argument.ArgumentType.FullName}:{argument.Value}");
    }

    foreach (var argument in attribute.NamedArguments)
    {
        _ = result.Append(System.Globalization.CultureInfo.InvariantCulture, $"|{argument.MemberName}:{argument.TypedValue.Value}");
    }

    return result.ToString();
}

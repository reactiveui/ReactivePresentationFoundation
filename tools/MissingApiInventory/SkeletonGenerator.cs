using System.Globalization;
using System.Reflection;
using System.Text;

/// <summary>
/// Writes C# declarations for the public WPF reference types that an RPF assembly does not define.
/// Dependency properties, routed events, attached accessors, constructors and overrides are wired;
/// members whose behavior cannot be derived from metadata throw <see cref="NotSupportedException"/>
/// until they are implemented.
/// </summary>
internal static class SkeletonGenerator
{
    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private const char AtSign = (char)64;

    private const string Header = "// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n// Chris Pulman and contributors licenses this file to you under the MIT license.\n// See the LICENSE file in the project root for full license information.\n";

    private static readonly Dictionary<string, string> Keywords = new(StringComparer.Ordinal)
    {
        ["System.Void"] = "void", ["System.Object"] = "object", ["System.String"] = "string", ["System.Boolean"] = "bool",
        ["System.Int32"] = "int", ["System.Int64"] = "long", ["System.Int16"] = "short", ["System.Byte"] = "byte",
        ["System.Double"] = "double", ["System.Single"] = "float", ["System.Char"] = "char", ["System.UInt32"] = "uint",
        ["System.UInt64"] = "ulong", ["System.UInt16"] = "ushort", ["System.SByte"] = "sbyte", ["System.Decimal"] = "decimal",
    };

    private static readonly HashSet<string> ReservedWords = new(StringComparer.Ordinal)
    {
        "object", "string", "event", "params", "ref", "out", "in", "class", "struct", "namespace", "base", "this", "lock",
        "checked", "unchecked", "default", "operator", "delegate", "interface", "internal", "public", "private", "protected",
        "static", "readonly", "fixed", "new", "override", "virtual", "abstract", "sealed", "is", "as", "do", "for", "if", "else",
        "while", "switch", "case", "break", "continue", "return", "throw", "try", "catch", "finally", "using", "void", "null",
        "true", "false", "int", "long", "short", "byte", "double", "float", "char", "bool", "decimal", "enum", "const", "extern",
    };

    /// <summary>
    /// Usage: MissingApiInventory --skeleton &lt;rpfDir&gt; &lt;wpfRefDir&gt; &lt;fxRefDir&gt; &lt;assembly.dll&gt; &lt;outputDir&gt; [typeNameFilter].
    /// </summary>
    public static int Run(string[] args)
    {
        if (args.Length < 6)
        {
            Console.Error.WriteLine("Usage: MissingApiInventory --skeleton <rpfDir> <wpfRefDir> <fxRefDir> <assembly.dll> <outputDir> [typeNameFilter]");
            return 2;
        }

        var rpfDir = Path.GetFullPath(args[1]);
        var wpfDir = Path.GetFullPath(args[2]);
        var outputDir = Path.GetFullPath(args[5]);
        var filter = args.Length > 6 ? args[6] : string.Empty;
        var wpf = Directory.GetFiles(wpfDir, "*.dll");
        var fx = Directory.GetFiles(Path.GetFullPath(args[3]), "*.dll").Where(p => !wpf.Any(w => Path.GetFileName(w) == Path.GetFileName(p))).ToArray();
        var rpf = Directory.GetFiles(rpfDir, "*.dll");
        var rpfNames = new HashSet<string>(rpf.Select(Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);
        using var refContext = new MetadataLoadContext(new PathAssemblyResolver(wpf.Concat(fx)));
        using var rpfContext = new MetadataLoadContext(new PathAssemblyResolver(rpf.Concat(wpf.Where(p => !rpfNames.Contains(Path.GetFileName(p)))).Concat(fx.Where(p => !rpfNames.Contains(Path.GetFileName(p))))));

        var have = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in rpf)
        {
            try
            {
                foreach (var type in rpfContext.LoadFromAssemblyPath(path).GetTypes())
                {
                    have.Add(type.FullName ?? string.Empty);
                }
            }
            catch (Exception exception) when (exception is BadImageFormatException or FileLoadException or ReflectionTypeLoadException)
            {
                // Not a managed assembly this comparison can read.
            }
        }

        var knownTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var path in wpf.Concat(fx))
        {
            try
            {
                foreach (var type in refContext.LoadFromAssemblyPath(path).GetTypes().Where(t => t.IsPublic))
                {
                    knownTypes.Add(type.FullName!);
                }
            }
            catch (Exception exception) when (exception is BadImageFormatException or FileLoadException or ReflectionTypeLoadException)
            {
                // Not a managed reference assembly.
            }
        }

        var reference = MemberDiff.FindAssembly(wpf, args[4]);
        if (reference is null)
        {
            Console.Error.WriteLine("Expected an assembly file name from the WPF reference directory.");
            return 2;
        }

        var assembly = refContext.LoadFromAssemblyPath(reference);
        var written = 0;
        foreach (var type in assembly.GetTypes().Where(t => t.IsPublic && !have.Contains(t.FullName!) && t.FullName!.Contains(filter, StringComparison.Ordinal)).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            var emitter = new Emitter(type, knownTypes);
            var directory = Path.Combine(outputDir, type.Namespace ?? string.Empty);
            Directory.CreateDirectory(directory);
            var fileName = type.Name.Replace('`', '_') + ".cs";
            File.WriteAllText(Path.Combine(directory, fileName), emitter.Emit());
            written++;
        }

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Wrote {written} types to {outputDir}"));
        return 0;
    }

    private static string Words(string name)
    {
        var builder = new StringBuilder();
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            if (character == '`')
            {
                break;
            }

            if (char.IsUpper(character) && index > 0 && (!char.IsUpper(name[index - 1]) || (index + 1 < name.Length && char.IsLower(name[index + 1]))))
            {
                builder.Append(' ');
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString().Replace('_', ' ');
    }

    private static bool Visible(MethodBase? method) => method is not null && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly);

    private static string Access(MethodBase method) => method.IsPublic ? "public" : method.IsFamilyOrAssembly ? "protected internal" : "protected";

    private static bool Derives(Type? type, string baseFullName)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.FullName == baseFullName)
            {
                return true;
            }
        }

        return false;
    }

    private static bool SameParameters(MethodBase left, MethodBase right)
    {
        var first = left.GetParameters();
        var second = right.GetParameters();
        return first.Length == second.Length && first.Zip(second).All(pair => pair.First.ParameterType.ToString() == pair.Second.ParameterType.ToString());
    }

    private static MethodInfo? FindInBases(Type type, MethodInfo method)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            foreach (var candidate in current.GetMethods(Declared))
            {
                if (candidate.Name == method.Name && Visible(candidate) && candidate.IsGenericMethod == method.IsGenericMethod && SameParameters(candidate, method))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private sealed class Emitter(Type root, HashSet<string> knownTypes)
    {
        private readonly SortedSet<string> _usings = new(Comparer<string>.Create(CompareNamespaces));
        private readonly string _namespace = root.Namespace ?? string.Empty;
        private Type? _scope;

        public string Emit()
        {
            var body = new StringBuilder();
            EmitType(body, root, string.Empty);
            var text = new StringBuilder(Header);
            foreach (var import in _usings)
            {
                text.Append("using ").Append(import).Append(";\n");
            }

            if (_usings.Count > 0)
            {
                text.Append('\n');
            }

            text.Append("namespace ").Append(_namespace).Append(";\n\n#nullable disable annotations\n\n").Append(body);
            return string.Join('\n', text.ToString().Split('\n').Select(Wrap));
        }

        private static string Wrap(string line)
        {
            const int Limit = 180;
            if (line.Length <= Limit || line.TrimStart().StartsWith("///", StringComparison.Ordinal))
            {
                return line;
            }

            var indent = new string(' ', line.Length - line.TrimStart().Length + 4);
            foreach (var separator in new[] { " => ", " = " })
            {
                var index = line.IndexOf(separator, StringComparison.Ordinal);
                if (index > 0 && index <= Limit)
                {
                    return line[..index] + separator.TrimEnd() + "\n" + indent + line[(index + separator.Length)..];
                }
            }

            var open = line.IndexOf('(', StringComparison.Ordinal);
            if (open < 0)
            {
                return line;
            }

            var builder = new StringBuilder(line[..(open + 1)]).Append('\n').Append(indent);
            var depth = 0;
            var position = open + 1;
            for (; position < line.Length; position++)
            {
                var character = line[position];
                if (character is ')' && depth == 0)
                {
                    break;
                }

                depth += character is '<' or '(' or '[' ? 1 : character is '>' or ')' or ']' ? -1 : 0;
                builder.Append(character);
                if (character == ',' && depth == 0)
                {
                    builder.Append('\n').Append(indent);
                    position++;
                }
            }

            var tail = line[position..];
            var arrow = tail.IndexOf(" => ", StringComparison.Ordinal);
            return builder.Append(arrow < 0 ? tail : tail[..arrow] + " =>\n" + indent + tail[(arrow + 4)..]).ToString();
        }

        private static int CompareNamespaces(string? left, string? right)
        {
            static int Rank(string? value) => value == "System" || value!.StartsWith("System.", StringComparison.Ordinal) ? 0 : 1;
            var rank = Rank(left).CompareTo(Rank(right));
            return rank != 0 ? rank : string.CompareOrdinal(left, right);
        }

        private static string Escape(string name) =>
            name.StartsWith("A_", StringComparison.Ordinal) && int.TryParse(name.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out var position) ? "argument" + position.ToString(CultureInfo.InvariantCulture)
            : ReservedWords.Contains(name) ? "@" + name : name;

        private static string SimpleName(Type type)
        {
            var tick = type.Name.IndexOf('`', StringComparison.Ordinal);
            return tick < 0 ? type.Name : type.Name[..tick];
        }

        private static string Literal(object? value, Type type)
        {
            if (value is null)
            {
                return type.IsValueType ? "default" : "null";
            }

            if (type.IsEnum)
            {
                var name = type.GetFields(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(f => Equals(f.GetRawConstantValue(), value))?.Name;
                return name is null ? $"({type.Name}){Convert.ToString(value, CultureInfo.InvariantCulture)}" : $"{type.Name}.{name}";
            }

            return value switch
            {
                string text => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"",
                bool flag => flag ? "true" : "false",
                char character => "'" + character + "'",
                double number => number.ToString("R", CultureInfo.InvariantCulture) + (number % 1 == 0 ? "D" : string.Empty),
                float number => number.ToString("R", CultureInfo.InvariantCulture) + "F",
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => "default",
            };
        }

        private string Name(Type type)
        {
            if (type.IsByRef)
            {
                return Name(type.GetElementType()!);
            }

            if (type.IsArray)
            {
                return Name(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
            }

            if (type.IsPointer)
            {
                return Name(type.GetElementType()!) + "*";
            }

            if (type.IsGenericParameter)
            {
                return type.Name;
            }

            if (type.FullName is not null && Keywords.TryGetValue(type.FullName, out var keyword))
            {
                return keyword;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition().FullName == "System.Nullable`1")
            {
                return Name(type.GetGenericArguments()[0]) + "?";
            }

            var ns = type.Namespace ?? string.Empty;
            if (ns.Length > 0 && ns != _namespace && !_namespace.StartsWith(ns + ".", StringComparison.Ordinal))
            {
                _usings.Add(ns);
            }

            var name = type.IsNested && !InScope(type.DeclaringType!) ? Name(type.DeclaringType!) + "." + SimpleName(type) : SimpleName(type);
            if (!type.IsGenericType)
            {
                return name;
            }

            var own = type.GetGenericArguments().Skip(type.IsNested ? type.DeclaringType!.GetGenericArguments().Length : 0).ToArray();
            return own.Length == 0 ? name : name + "<" + string.Join(", ", own.Select(Name)) + ">";
        }

        private bool TypeInScope(string simpleName)
        {
            var scopes = new List<string>(_usings);
            for (var ns = _namespace; ns.Length > 0; ns = ns.Contains('.', StringComparison.Ordinal) ? ns[..ns.LastIndexOf('.')] : string.Empty)
            {
                scopes.Add(ns);
            }

            return scopes.Any(ns => knownTypes.Contains(ns + "." + simpleName));
        }

        private bool InScope(Type declaring)
        {
            for (var current = _scope; current is not null; current = current.DeclaringType)
            {
                if (current.ToString() == declaring.ToString())
                {
                    return true;
                }
            }

            return false;
        }

        private string Parameters(MethodBase method, bool namesOnly = false)
        {
            var parts = new List<string>();
            var objectEquals = method is MethodInfo { Name: "Equals", IsVirtual: true } && method.GetParameters() is [{ ParameterType.FullName: "System.Object" }];
            foreach (var parameter in method.GetParameters())
            {
                if (objectEquals)
                {
                    parts.Add(namesOnly ? "obj" : "object obj");
                    continue;
                }

                var modifier = parameter.IsOut ? "out " : parameter.ParameterType.IsByRef ? (parameter.IsIn ? "in " : "ref ") : string.Empty;
                if (namesOnly)
                {
                    parts.Add(modifier + Escape(parameter.Name!));
                    continue;
                }

                var isParams = parameter.CustomAttributes.Any(a => a.AttributeType.FullName == "System.ParamArrayAttribute");
                var text = (isParams ? "params " : string.Empty) + modifier + Name(parameter.ParameterType) + " " + Escape(parameter.Name!);
                if (parameter.HasDefaultValue)
                {
                    text += " = " + Literal(parameter.RawDefaultValue, parameter.ParameterType);
                }

                parts.Add(text);
            }

            return string.Join(", ", parts);
        }

        private void EmitType(StringBuilder text, Type type, string indent)
        {
            var name = SimpleName(type);
            var generics = type.IsGenericTypeDefinition ? "<" + string.Join(", ", type.GetGenericArguments().Skip(type.IsNested ? type.DeclaringType!.GetGenericArguments().Length : 0).Select(a => a.Name)) + ">" : string.Empty;
            var access = type.IsNested ? (type.IsNestedPublic ? "public" : "protected") : "public";
            if (type.IsEnum)
            {
                text.Append(indent).Append("/// <summary>Specifies the ").Append(Words(name)).Append(" values.</summary>\n");
                if (type.CustomAttributes.Any(a => a.AttributeType.FullName == "System.FlagsAttribute"))
                {
                    text.Append(indent).Append("[Flags]\n");
                }

                var underlying = Name(type.GetEnumUnderlyingType());
                text.Append(indent).Append(access).Append(" enum ").Append(name).Append(underlying == "int" ? string.Empty : " : " + underlying).Append('\n').Append(indent).Append("{\n");
                var first = true;
                foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    text.Append(first ? string.Empty : "\n").Append(indent).Append("    /// <summary>The ").Append(Words(field.Name)).Append(" value.</summary>\n")
                        .Append(indent).Append("    ").Append(field.Name).Append(" = ").Append(Convert.ToString(field.GetRawConstantValue(), CultureInfo.InvariantCulture)).Append(",\n");
                    first = false;
                }

                text.Append(indent).Append("}\n");
                return;
            }

            if (type.BaseType?.FullName == "System.MulticastDelegate")
            {
                var invoke = type.GetMethod("Invoke")!;
                text.Append(indent).Append("/// <summary>Represents the method that handles ").Append(Words(name)).Append(" notifications.</summary>\n");
                foreach (var parameter in invoke.GetParameters())
                {
                    text.Append(indent).Append("/// <param name=\"").Append(Escape(parameter.Name!).TrimStart(AtSign)).Append("\">The ").Append(Words(Escape(parameter.Name!).TrimStart(AtSign))).Append(".</param>\n");
                }

                if (invoke.ReturnType.FullName != "System.Void")
                {
                    text.Append(indent).Append("/// <returns>The result of the callback.</returns>\n");
                }

                if (name.EndsWith("EventHandler", StringComparison.Ordinal))
                {
                    _usings.Add("System.Diagnostics.CodeAnalysis");
                    text.Append(indent).Append("[SuppressMessage(\"Naming\", \"CA1711\", Justification = \"WPF declares this delegate name.\")]\n");
                }

                text.Append(indent).Append(access).Append(" delegate ").Append(Name(invoke.ReturnType)).Append(' ').Append(name).Append(generics).Append('(').Append(Parameters(invoke)).Append(");\n");
                return;
            }

            var outerScope = _scope;
            _scope = type;
            var members = new TypeModel(this, type);
            var readOnlyStruct = type.IsValueType && type.GetProperties(Declared).All(p => !Visible(p.SetMethod) || p.SetMethod!.IsStatic) && type.GetFields(Declared).All(f => f.IsStatic || f.IsInitOnly || f.IsPrivate || f.IsAssembly);
            var kind = type.IsInterface ? "interface" : type.IsValueType ? (readOnlyStruct ? "readonly struct" : "struct") : "class";
            var modifiers = type.IsInterface || type.IsValueType ? string.Empty : type.IsAbstract && type.IsSealed ? "static " : type.IsAbstract ? "abstract " : type.IsSealed ? "sealed " : string.Empty;
            var bases = new List<string>();
            if (!type.IsInterface && !type.IsValueType && type.BaseType is { FullName: not "System.Object" } baseType)
            {
                bases.Add(Name(baseType));
            }

            var inherited = type.BaseType?.GetInterfaces().Select(i => i.ToString()).ToHashSet(StringComparer.Ordinal) ?? [];
            var all = type.GetInterfaces().Where(i => i.IsPublic || i.IsNestedPublic).ToArray();
            foreach (var contract in all.Where(i => !inherited.Contains(i.ToString()) && !all.Any(other => other != i && other.GetInterfaces().Any(x => x.ToString() == i.ToString()))).OrderBy(i => i.Name, StringComparer.Ordinal))
            {
                bases.Add(Name(contract));
            }

            text.Append(indent).Append("/// <summary>").Append(type.IsInterface ? "Defines the " + Words(name) + " contract" : "Represents the " + Words(name)).Append(".</summary>\n");
            foreach (var argument in type.IsGenericTypeDefinition ? type.GetGenericArguments() : [])
            {
                text.Append(indent).Append("/// <typeparam name=\"").Append(argument.Name).Append("\">The ").Append(Words(argument.Name)).Append(" type.</typeparam>\n");
            }

            var blocks = members.Build(indent + "    ");
            var hasNested = type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Any(n => n.IsNestedPublic || n.IsNestedFamily || n.IsNestedFamORAssem);
            foreach (var (rule, category, justification) in Suppressions(type, blocks.Count == 0 && !hasNested))
            {
                _usings.Add("System.Diagnostics.CodeAnalysis");
                text.Append(indent).Append("[SuppressMessage(\"").Append(category).Append("\", \"").Append(rule).Append("\", Justification = \"").Append(justification).Append("\")]\n");
            }

            text.Append(indent).Append(access).Append(' ').Append(modifiers).Append(kind).Append(' ').Append(name).Append(generics)
                .Append(bases.Count > 0 ? " : " + string.Join(", ", bases) : string.Empty);
            if (blocks.Count == 0 && !hasNested)
            {
                text.Append(";\n");
                _scope = outerScope;
                return;
            }

            text.Append('\n').Append(indent).Append("{\n");
            foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Where(n => n.IsNestedPublic || n.IsNestedFamily || n.IsNestedFamORAssem))
            {
                var nestedText = new StringBuilder();
                EmitType(nestedText, nested, indent + "    ");
                blocks.Add(nestedText.ToString());
            }

            text.Append(string.Join("\n", blocks)).Append(indent).Append("}\n");
            _scope = outerScope;
        }

        private static IEnumerable<(string Rule, string Category, string Justification)> Suppressions(Type type, bool empty)
        {
            var methods = type.GetMethods(Declared).Where(m => Visible(m)).ToArray();
            var fields = type.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).ToArray();
            if (fields.Any(f => f.IsLiteral))
            {
                yield return ("SST2311", "Design", "WPF declares these values as public constants.");
            }

            if (methods.Any(m => !m.IsSpecialName && m.GetParameters().Length == 0 && m.Name.StartsWith("Get", StringComparison.Ordinal) && m.ReturnType.FullName != "System.Void" && m.Attributes.HasFlag(MethodAttributes.NewSlot) || (!m.IsVirtual && !m.IsSpecialName && m.GetParameters().Length == 0 && m.Name.StartsWith("Get", StringComparison.Ordinal) && m.ReturnType.FullName != "System.Void")))
            {
                yield return ("CA1024", "Design", "WPF declares these members as methods.");
            }

            if (type.IsValueType && !methods.Any(m => m.Name == "Equals"))
            {
                yield return ("PSH1005", "Performance", "WPF declares this structure without equality members.");
            }

            if (!type.IsValueType && methods.Any(m => m.Name == "op_Equality"))
            {
                yield return ("CA1046", "Design", "WPF declares equality operators on this reference type.");
            }

            if (type is { IsAbstract: true, IsSealed: false, IsInterface: false } && !methods.Any(m => m.IsAbstract) && !type.GetProperties(Declared).Any(p => Visible(p.GetMethod ?? p.SetMethod) && (p.GetMethod ?? p.SetMethod)!.IsAbstract) && !empty)
            {
                yield return ("SST1496", "Style", "WPF declares this class abstract without abstract members.");
            }

            if (empty)
            {
                yield return ("SST1436", "Design", "WPF declares this type without public members.");
            }

            if (fields.Any(f => f.IsStatic && type.BaseType is { } parent && Derives(parent, parent.FullName!) && HasInheritedField(type, f.Name)))
            {
                yield return ("SST1484", "Design", "WPF declares a field that hides the inherited field of the same name.");
            }

            if (type.GetEvents(Declared).Any(e => Visible(e.AddMethod) && e.EventHandlerType is { } handler && !handler.FullName!.StartsWith("System.EventHandler", StringComparison.Ordinal)))
            {
                yield return ("SST2304", "Design", "WPF declares these events with their own delegate types.");
                yield return ("RCS1159", "Design", "WPF declares these events with their own delegate types.");
            }

            if (type.GetProperties(Declared).Any(p => p.SetMethod is { IsPublic: true } && Visible(p.GetMethod ?? p.SetMethod) && p.PropertyType.FullName != "System.String" && p.PropertyType.GetInterfaces().Any(i => i.FullName == "System.Collections.IEnumerable")))
            {
                yield return ("SST2305", "Design", "WPF declares these collection properties with public setters.");
            }

            if (methods.Count(m => !m.IsStatic && m.Name.StartsWith("On", StringComparison.Ordinal) && m.GetParameters().Length == 1 && Derives(m.GetParameters()[0].ParameterType, "System.Windows.RoutedEventArgs")) > 1)
            {
                yield return ("SST2318", "Design", "Each method raises the routed event carried by its own event data.");
            }

            if (type.IsValueType && methods.Any(m => m.Name == "Equals") && !type.GetInterfaces().Any(i => i.Name.StartsWith("IEquatable", StringComparison.Ordinal)))
            {
                yield return ("CA1066", "Design", "WPF declares this structure without IEquatable.");
            }

            if (type.GetInterfaces().Any(i => i.FullName == "System.IDisposable") && type.BaseType?.GetInterfaces().Any(i => i.FullName == "System.IDisposable") != true
                && !methods.Any(m => m.Name == "Dispose" && m.GetParameters().Length == 1) && type is { IsSealed: false, IsValueType: false })
            {
                yield return ("SST2300", "Design", "WPF declares Dispose() without a Dispose(bool) overload on this type.");
            }

            if (type.GetProperties(Declared).Any(p => (Visible(p.GetMethod) || Visible(p.SetMethod)) && p.PropertyType.ToString().Contains("System.DateTime", StringComparison.Ordinal) && !p.PropertyType.ToString().Contains("DateTimeOffset", StringComparison.Ordinal)))
            {
                yield return ("SST2016", "Design", "WPF declares these members as DateTime.");
            }

            if (methods.Concat<MethodBase>(type.GetConstructors(Declared)).Any(m => Visible(m) && m.GetParameters().Any(p => p.Name is "guid" or "int" or "integer" or "long" or "string" or "single" or "double" or "float" or "char" or "ptr" or "pointer" or "uint" or "ulong" or "short" or "ushort" or "object")))
            {
                yield return ("CA1720", "Naming", "WPF declares these parameter names.");
            }

            if (methods.Any(m => m.Name.EndsWith("Async", StringComparison.Ordinal) && !m.ReturnType.FullName!.StartsWith("System.Threading.Tasks.", StringComparison.Ordinal)))
            {
                yield return ("RCS1047", "Naming", "WPF declares these event-based asynchronous members with the Async suffix.");
                yield return ("SST1321", "Naming", "WPF declares these event-based asynchronous members with the Async suffix.");
            }

            if (methods.Any(m => m.Name is "op_Implicit" or "op_Explicit"))
            {
                yield return ("CA2225", "Usage", "WPF declares these conversion operators without named alternates.");
            }

            if (methods.Any(m => m.IsVirtual && m.Name is "Resume" or "Stop" or "End" or "Error" or "Next" or "Option" or "Get" or "Set"))
            {
                yield return ("CA1716", "Naming", "WPF declares these member names.");
            }

            if (methods.Concat<MethodBase>(type.GetConstructors(Declared)).Any(m => Visible(m) && m.GetParameters().Length > 7))
            {
                yield return ("SST1472", "Design", "WPF declares these parameter lists.");
            }

            var name = SimpleName(type);
            foreach (var (suffix, expected) in new[] { ("EventHandler", "System.MulticastDelegate!"), ("Attribute", "System.Attribute"), ("Collection", "System.Collections.IEnumerable"), ("Dictionary", "System.Collections.IDictionary"), ("Exception", "System.Exception"), ("Stream", "System.IO.Stream"), ("Queue", "System.Collections.Queue"), ("Stack", "System.Collections.Stack"), ("EventArgs", "System.EventArgs"), ("Permission", "System.Security.IPermission") })
            {
                if (name.EndsWith(suffix, StringComparison.Ordinal) && !Derives(type, expected) && !type.GetInterfaces().Any(i => i.FullName == expected))
                {
                    yield return ("CA1711", "Naming", "WPF declares this type name.");
                }
            }
        }

        private static bool HasInheritedField(Type type, string name)
        {
            for (var current = type.BaseType; current is not null; current = current.BaseType)
            {
                if (current.GetField(name, Declared) is { IsPrivate: false })
                {
                    return true;
                }
            }

            return false;
        }

        private sealed class TypeModel(Emitter owner, Type type)
        {
            private readonly bool _dependencyObject = Derives(type, "System.Windows.DependencyObject");
            private readonly bool _element = Derives(type, "System.Windows.UIElement") || Derives(type, "System.Windows.ContentElement") || Derives(type, "System.Windows.UIElement3D");
            private readonly string _name = SimpleName(type);
            private bool _needsEventTarget;

            public List<string> Build(string indent)
            {
                var fields = type.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Where(f => !f.IsSpecialName).ToArray();
                var properties = type.GetProperties(Declared).Where(p => Visible(p.GetMethod) || Visible(p.SetMethod)).ToArray();
                var events = type.GetEvents(Declared).Where(e => Visible(e.AddMethod)).ToArray();
                var methods = type.GetMethods(Declared).Where(m => Visible(m) && (!m.IsSpecialName || m.Name.StartsWith("op_", StringComparison.Ordinal))).ToArray();
                var constructors = type.GetConstructors(Declared).Where(c => Visible(c) && !c.IsStatic).ToArray();
                var blocks = new List<(int Kind, int Access, int Instance, string Name, string Text)>();
                var keys = new List<string>();
                var storage = new List<string>();

                foreach (var field in fields)
                {
                    blocks.Add((field.IsLiteral ? 0 : 1, field.IsPublic ? 0 : 3, field.IsStatic ? 0 : 1, field.Name, Field(field, properties, methods, events, indent, keys)));
                }

                var defaultOnly = constructors.Length == 1 && constructors[0].GetParameters().Length == 0 && (type.IsAbstract ? !constructors[0].IsPublic : constructors[0].IsPublic);
                foreach (var constructor in defaultOnly ? [] : constructors)
                {
                    blocks.Add((3, Rank(constructor), 1, string.Empty, Constructor(constructor, properties, indent)));
                }

                if (constructors.Length == 0 && type is { IsInterface: false, IsValueType: false } && !(type.IsAbstract && type.IsSealed))
                {
                    var onlyStatic = fields.All(f => f.IsStatic) && properties.All(p => (p.GetMethod ?? p.SetMethod)!.IsStatic) && methods.All(m => m.IsStatic) && events.All(e => e.AddMethod!.IsStatic);
                    var baseConstructor = type.BaseType?.GetConstructors(Declared).Where(c => Visible(c) && !c.IsStatic).OrderBy(c => c.GetParameters().Length).FirstOrDefault();
                    var chain = baseConstructor is null || baseConstructor.GetParameters().Length == 0 ? string.Empty : $"{indent}    : base({string.Join(", ", baseConstructor.GetParameters().Select(_ => "default!"))})\n";
                    _ = onlyStatic;
                    blocks.Add((3, 1, 1, string.Empty, $"{indent}/// <summary>Initializes a new instance of the <see cref=\"{_name}\"/> class.</summary>\n{indent}internal {_name}()\n{chain}{indent}{{\n{indent}}}\n"));
                }

                foreach (var @event in events)
                {
                    var add = @event.AddMethod!;
                    blocks.Add((4, Rank(add), add.IsStatic ? 0 : 1, @event.Name, Event(@event, fields, indent, storage)));
                }

                foreach (var property in properties)
                {
                    var accessor = Visible(property.GetMethod) ? property.GetMethod! : property.SetMethod!;
                    if (IsForwardingOverride(accessor) && !(BaseProperty(property)?.GetMethod?.IsAbstract ?? BaseProperty(property)?.SetMethod?.IsAbstract ?? true))
                    {
                        continue;
                    }

                    blocks.Add((property.GetIndexParameters().Length > 0 ? 6 : 5, Rank(accessor), accessor.IsStatic ? 0 : 1, property.Name, Property(property, fields, indent)));
                }

                foreach (var method in methods)
                {
                    if (IsForwardingOverride(method) && FindInBases(type, method) is { IsAbstract: false } && !(method.Name == "OnCreateAutomationPeer" && PeerType() is not null) && !IsEqualityMember(method) && method.Name != "GetClassNameCore")
                    {
                        continue;
                    }

                    blocks.Add((7, Rank(method), method.IsStatic ? 0 : 1, method.Name, Method(method, fields, events, indent)));
                }

                foreach (var text in Explicit(indent))
                {
                    blocks.Add((7, 4, 1, "~", text));
                }

                if (keys.Count > 0)
                {
                    var body = new StringBuilder();
                    body.Append(indent).Append("/// <summary>Initializes static members of the <see cref=\"").Append(_name).Append("\"/> class.</summary>\n").Append(indent).Append("static ").Append(_name).Append("()\n").Append(indent).Append("{\n");
                    foreach (var key in keys)
                    {
                        body.Append(indent).Append("    ").Append(key).Append("Property = ").Append(key).Append("PropertyKey.DependencyProperty;\n");
                    }

                    body.Append(indent).Append("}\n");
                    blocks.Add((3, -1, 0, string.Empty, body.ToString()));
                    foreach (var key in keys)
                    {
                        var property = properties.FirstOrDefault(p => p.Name == key);
                        var valueType = property is null ? "object" : owner.Name(property.PropertyType);
                        blocks.Add((1, 5, 0, key, $"{indent}/// <summary>Stores the key that writes the {Words(key)} dependency property.</summary>\n{indent}private static readonly DependencyPropertyKey {key}PropertyKey = DependencyProperty.RegisterReadOnly(nameof({key}), typeof({valueType}), typeof({_name}), new(default({valueType})));\n"));
                    }
                }

                foreach (var text in storage)
                {
                    blocks.Add((1, 5, 1, "~", indent + text));
                }

                if (_needsEventTarget)
                {
                    blocks.Add((7, 5, 0, "~", $"{indent}/// <summary>Gets the element that owns routed event handlers for an attached event.</summary>\n{indent}/// <param name=\"element\">The element to attach to.</param>\n{indent}/// <returns>The element as a routed event source.</returns>\n{indent}private static UIElement EventTarget(DependencyObject element) =>\n{indent}    element as UIElement ?? throw new ArgumentException(\"The element must be a UIElement.\", nameof(element));\n"));
                }

                return [.. blocks.OrderBy(b => b.Kind).ThenBy(b => b.Access).ThenBy(b => b.Instance).Select(b => b.Text)];
            }

            private static bool IsEqualityMember(MethodInfo method) =>
                (method.Name == "Equals" && method.GetParameters().Length == 1) || (method.Name is "GetHashCode" or "ToString" && method.GetParameters().Length == 0);

            private static string ValueText(string name) => Words(name).EndsWith("value", StringComparison.Ordinal) ? $"The {Words(name)}." : $"The {Words(name)} value.";

            private bool HidesField(FieldInfo field)
            {
                for (var current = type.BaseType; current is not null; current = current.BaseType)
                {
                    if (current.GetField(field.Name, Declared) is { IsPrivate: false })
                    {
                        return true;
                    }
                }

                return false;
            }

            private static bool IsForwardingOverride(MethodInfo method) =>
                method is { IsVirtual: true, IsAbstract: false, IsStatic: false } && !method.Attributes.HasFlag(MethodAttributes.NewSlot);

            private Type? PeerType() =>
                type.Assembly.GetType("System.Windows.Automation.Peers." + _name + "AutomationPeer") is { IsAbstract: false } peer && peer.GetConstructors().Any(c => c.GetParameters().Length == 1) ? peer : null;

            private static int Rank(MethodBase method) => method.IsPublic ? 0 : method.IsFamilyOrAssembly ? 2 : 3;

            private static string Stem(string name, string suffix) => name.EndsWith(suffix, StringComparison.Ordinal) ? name[..^suffix.Length] : name;

            private string Throw(string member) => $"throw new NotSupportedException(\"{_name}.{member} is not implemented by RPF yet.\")";

            private string Field(FieldInfo field, PropertyInfo[] properties, MethodInfo[] methods, EventInfo[] events, string indent, List<string> keys)
            {
                var typeName = owner.Name(field.FieldType);
                var access = field.IsPublic ? "public" : "protected";
                if (field.IsLiteral)
                {
                    return $"{indent}/// <summary>{ValueText(field.Name)}</summary>\n{indent}{access} const {typeName} {field.Name} = {Literal(field.GetRawConstantValue(), field.FieldType)};\n";
                }

                var modifiers = (field.IsStatic ? "static " : string.Empty) + (HidesField(field) ? "new " : string.Empty) + (field.IsInitOnly ? "readonly " : string.Empty);
                string? initializer = null;
                var summary = ValueText(field.Name);
                if (field.IsStatic && field.FieldType.FullName == "System.Windows.DependencyProperty")
                {
                    var stem = Stem(field.Name, "Property");
                    var property = properties.FirstOrDefault(p => p.Name == stem);
                    var getter = methods.FirstOrDefault(m => m.IsStatic && m.Name == "Get" + stem && m.GetParameters().Length == 1);
                    var setter = methods.FirstOrDefault(m => m.IsStatic && m.Name == "Set" + stem && m.GetParameters().Length == 2);
                    var valueType = property is not null ? owner.Name(property.PropertyType) : getter is not null ? owner.Name(getter.ReturnType) : "object";
                    summary = $"Identifies the {Words(stem)} dependency property.";
                    if (property is null && (getter is not null || setter is not null))
                    {
                        var attachedName = owner.TypeInScope(stem) || valueType == stem ? "nameof(" + stem + ")" : "\"" + stem + "\"";
                        initializer = $"DependencyProperty.RegisterAttached({attachedName}, typeof({valueType}), typeof({_name}))";
                    }
                    else if (property is not null && !Visible(property.SetMethod) && setter is null)
                    {
                        keys.Add(stem);
                    }
                    else
                    {
                        initializer = $"DependencyProperty.Register({(property is null ? "\"" + stem + "\"" : "nameof(" + stem + ")")}, typeof({valueType}), typeof({_name}))";
                    }
                }
                else if (field.IsStatic && field.FieldType.FullName == "System.Windows.RoutedEvent")
                {
                    var stem = Stem(field.Name, "Event");
                    var handler = events.FirstOrDefault(e => e.Name == stem)?.EventHandlerType
                        ?? methods.FirstOrDefault(m => m.IsStatic && m.Name == "Add" + stem + "Handler")?.GetParameters().LastOrDefault()?.ParameterType;
                    var strategy = stem.StartsWith("Preview", StringComparison.Ordinal) ? "Tunnel" : "Bubble";
                    summary = $"Identifies the {Words(stem)} routed event.";
                    initializer = $"EventManager.RegisterRoutedEvent({(events.Any(e => e.Name == stem) ? "nameof(" + stem + ")" : "\"" + stem + "\"")}, RoutingStrategy.{strategy}, typeof({(handler is null ? "RoutedEventHandler" : owner.Name(handler))}), typeof({_name}))";
                }
                else if (field.IsStatic && field.FieldType.FullName is "System.Windows.Input.RoutedCommand" or "System.Windows.Input.RoutedUICommand")
                {
                    summary = $"Identifies the {Words(field.Name)}.";
                    initializer = $"new(\"{field.Name}\", typeof({_name}))";
                }
                else if (field.IsStatic && field.IsInitOnly && !field.FieldType.IsValueType)
                {
                    initializer = field.FieldType.GetConstructor(Type.EmptyTypes) is not null ? "new()" : null;
                }

                return $"{indent}/// <summary>{summary}</summary>\n{indent}{access} {modifiers}{typeName} {field.Name}{(initializer is null ? string.Empty : " = " + initializer)};\n";
            }

            private string Constructor(ConstructorInfo constructor, PropertyInfo[] properties, string indent)
            {
                var text = new StringBuilder();
                text.Append(indent).Append("/// <summary>Initializes a new instance of the <see cref=\"").Append(_name).Append("\"/> ").Append(type.IsValueType ? "struct" : "class").Append(".</summary>\n");
                foreach (var parameter in constructor.GetParameters())
                {
                    text.Append(indent).Append("/// <param name=\"").Append(Escape(parameter.Name!).TrimStart(AtSign)).Append("\">The ").Append(Words(Escape(parameter.Name!).TrimStart(AtSign))).Append(".</param>\n");
                }

                var serialization = constructor.GetParameters() is [{ ParameterType.FullName: "System.Runtime.Serialization.SerializationInfo" }, { ParameterType.FullName: "System.Runtime.Serialization.StreamingContext" }];
                if (serialization)
                {
                    owner._usings.Add("System.Diagnostics.CodeAnalysis");
                    text.Append(indent).Append("[SuppressMessage(\"Style\", \"SST1426\", Justification = \"Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.\")]\n")
                        .Append(indent).Append("[SuppressMessage(\"Style\", \"SST1489\", Justification = \"The protected constructor is required by the canonical public and protected contract.\")]\n")
                        .Append("#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.\n")
                        .Append(indent).Append(Access(constructor)).Append(' ').Append(_name).Append('(').Append(owner.Parameters(constructor)).Append(")\n")
                        .Append(indent).Append("    : base(").Append(owner.Parameters(constructor, namesOnly: true)).Append(")\n#pragma warning restore SYSLIB0051\n").Append(indent).Append("{\n").Append(indent).Append("}\n");
                    return text.ToString();
                }

                text.Append(indent).Append(Access(constructor)).Append(' ').Append(_name).Append('(').Append(owner.Parameters(constructor)).Append(")\n");
                var passed = new HashSet<string>(StringComparer.Ordinal);
                var baseConstructors = type.IsValueType || type.BaseType is null ? [] : type.BaseType.GetConstructors(Declared).Where(c => Visible(c) && !c.IsStatic).OrderBy(c => c.GetParameters().Length).ToArray();
                var target = baseConstructors.Where(c => c.GetParameters().Length > 0).LastOrDefault(c => c.GetParameters().All(bp => constructor.GetParameters().Any(p => p.Name == bp.Name || Derives(p.ParameterType, bp.ParameterType.FullName ?? string.Empty))))
                    ?? (baseConstructors.Any(c => c.GetParameters().Length == 0) ? null : baseConstructors.FirstOrDefault());
                if (target is not null && target.GetParameters().Length > 0)
                {
                    var arguments = new List<string>();
                    foreach (var baseParameter in target.GetParameters())
                    {
                        var match = constructor.GetParameters().FirstOrDefault(p => p.Name == baseParameter.Name && !passed.Contains(p.Name!))
                            ?? constructor.GetParameters().FirstOrDefault(p => !passed.Contains(p.Name!) && (p.ParameterType.ToString() == baseParameter.ParameterType.ToString() || Derives(p.ParameterType, baseParameter.ParameterType.FullName ?? string.Empty)));
                        if (match is null)
                        {
                            arguments.Add($"default({owner.Name(baseParameter.ParameterType)})!");
                            continue;
                        }

                        passed.Add(match.Name!);
                        arguments.Add(Escape(match.Name!));
                    }

                    text.Append(indent).Append("    : base(").Append(string.Join(", ", arguments)).Append(")\n");
                }

                text.Append(indent).Append("{\n");
                foreach (var parameter in constructor.GetParameters().Where(p => !passed.Contains(p.Name!)))
                {
                    var property = properties.FirstOrDefault(p => string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase) && p.PropertyType.ToString() == parameter.ParameterType.ToString() && !IsDependencyBacked(p));
                    if (property is not null && property.GetMethod is { IsAbstract: false, IsStatic: false })
                    {
                        text.Append(indent).Append("    ").Append(property.Name).Append(" = ").Append(Escape(parameter.Name!)).Append(";\n");
                    }
                }

                text.Append(indent).Append("}\n");
                return text.ToString();
            }

            private bool IsDependencyBacked(PropertyInfo property) =>
                _dependencyObject && type.GetField(property.Name + "Property", Declared) is { IsStatic: true, FieldType.FullName: "System.Windows.DependencyProperty" };

            private string Event(EventInfo @event, FieldInfo[] fields, string indent, List<string> storage)
            {
                var add = @event.AddMethod!;
                var handler = owner.Name(@event.EventHandlerType!);
                var modifiers = Modifiers(add);
                var text = new StringBuilder();
                text.Append(indent).Append("/// <summary>Occurs when the ").Append(Words(Stem(@event.Name, "Event"))).Append(" event is raised.</summary>\n");
                if (add.IsAbstract || type.IsInterface)
                {
                    return text.Append(indent).Append(type.IsInterface ? string.Empty : Access(add) + " ").Append(modifiers).Append("event ").Append(handler).Append(' ').Append(@event.Name).Append(";\n").ToString();
                }

                text.Append(indent).Append(Access(add)).Append(' ').Append(modifiers).Append("event ").Append(handler).Append(' ').Append(@event.Name).Append('\n').Append(indent).Append("{\n");
                if (_element && !add.IsStatic && fields.Any(f => f.Name == @event.Name + "Event"))
                {
                    text.Append(indent).Append("    add => AddHandler(").Append(@event.Name).Append("Event, value);\n").Append(indent).Append("    remove => RemoveHandler(").Append(@event.Name).Append("Event, value);\n");
                }
                else
                {
                    var field = "_" + char.ToLowerInvariant(@event.Name[0]) + @event.Name[1..];
                    storage.Add($"/// <summary>Stores the subscribers of the {Words(Stem(@event.Name, "Event"))} event.</summary>\n{indent}private {(add.IsStatic ? "static " : string.Empty)}{handler} {field};\n");
                    text.Append(indent).Append("    add => ").Append(field).Append(" += value;\n").Append(indent).Append("    remove => ").Append(field).Append(" -= value;\n");
                }

                return text.Append(indent).Append("}\n").ToString();
            }

            private string Modifiers(MethodInfo method)
            {
                if (type.IsInterface)
                {
                    return string.Empty;
                }

                if (method.IsStatic)
                {
                    return "static ";
                }

                var newSlot = method.Attributes.HasFlag(MethodAttributes.NewSlot);
                if (method.IsAbstract)
                {
                    return newSlot ? "abstract " : "abstract override ";
                }

                if (method.IsVirtual && !newSlot)
                {
                    return method.IsFinal && !type.IsSealed ? "sealed override " : "override ";
                }

                if (method.IsVirtual && !method.IsFinal)
                {
                    return "virtual ";
                }

                return !method.IsSpecialName && FindInBases(type, method) is not null ? "new " : string.Empty;
            }

            private string Property(PropertyInfo property, FieldInfo[] fields, string indent)
            {
                var getter = Visible(property.GetMethod) ? property.GetMethod : null;
                var setter = Visible(property.SetMethod) ? property.SetMethod : null;
                var accessor = getter ?? setter!;
                var typeName = owner.Name(property.PropertyType);
                var text = new StringBuilder();
                var verb = getter is not null && setter is not null && Access(setter) == Access(getter) ? "Gets or sets" : getter is not null ? "Gets" : "Sets";
                var isBoolean = property.PropertyType.FullName == "System.Boolean";
                text.Append(indent).Append("/// <summary>").Append(verb).Append(isBoolean ? " a value indicating whether " + Words(property.Name) + " applies" : " the " + Words(property.Name)).Append(".</summary>\n");
                var index = property.GetIndexParameters();
                foreach (var parameter in index)
                {
                    text.Append(indent).Append("/// <param name=\"").Append(Escape(parameter.Name!).TrimStart(AtSign)).Append("\">The ").Append(Words(Escape(parameter.Name!).TrimStart(AtSign))).Append(".</param>\n");
                }

                var declaration = index.Length > 0 ? "this[" + string.Join(", ", index.Select(p => owner.Name(p.ParameterType) + " " + Escape(p.Name!))) + "]" : property.Name;
                var prefix = type.IsInterface ? string.Empty : Access(accessor.IsPublic || setter is null || !setter.IsPublic ? accessor : setter) + " ";
                var modifiers = Modifiers(accessor);
                if (modifiers == "new " || (modifiers.Length == 0 && !type.IsInterface && HidesProperty(property)))
                {
                    modifiers = "new ";
                }

                text.Append(indent).Append(prefix).Append(modifiers).Append(typeName).Append(' ').Append(declaration);
                string SetAccess() => setter is not null && getter is not null && Access(setter) != Access(getter) ? Access(setter) + " " : string.Empty;
                if (accessor.IsAbstract || type.IsInterface)
                {
                    return text.Append(" { ").Append(getter is null ? string.Empty : "get; ").Append(setter is null ? string.Empty : SetAccess() + "set; ").Append("}\n").ToString();
                }

                if (IsDependencyBacked(property) && !accessor.IsStatic)
                {
                    var field = fields.First(f => f.Name == property.Name + "Property");
                    var keyed = setter is null || !fields.Contains(field);
                    text.Append('\n').Append(indent).Append("{\n").Append(indent).Append("    get => ").Append(typeName == "object" ? string.Empty : "(" + typeName + ")").Append("GetValue(").Append(property.Name).Append("Property);\n");
                    if (setter is not null)
                    {
                        text.Append(indent).Append("    ").Append(SetAccess()).Append("set => SetValue(").Append(property.Name).Append("Property, value);\n");
                    }

                    _ = keyed;
                    return text.Append(indent).Append("}\n").ToString();
                }

                var isOverride = modifiers.Contains("override", StringComparison.Ordinal);
                if (isOverride)
                {
                    var baseAbstract = BaseProperty(property)?.GetMethod?.IsAbstract ?? BaseProperty(property)?.SetMethod?.IsAbstract ?? false;
                    if (!baseAbstract)
                    {
                        text.Append('\n').Append(indent).Append("{\n");
                        if (getter is not null)
                        {
                            text.Append(indent).Append("    get => base.").Append(index.Length > 0 ? "this" : property.Name).Append(";\n");
                        }

                        if (setter is not null)
                        {
                            text.Append(indent).Append("    ").Append(SetAccess()).Append("set => base.").Append(property.Name).Append(" = value;\n");
                        }

                        return text.Append(indent).Append("}\n").ToString();
                    }
                }

                if (index.Length > 0)
                {
                    text.Append('\n').Append(indent).Append("{\n");
                    if (getter is not null)
                    {
                        text.Append(indent).Append("    get => ").Append(Throw("Item")).Append(";\n");
                    }

                    if (setter is not null)
                    {
                        text.Append(indent).Append("    ").Append(SetAccess()).Append("set => ").Append(Throw("Item")).Append(";\n");
                    }

                    return text.Append(indent).Append("}\n").ToString();
                }

                var initializer = setter is null && !type.IsValueType && !property.PropertyType.IsValueType && !property.PropertyType.IsAbstract && !property.PropertyType.IsInterface && property.PropertyType.FullName != "System.String"
                    && property.PropertyType.GetConstructor(Type.EmptyTypes) is not null && property.PropertyType.GetInterfaces().Any(i => i.FullName == "System.Collections.IEnumerable") ? " = new();" : string.Empty;
                return text.Append(" { ").Append(getter is null ? string.Empty : "get; ").Append(setter is null ? string.Empty : SetAccess() + "set; ").Append('}').Append(initializer).Append('\n').ToString();
            }

            private PropertyInfo? BaseProperty(PropertyInfo property)
            {
                for (var current = type.BaseType; current is not null; current = current.BaseType)
                {
                    if (current.GetProperty(property.Name, Declared) is { } found)
                    {
                        return found;
                    }
                }

                return null;
            }

            private bool HidesProperty(PropertyInfo property) => BaseProperty(property) is { } found && (Visible(found.GetMethod) || Visible(found.SetMethod));

            private string Method(MethodInfo method, FieldInfo[] fields, EventInfo[] events, string indent)
            {
                var text = new StringBuilder();
                var parameters = method.GetParameters();
                var returnsValue = method.ReturnType.FullName != "System.Void";
                var isOperator = method.IsSpecialName && method.Name.StartsWith("op_", StringComparison.Ordinal);
                text.Append(indent).Append("/// <summary>").Append(Summary(method)).Append("</summary>\n");
                foreach (var argument in method.IsGenericMethodDefinition ? method.GetGenericArguments() : [])
                {
                    text.Append(indent).Append("/// <typeparam name=\"").Append(argument.Name).Append("\">The ").Append(Words(argument.Name)).Append(" type.</typeparam>\n");
                }

                var objectEquals = method is { Name: "Equals", IsVirtual: true } && parameters is [{ ParameterType.FullName: "System.Object" }];
                foreach (var parameter in parameters)
                {
                    text.Append(indent).Append("/// <param name=\"").Append(objectEquals ? "obj" : Escape(parameter.Name!).TrimStart(AtSign)).Append("\">The ").Append(objectEquals ? "object to compare" : Words(parameter.Name!)).Append(".</param>\n");
                }

                if (returnsValue)
                {
                    text.Append(indent).Append("/// <returns>").Append(method.ReturnType.FullName == "System.Boolean" ? "<see langword=\"true\"/> when the operation succeeds; otherwise, <see langword=\"false\"/>." : "The " + Words(SimpleName(method.ReturnType.IsByRef || method.ReturnType.IsArray ? method.ReturnType.GetElementType()! : method.ReturnType)) + ".").Append("</returns>\n");
                }

                var generics = method.IsGenericMethodDefinition ? "<" + string.Join(", ", method.GetGenericArguments().Select(a => a.Name)) + ">" : string.Empty;
                var modifiers = Modifiers(method);
                var prefix = type.IsInterface ? string.Empty : Access(method) + " ";
                if (isOperator)
                {
                    var symbol = method.Name switch
                    {
                        "op_Equality" => "operator ==",
                        "op_Inequality" => "operator !=",
                        "op_Implicit" => "implicit operator " + owner.Name(method.ReturnType),
                        "op_Explicit" => "explicit operator " + owner.Name(method.ReturnType),
                        "op_Addition" => "operator +",
                        "op_Subtraction" => "operator -",
                        "op_Multiply" => "operator *",
                        "op_Division" => "operator /",
                        "op_UnaryNegation" => "operator -",
                        "op_LessThan" => "operator <",
                        "op_GreaterThan" => "operator >",
                        "op_LessThanOrEqual" => "operator <=",
                        "op_GreaterThanOrEqual" => "operator >=",
                        _ => "operator " + method.Name,
                    };
                    var conversion = method.Name is "op_Implicit" or "op_Explicit";
                    var body = method.Name switch
                    {
                        "op_Equality" => $"Equals({Escape(parameters[0].Name!)}, {Escape(parameters[1].Name!)})",
                        "op_Inequality" => $"!Equals({Escape(parameters[0].Name!)}, {Escape(parameters[1].Name!)})",
                        _ => Throw(method.Name),
                    };
                    return text.Append(indent).Append("public static ").Append(conversion ? string.Empty : owner.Name(method.ReturnType) + " ").Append(symbol).Append('(').Append(owner.Parameters(method)).Append(") => ").Append(body).Append(";\n").ToString();
                }

                text.Append(indent).Append(prefix).Append(modifiers).Append(owner.Name(method.ReturnType)).Append(' ').Append(method.Name).Append(generics).Append('(').Append(owner.Parameters(method)).Append(')');
                if (method.IsAbstract || type.IsInterface)
                {
                    return text.Append(";\n").ToString();
                }

                var expression = Body(method, fields, events, modifiers);
                if (type.GetMethods(Declared).Count(m => m.Name == method.Name) > 1)
                {
                    var signature = string.Join(", ", parameters.Select(p => SimpleName(p.ParameterType.IsByRef ? p.ParameterType.GetElementType()! : p.ParameterType)));
                    signature = signature.Length > 70 ? parameters.Length.ToString(CultureInfo.InvariantCulture) + " parameters" : signature;
                    expression = expression.Replace($"{_name}.{method.Name} is not implemented", $"{_name}.{method.Name}({signature}) is not implemented", StringComparison.Ordinal);
                }

                if (method.Name == "GetObjectData" && modifiers.Contains("override", StringComparison.Ordinal) && parameters.Length == 2)
                {
                    owner._usings.Add("System.Diagnostics.CodeAnalysis");
                    var attributes = $"{indent}[SuppressMessage(\"Style\", \"SST1426\", Justification = \"Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.\")]\n{indent}[SuppressMessage(\"Style\", \"SST1489\", Justification = \"The override is required by the canonical public contract.\")]\n#pragma warning disable CS0672 // The canonical override does not declare an Obsolete attribute.\n";
                    var declaration = text.ToString();
                    var start = declaration.LastIndexOf(indent + prefix, StringComparison.Ordinal);
                    return declaration[..start] + attributes + declaration[start..] + $"\n#pragma warning restore CS0672\n{indent}{{\n#pragma warning disable SYSLIB0051 // Preserve the canonical serialization contract without adding public attributes.\n{indent}    base.GetObjectData({owner.Parameters(method, namesOnly: true)});\n#pragma warning restore SYSLIB0051\n{indent}}}\n";
                }

                if (method.Name == "Dispose" && parameters.Length == 0 && !method.IsStatic && method.ReturnType.FullName == "System.Void")
                {
                    var disposing = type.GetMethods(Declared).Any(m => m.Name == "Dispose" && m.GetParameters().Length == 1) || FindDisposeBool();
                    return text.Append('\n').Append(indent).Append("{\n").Append(disposing ? indent + "    Dispose(true);\n" : string.Empty).Append(type.IsSealed ? string.Empty : indent + "    GC.SuppressFinalize(this);\n").Append(indent).Append("}\n").ToString();
                }

                if (method.Name == "Dispose" && parameters.Length == 1 && parameters[0].ParameterType.FullName == "System.Boolean" && !modifiers.Contains("override", StringComparison.Ordinal))
                {
                    return text.Append('\n').Append(indent).Append("{\n").Append(indent).Append("}\n").ToString();
                }

                return text.Append(" => ").Append(expression).Append(";\n").ToString();
            }

            private bool FindDisposeBool()
            {
                for (var current = type.BaseType; current is not null; current = current.BaseType)
                {
                    if (current.GetMethods(Declared).Any(m => m.Name == "Dispose" && Visible(m) && m.GetParameters() is [{ ParameterType.FullName: "System.Boolean" }]))
                    {
                        return true;
                    }
                }

                return false;
            }

            private static string Summary(MethodInfo method)
            {
                var name = method.Name;
                var words = Words(name);
                if (name.StartsWith("On", StringComparison.Ordinal) && name.Length > 2 && char.IsUpper(name[2]))
                {
                    return "Responds to the " + Words(name[2..]) + " notification.";
                }

                if (name.StartsWith("Get", StringComparison.Ordinal) && name.Length > 3)
                {
                    return "Gets the " + Words(name[3..]) + ".";
                }

                if (name.StartsWith("Set", StringComparison.Ordinal) && name.Length > 3)
                {
                    return "Sets the " + Words(name[3..]) + ".";
                }

                return "Performs the " + words + " operation.";
            }

            private string Body(MethodInfo method, FieldInfo[] fields, EventInfo[] events, string modifiers)
            {
                var parameters = method.GetParameters();
                var arguments = owner.Parameters(method, namesOnly: true);
                var name = method.Name;
                if (method.IsStatic && parameters.Length >= 1 && parameters[0].ParameterType.FullName == "System.Windows.DependencyObject")
                {
                    var first = Escape(parameters[0].Name!);
                    if (name.StartsWith("Get", StringComparison.Ordinal) && parameters.Length == 1 && fields.Any(f => f.Name == name[3..] + "Property"))
                    {
                        return (owner.Name(method.ReturnType) == "object" ? string.Empty : "(" + owner.Name(method.ReturnType) + ")") + $"({first} ?? throw new ArgumentNullException(nameof({first}))).GetValue({name[3..]}Property)";
                    }

                    if (name.StartsWith("Set", StringComparison.Ordinal) && parameters.Length == 2 && fields.Any(f => f.Name == name[3..] + "Property"))
                    {
                        return $"({first} ?? throw new ArgumentNullException(nameof({first}))).SetValue({name[3..]}Property, {Escape(parameters[1].Name!)})";
                    }

                    foreach (var verb in new[] { "Add", "Remove" })
                    {
                        if (name.StartsWith(verb, StringComparison.Ordinal) && name.EndsWith("Handler", StringComparison.Ordinal) && parameters.Length == 2
                            && fields.Any(f => f.Name == name[verb.Length..^"Handler".Length] + "Event"))
                        {
                            _needsEventTarget = true;
                            return $"EventTarget({first}).{verb}Handler({name[verb.Length..^"Handler".Length]}Event, {Escape(parameters[1].Name!)})";
                        }
                    }
                }

                if (modifiers.Contains("override", StringComparison.Ordinal))
                {
                    if (name == "OnCreateAutomationPeer" && PeerType() is { } peer)
                    {
                        return "new " + owner.Name(peer) + "(this)";
                    }

                    if (name == "GetClassNameCore")
                    {
                        var stem = Stem(_name, "AutomationPeer");
                        return "\"" + (stem.EndsWith("Data", StringComparison.Ordinal) ? stem[..^4] : stem) + "\"";
                    }

                    if (FindInBases(type, method) is { IsAbstract: false } && !IsEqualityMember(method))
                    {
                        return $"base.{name}({arguments})";
                    }
                }

                if (name.StartsWith("On", StringComparison.Ordinal) && parameters.Length == 1 && method.ReturnType.FullName == "System.Void" && !method.IsStatic)
                {
                    var stem = name[2..];
                    if (_element && fields.Any(f => f.Name == stem + "Event") && Derives(parameters[0].ParameterType, "System.Windows.RoutedEventArgs"))
                    {
                        return $"RaiseEvent({Escape(parameters[0].Name!)})";
                    }

                    if (events.Any(e => e.Name == stem) && !(_element && fields.Any(f => f.Name == stem + "Event")))
                    {
                        return $"_{char.ToLowerInvariant(stem[0])}{stem[1..]}?.Invoke(this, {Escape(parameters[0].Name!)})";
                    }
                }

                return Throw(name);
            }

            private IEnumerable<string> Explicit(string indent)
            {
                if (type.IsInterface)
                {
                    yield break;
                }

                var inherited = type.BaseType?.GetInterfaces().Select(i => i.ToString()).ToHashSet(StringComparer.Ordinal) ?? [];
                foreach (var contract in type.GetInterfaces().Where(i => !inherited.Contains(i.ToString())).OrderBy(i => i.FullName, StringComparer.Ordinal))
                {
                    var contractName = owner.Name(contract);
                    foreach (var property in contract.GetProperties())
                    {
                        if (HasPublic(property.Name, property.GetIndexParameters().Length, property.PropertyType, isProperty: true))
                        {
                            continue;
                        }

                        var index = property.GetIndexParameters();
                        var declaration = index.Length > 0 ? "this[" + string.Join(", ", index.Select(p => owner.Name(p.ParameterType) + " " + Escape(p.Name!))) + "]" : property.Name;
                        var text = new StringBuilder();
                        text.Append(indent).Append("/// <inheritdoc/>\n").Append(indent).Append(owner.Name(property.PropertyType)).Append(' ').Append(contractName).Append('.').Append(declaration).Append('\n').Append(indent).Append("{\n");
                        if (property.GetMethod is not null)
                        {
                            text.Append(indent).Append("    get => ").Append(Throw(property.Name)).Append(";\n");
                        }

                        if (property.SetMethod is not null)
                        {
                            text.Append(indent).Append("    set => ").Append(Throw(property.Name)).Append(";\n");
                        }

                        yield return text.Append(indent).Append("}\n").ToString();
                    }

                    foreach (var @event in contract.GetEvents())
                    {
                        if (type.GetEvent(@event.Name, BindingFlags.Public | BindingFlags.Instance) is not null)
                        {
                            continue;
                        }

                        yield return $"{indent}/// <inheritdoc/>\n{indent}event {owner.Name(@event.EventHandlerType!)} {contractName}.{@event.Name}\n{indent}{{\n{indent}    add => {Throw(@event.Name)};\n{indent}    remove => {Throw(@event.Name)};\n{indent}}}\n";
                    }

                    foreach (var method in contract.GetMethods().Where(m => !m.IsSpecialName))
                    {
                        if (contract.FullName == "System.IDisposable" && FindPublic(method) is null)
                        {
                            var disposing = type.GetMethods(Declared).Any(m => m.Name == "Dispose" && m.GetParameters().Length == 1) || FindDisposeBool();
                            yield return $"{indent}/// <inheritdoc/>\n{indent}void IDisposable.Dispose()\n{indent}{{\n{(disposing ? indent + "    Dispose(true);\n" : string.Empty)}{(type.IsSealed ? string.Empty : indent + "    GC.SuppressFinalize(this);\n")}{indent}}}\n";
                            continue;
                        }

                        var match = FindPublic(method);
                        if (match is not null && match.ReturnType.ToString() == method.ReturnType.ToString())
                        {
                            continue;
                        }

                        var body = match is not null ? $"{method.Name}({owner.Parameters(method, namesOnly: true)})" : Throw(method.Name);
                        yield return $"{indent}/// <inheritdoc/>\n{indent}{owner.Name(method.ReturnType)} {contractName}.{method.Name}({owner.Parameters(method)}) => {body};\n";
                    }
                }
            }

            private MethodInfo? FindPublic(MethodInfo method)
            {
                for (var current = type; current is not null; current = current.BaseType)
                {
                    foreach (var candidate in current.GetMethods(Declared))
                    {
                        if (candidate.IsPublic && !candidate.IsStatic && candidate.Name == method.Name && SameParameters(candidate, method))
                        {
                            return candidate;
                        }
                    }
                }

                return null;
            }

            private bool HasPublic(string name, int indexCount, Type propertyType, bool isProperty)
            {
                _ = isProperty;
                for (var current = type; current is not null; current = current.BaseType)
                {
                    foreach (var candidate in current.GetProperties(Declared))
                    {
                        if (candidate.Name == name && candidate.GetIndexParameters().Length == indexCount && candidate.PropertyType.ToString() == propertyType.ToString()
                            && (candidate.GetMethod?.IsPublic == true || candidate.SetMethod?.IsPublic == true))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }
    }
}

using System.Globalization;
using System.Text;

namespace ThemeDictionaryGenerator;

internal sealed partial class Generator
{
    private const string Indent = "    ";
    private const int RegistrationsPerMethod = 28;

    public void WriteFiles()
    {
        Directory.CreateDirectory(_o.OutDir);
        foreach (var old in Directory.GetFiles(_o.OutDir, _o.ClassName + "*.cs"))
        {
            File.Delete(old);
        }

        _i.ForceConstant = _m.IsPublicTypeName;
        var allLines = _methods.SelectMany(static m => m.Lines).Concat(_buildChunks.SelectMany(static m => m.Lines)).ToList();
        var table = _i.BuildTable(allLines);
        var files = new List<(string Name, string Content)>();
        var constants = table.Constants().ToList();
        var part = 1;
        files.Add(MainFile());
        if (!_o.TestMode)
        {
            files.Add((Initializer.FileName(_o.ClassName), Initializer.Source(_o, $"// Adapted from dotnet/wpf v11.0.0, {_o.SourceLabel}.\n// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.\n")));
        }

        part++;
        var batches = Batch(constants, 150).ToList();
        var splitKeys = batches.Count(static batch => batch.Any(static c => c.IsResourceKey)) > 1;
        foreach (var batch in batches)
        {
            files.Add(ConstantsFile(batch, part++, splitKeys));
        }

        var statics = _methods.Where(static m => !m.IsInstance).ToList();
        var instances = _methods.Where(static m => m.IsInstance).ToList();
        foreach (var (group, isInstance) in new[] { (statics, false), (instances, true) })
        {
            foreach (var batch in BatchByLines(group))
            {
                files.Add(MethodsFile(batch, table, isInstance, part++));
            }
        }

        foreach (var (name, content) in files)
        {
            File.WriteAllText(Path.Combine(_o.OutDir, name), content);
        }

        Console.WriteLine($"wrote {files.Count} files, {_methods.Count} methods, {constants.Count} constants");
    }

    private static IEnumerable<List<T>> Batch<T>(List<T> items, int size)
    {
        for (var i = 0; i < items.Count; i += size)
        {
            yield return items.GetRange(i, Math.Min(size, items.Count - i));
        }
    }

    private IEnumerable<List<MethodW>> BatchByLines(List<MethodW> methods)
    {
        var current = new List<MethodW>();
        var lines = 0;
        foreach (var method in methods)
        {
            var cost = method.Lines.Count + 4;
            if (lines + cost > _o.MaxFileLines && current.Count > 0)
            {
                yield return current;
                current = [];
                lines = 0;
            }

            current.Add(method);
            lines += cost;
        }

        if (current.Count > 0)
        {
            yield return current;
        }
    }

    private string Header()
    {
        var sb = new StringBuilder();
        _ = sb.Append("// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.\n");
        _ = sb.Append("// Chris Pulman and contributors licenses this file to you under the MIT license.\n");
        _ = sb.Append("// See the LICENSE file in the project root for full license information.\n");
        _ = sb.Append($"// Adapted from dotnet/wpf v11.0.0, {_o.SourceLabel}.\n");
        _ = sb.Append("// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.\n");
        return sb.ToString();
    }

    private string Usings(string code, params string[] extra)
    {
        var sb = new StringBuilder();
        if (_o.ExternAlias is not null)
        {
            _ = sb.Append($"extern alias {_o.ExternAlias};\n");
        }

        var set = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var ns in _m.NamespacesUsedBy(code))
        {
            _ = set.Add(ns);
        }

        foreach (var ns in extra)
        {
            _ = set.Add(ns);
        }

        var lines = new List<(int Group, string Ns, string Text)>();
        foreach (var u in set.Where(u => !_o.SkipUsings.Contains(u) && !string.Equals(u, _o.Namespace, StringComparison.Ordinal) && !(_o.ExternAlias is not null && string.Equals(u, "Microsoft.Windows.Themes", StringComparison.Ordinal))))
        {
            lines.Add((u.StartsWith("System", StringComparison.Ordinal) ? 0 : 1, u, $"using {u};"));
        }

        if (_o.ExternAlias is not null && code.Contains(Support, StringComparison.Ordinal))
        {
            lines.Add((1, "Microsoft.Windows.Themes", "using Microsoft.Windows.Themes;"));
        }

        foreach (var (_, _, text) in lines.OrderBy(static l => l.Group).ThenBy(static l => l.Ns, StringComparer.Ordinal))
        {
            _ = sb.Append(text).Append('\n');
        }

        var aliasLines = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (alias, full) in _m.Aliases.Where(a => System.Text.RegularExpressions.Regex.IsMatch(code, $"\\b{a.Key}\\b")))
        {
            aliasLines[alias] = $"using {alias} = {full};\n";
        }

        if (_o.ExternAlias is not null)
        {
            foreach (var name in _m.ThemeTypes.Where(n => System.Text.RegularExpressions.Regex.IsMatch(code, $"\\b{n}\\b")))
            {
                aliasLines[name] = $"using {name} = {_o.ExternAlias}::Microsoft.Windows.Themes.{name};\n";
            }
        }

        foreach (var line in aliasLines.Values)
        {
            _ = sb.Append(line);
        }

        return sb.ToString();
    }

    private string ClassOpen(string summary) =>
        $"\nnamespace {_o.Namespace};\n\n/// <summary>{summary}</summary>\ninternal sealed partial class {_o.ClassName}\n{{\n";

    private (string Name, string Content) MainFile()
    {
        var body = new StringBuilder();
        _ = body.Append($"{Indent}/// <summary>The name of the assembly that holds the dictionary.</summary>\n{Indent}internal const string AssemblyName = \"{_o.AssemblyName}\";\n\n");
        _ = body.Append($"{Indent}/// <summary>The resource name of the dictionary.</summary>\n{Indent}internal const string ResourceName = \"{_o.ResourceName}\";\n\n");
        _ = body.Append($"{Indent}/// <summary>The dictionary that is being built.</summary>\n{Indent}private readonly ResourceDictionary _resources = new();\n\n");
        if (!_o.TestMode)
        {
            _ = body.Append($"{Indent}/// <summary>Initializes static members of the <see cref=\"{_o.ClassName}\"/> class: registers the dictionary and the element types its templates create.</summary>\n");
            _ = body.Append($"{Indent}static {_o.ClassName}()\n{Indent}{{\n");
            var typeChunks = Batch(_factoryTypes.OrderBy(static t => t.FullName, StringComparer.Ordinal).ToList(), RegistrationsPerMethod).ToList();
            for (var i = 0; i < typeChunks.Count; i++)
            {
                _ = body.Append($"{Indent}{Indent}RegisterElementTypes{i + 1}();\n");
            }

            _ = body.Append($"{Indent}{Indent}SystemResources.RegisterThemeDictionary(AssemblyName, ResourceName, Create);\n");
            foreach (var uri in _o.Uris)
            {
                _ = body.Append($"{Indent}{Indent}ResourceDictionary.RegisterSource(new(\"{uri}\", UriKind.RelativeOrAbsolute), Create);\n");
            }

            _ = body.Append($"{Indent}}}\n\n");
        }

        _ = body.Append($"{Indent}/// <summary>Builds the dictionary in one initialization phase, as BAML does, so that consumers hear of it once.</summary>\n{Indent}/// <returns>The dictionary.</returns>\n");
        _ = body.Append($"{Indent}internal static ResourceDictionary Create() => new {_o.ClassName}().Build();\n\n");
        if (!_o.TestMode)
        {
            var registrations = Batch(_factoryTypes.OrderBy(static t => t.FullName, StringComparer.Ordinal).ToList(), RegistrationsPerMethod).ToList();
            for (var i = 0; i < registrations.Count; i++)
            {
                _ = body.Append($"{Indent}/// <summary>Registers the element types that the templates create, part {i + 1}.</summary>\n{Indent}private static void RegisterElementTypes{i + 1}()\n{Indent}{{\n");
                foreach (var type in registrations[i])
                {
                    _ = body.Append($"{Indent}{Indent}RPF.FrameworkElementFactoryTypeRegistry.Register(typeof({_m.CsName(type)}));\n");
                }

                _ = body.Append($"{Indent}}}\n\n");
            }
        }

        _ = body.Append($"{Indent}/// <summary>Adds every top level resource of the XAML file to the dictionary.</summary>\n{Indent}/// <returns>The dictionary.</returns>\n");
        _ = body.Append($"{Indent}private ResourceDictionary Build()\n{Indent}{{\n{Indent}{Indent}_resources.BeginInit();\n");
        foreach (var chunk in _buildChunks)
        {
            _ = body.Append($"{Indent}{Indent}{chunk.Name}();\n");
        }

        _ = body.Append($"{Indent}{Indent}_resources.EndInit();\n{Indent}{Indent}return _resources;\n{Indent}}}\n}}\n");
        var sb = new StringBuilder();
        _ = sb.Append(Header());
        _ = sb.Append(Usings(body.ToString(), "System.Windows"));
        if (!_o.TestMode)
        {
            _ = sb.Append($"\n[assembly: ThemeDictionaryProvider(typeof({_o.Namespace}.{_o.ClassName}))]\n");
        }

        _ = sb.Append(ClassOpen($"The theme dictionary {_o.ResourceName} of {_o.AssemblyName}, built in code from {Path.GetFileName(_o.Xaml)}."));
        _ = sb.Append(body);
        return ($"{_o.ClassName}.cs", sb.ToString());
    }

    private (string Name, string Content) ConstantsFile(List<(string Name, string Type, string Value, string Doc, bool IsResourceKey)> batch, int part, bool splitKeys)
    {
        var sb = new StringBuilder();
        _ = sb.Append(Header());
        _ = sb.Append(ClassOpen($"Part {part.ToString(CultureInfo.InvariantCulture)} of the theme dictionary {_o.ResourceName}: the values that the dictionary uses more than once."));
        foreach (var c in batch)
        {
            if (c.IsResourceKey)
            {
                continue;
            }

            var value = c.Value.Contains('\n', StringComparison.Ordinal) ? "\n" + Indent + Indent + c.Value.Replace("\n", "\n" + Indent + Indent, StringComparison.Ordinal) : " " + c.Value;
            _ = sb.Append($"{Indent}/// <summary>{c.Doc}</summary>\n{Indent}private const {c.Type} {c.Name} ={value};\n\n");
        }

        var keys = batch.Where(static c => c.IsResourceKey).ToList();
        if (keys.Count > 0)
        {
            var modifier = splitKeys ? "partial " : string.Empty;
            _ = sb.Append($"{Indent}/// <summary>The dictionary's named XAML resources.</summary>\n{Indent}private static {modifier}class ResourceKeys\n{Indent}{{\n");
            foreach (var key in keys)
            {
                _ = sb.Append($"{Indent}{Indent}/// <summary>{key.Doc}</summary>\n{Indent}{Indent}internal const string {key.Name} = {key.Value};\n\n");
            }

            sb.Length--;
            _ = sb.Append($"{Indent}}}\n\n");
        }

        sb.Length -= 1;
        _ = sb.Append("}\n");
        return ($"{_o.ClassName}.Part{part:D2}.cs", sb.ToString());
    }

    private (string Name, string Content) MethodsFile(List<MethodW> methods, ConstantTable table, bool instance, int part)
    {
        var body = new StringBuilder();
        foreach (var method in methods)
        {
            _ = body.Append($"{Indent}/// <summary>{method.Summary}.</summary>\n");
            foreach (var parameter in method.Params)
            {
                _ = body.Append($"{Indent}/// <param name=\"{parameter.Name}\">{parameter.Doc}</param>\n");
            }

            if (!string.Equals(method.ReturnType, "void", StringComparison.Ordinal))
            {
                _ = body.Append($"{Indent}/// <returns>The created object.</returns>\n");
            }

            var parameters = string.Join(", ", method.Params.Select(static p => $"{p.Type} {p.Name}"));
            _ = body.Append($"{Indent}private {(instance ? string.Empty : "static ")}{method.ReturnType} {method.Name}({parameters})\n{Indent}{{\n");
            foreach (var line in method.Lines)
            {
                foreach (var wrapped in Wrap(_i.Resolve(line, table), Indent + Indent))
                {
                    _ = body.Append(wrapped).Append('\n');
                }
            }

            _ = body.Append($"{Indent}}}\n\n");
        }

        body.Length -= 1;
        var sb = new StringBuilder();
        _ = sb.Append(Header());
        _ = sb.Append(Usings(body.ToString()));
        _ = sb.Append(ClassOpen($"Part {part.ToString(CultureInfo.InvariantCulture)} of the theme dictionary {_o.ResourceName}: {(instance ? "instance" : "static")} methods that create its resources."));
        _ = sb.Append(body);
        _ = sb.Append("}\n");
        return ($"{_o.ClassName}.Part{part:D2}.cs", sb.ToString());
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Metadata-only scoped comparison; neither implementation is executed.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.Json;
var framework=Directory.GetFiles(args[0],"*.dll");
var candidates=Compile(File.ReadAllLines(args[1]).Concat(framework));
var references=Compile(File.ReadAllLines(args[2]).Concat(framework));
var names=File.ReadAllLines(args[3]);
var types=names.Select(name=>{
var actual=candidates.GetTypeByMetadataName(name);var expected=references.GetTypeByMetadataName(name);
var left=Describe(actual);var right=Describe(expected);
return new{name,candidatePresent=actual is not null,referencePresent=expected is not null,missing=right.Except(left).ToArray(),extra=left.Except(right).ToArray()};}).ToArray();
// Includes the formatter result-carrier declarations in the selected cohort.
const string caller = """
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
public sealed class OrdinarySource : TextSource
{
    public override TextRun GetTextRun(int textSourceCharacterIndex) => new TextEndOfLine(1);
    public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit) => null;
    public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex) => textSourceCharacterIndex;
}
public sealed class OrdinaryMarker : TextMarkerProperties
{
    public override double Offset => -1;
    public override TextSource TextSource => new OrdinarySource();
}
public sealed class OrdinaryParagraph : TextParagraphProperties
{
    public override FlowDirection FlowDirection => FlowDirection.LeftToRight;
    public override TextAlignment TextAlignment => TextAlignment.Left;
    public override double LineHeight => 0;
    public override bool FirstLineInParagraph => true;
    public override TextRunProperties DefaultTextRunProperties => null;
    public override TextWrapping TextWrapping => TextWrapping.Wrap;
    public override TextMarkerProperties TextMarkerProperties => new OrdinaryMarker();
    public override double Indent => 0;
}
public static class OrdinaryParagraphCaller
{
    public static TextParagraphProperties Create() => new OrdinaryParagraph();
    public static bool Check(TextParagraphProperties paragraph)
    {
        TextSource source = paragraph.TextMarkerProperties.TextSource;
        source.PixelsPerDip = 1.25;
        return !paragraph.AlwaysCollapsible && paragraph.Tabs == null &&
            paragraph.TextDecorations == null && paragraph.ParagraphIndent == 0 &&
            paragraph.TextMarkerProperties.Offset == -1 && source.PixelsPerDip == 1.25 &&
            source.GetTextRun(0).Length == 1 &&
            source.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(-1) == -1;
    }
}
""";
var callerChecks = new { candidate = CheckCaller(candidates, caller), reference = CheckCaller(references, caller) };
if(args.Length>4)
{
    using var output=File.Create(args[4]);
    var result=references.AddSyntaxTrees(CSharpSyntaxTree.ParseText(caller)).Emit(output);
    if(!result.Success)throw new InvalidOperationException(string.Join(Environment.NewLine,result.Diagnostics));
}
Console.WriteLine(JsonSerializer.Serialize(new{scope="Declared accessible type, field, property, event and method symbols plus explicit interface declarations; excludes custom attributes except params/readonly projections, recursive annotations, assembly identity and runtime behavior",callerChecks,types},new JsonSerializerOptions{WriteIndented=true}));
static object CheckCaller(CSharpCompilation compilation, string source)
{
    var result = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source)).Emit(Stream.Null);
    return new { success = result.Success, errors = result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToArray() };
}
static CSharpCompilation Compile(IEnumerable<string> paths)=>CSharpCompilation.Create("Audit",references:paths.Distinct().Select(p=>MetadataReference.CreateFromFile(p)),options:new(OutputKind.DynamicallyLinkedLibrary));
static string Type(ITypeSymbol? type)=>type?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)??"none";
static bool Visible(ISymbol symbol)=>symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal;
static string Parameters(IEnumerable<IParameterSymbol> parameters)=>string.Join(",",parameters.Select(p=>$"{p.RefKind}:{Type(p.Type)}:{p.Name}:params={p.IsParams}:default={p.HasExplicitDefaultValue}:{(p.HasExplicitDefaultValue?p.ExplicitDefaultValue:null)}"));
static string Access(IMethodSymbol? method)=>method is null?"none":method.DeclaredAccessibility.ToString();
static string[] Describe(INamedTypeSymbol? type)
{
if(type is null)return [];
var ownerProjection=type.ToDisplayString() is "System.Windows.Documents.TextElement" or "System.Windows.Controls.TextBlock" or "System.Windows.Documents.FlowDocument";
var rows=ownerProjection?new List<string>():new List<string>{$"type:{type.TypeKind}:{type.DeclaredAccessibility}:sealed={type.IsSealed}:abstract={type.IsAbstract}:readonly={type.IsReadOnly}:static={type.IsStatic}:base={Type(type.BaseType)}:enum={Type(type.EnumUnderlyingType)}"};
if(!ownerProjection)rows.AddRange(type.Interfaces.Select(i=>"interface:"+Type(i)));
foreach(var member in type.GetMembers())
{
if(ownerProjection&&member.Name is not ("TextEffectsProperty" or "TextEffects" or "get_TextEffects" or "set_TextEffects"))continue;
var explicitMember=member is IMethodSymbol method && method.ExplicitInterfaceImplementations.Length!=0 || member is IPropertySymbol property && property.ExplicitInterfaceImplementations.Length!=0;
if(!Visible(member)&&!explicitMember)continue;
rows.Add(member switch
{
IFieldSymbol f=>$"field:{f.DeclaredAccessibility}:{f.IsStatic}:{f.IsReadOnly}:{f.IsConst}:{Type(f.Type)}:{f.Name}:{f.ConstantValue}",
IPropertySymbol p=>$"property:{p.DeclaredAccessibility}:{p.IsStatic}:{p.IsAbstract}:{p.IsVirtual}:{p.IsOverride}:{p.IsSealed}:{Type(p.Type)}:{p.MetadataName}({Parameters(p.Parameters)}):get={Access(p.GetMethod)}:set={Access(p.SetMethod)}",
IEventSymbol e=>$"event:{e.DeclaredAccessibility}:{e.IsStatic}:{e.IsAbstract}:{e.IsVirtual}:{e.IsOverride}:{e.IsSealed}:{Type(e.Type)}:{e.Name}",
IMethodSymbol m=>$"method:{m.MethodKind}:{m.DeclaredAccessibility}:{m.IsStatic}:{m.IsAbstract}:{m.IsVirtual}:{m.IsOverride}:{m.IsSealed}:readonly={m.IsReadOnly}:{Type(m.ReturnType)}:{m.MetadataName}({Parameters(m.Parameters)}):ref={m.ReturnsByRef}:refreadonly={m.ReturnsByRefReadonly}",
_=>"ignored"
});
}
return rows.Where(r=>r!="ignored").Order(StringComparer.Ordinal).ToArray();
}

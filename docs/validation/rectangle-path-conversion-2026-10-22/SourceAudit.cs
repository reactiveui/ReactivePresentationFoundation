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
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
public sealed class OrdinaryRunProperties : TextRunProperties
{
    public override Typeface Typeface => new Typeface("Example");
    public override double FontRenderingEmSize => 12;
    public override double FontHintingEmSize => 12;
    public override TextDecorationCollection TextDecorations => null;
    public override Brush ForegroundBrush => Brushes.Black;
    public override Brush BackgroundBrush => null;
    public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;
    public override TextEffectCollection TextEffects => null;
}
public sealed class OrdinaryTextRun : TextRun
{
    public override CharacterBufferReference CharacterBufferReference => new CharacterBufferReference("abc", 0);
    public override int Length => 3;
    public override TextRunProperties Properties => new OrdinaryRunProperties { PixelsPerDip = 1.5 };
}
public static class OrdinaryCharacterCaller
{
    public static TextRun Create() => new TextCharacters("abc", new OrdinaryRunProperties { PixelsPerDip = 1.5 });
}
public static class OrdinaryControlCaller
{
    public static TextRun[] Create()
    {
        TextRunProperties properties = new OrdinaryRunProperties { PixelsPerDip = 1.5 };
        return new TextRun[] { new TextEndOfLine(1), new TextEndOfLine(2, properties), new TextEndOfParagraph(1), new TextEndOfParagraph(2, properties), new TextEndOfSegment(1), new TextHidden(1) };
    }
}
public sealed class OrdinaryModifier : TextModifier
{
    public override int Length => 3;
    public override TextRunProperties Properties => new OrdinaryRunProperties { PixelsPerDip = 1.5 };
    public override bool HasDirectionalEmbedding => true;
    public override FlowDirection FlowDirection => FlowDirection.RightToLeft;
    public override TextRunProperties ModifyProperties(TextRunProperties properties) => properties;
}
public static class OrdinaryModifierCaller
{
    public static TextRun Create() => new OrdinaryModifier();
    public static TextRunProperties Apply(TextModifier modifier, TextRunProperties properties) => modifier.ModifyProperties(properties);
}
public static class OrdinaryCollapseCaller
{
    public static TextCollapsingProperties[] Create()
    {
        TextRunProperties properties = new OrdinaryRunProperties { PixelsPerDip = 1.5 };
        return new TextCollapsingProperties[] { new TextTrailingCharacterEllipsis(17.25, properties), new TextTrailingWordEllipsis(17.25, properties) };
    }
}
public sealed class OrdinaryEmbeddedObject : TextEmbeddedObject
{
    public override CharacterBufferReference CharacterBufferReference => default;
    public override int Length => 1;
    public override TextRunProperties Properties => null;
    public override LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;
    public override LineBreakCondition BreakAfter => LineBreakCondition.BreakAlways;
    public override bool HasFixedSize => true;
    public override TextEmbeddedObjectMetrics Format(double remainingParagraphWidth) => new TextEmbeddedObjectMetrics(remainingParagraphWidth, 4, 2);
    public override Rect ComputeBoundingBox(bool rightToLeft, bool sideways) => new Rect(1, 2, 3, 4);
    public override void Draw(DrawingContext drawingContext, Point origin, bool rightToLeft, bool sideways) => drawingContext.DrawRectangle(Brushes.Black, null, new Rect(origin.X, origin.Y, 3, 4));
}
public static class OrdinaryEmbeddedCaller
{
    public static TextEmbeddedObject Create() => new OrdinaryEmbeddedObject();
    public static void Paint(TextEmbeddedObject value, DrawingContext context) => value.Draw(context, new Point(5, 6), false, true);
    public static TextEmbeddedObjectMetrics Measure(TextEmbeddedObject value) => value.Format(17);
}
public static class OrdinaryBoundsCaller
{
    public static bool Check(TextBounds bounds, TextRunBounds run) => bounds.FlowDirection == FlowDirection.RightToLeft && bounds.TextRunBounds.Count == 1 && object.ReferenceEquals(bounds.TextRunBounds[0], run) && bounds.Rectangle == run.Rectangle && run.TextSourceCharacterIndex == 2 && run.Length == 5 && run.TextRun.Length == 3;
}
public static class OrdinaryGeometryRegionCaller
{
    public static GeometryHitTestParameters Create() => new GeometryHitTestParameters(new LineGeometry(new Point(2, 3), new Point(7, 11), new MatrixTransform(new Matrix(2, 0, 0, 3, 5, 7))));
    public static bool Check(GeometryHitTestParameters value)
    {
        PathGeometry path = (PathGeometry)value.HitGeometry;
        return path.IsFrozen && path.Figures[0].StartPoint == new Point(2, 3) && ((LineSegment)path.Figures[0].Segments[0]).Point == new Point(7, 11) && path.Transform.Value == new Matrix(2, 0, 0, 3, 5, 7) && object.ReferenceEquals(path, value.HitGeometry);
    }
}
public static class OrdinaryEllipsePathCaller
{
    public static PathGeometry Create() => PathGeometry.CreateFromGeometry(new EllipseGeometry(new Point(24, 24), 16, 8, new TranslateTransform(5, 7)));
    public static bool Check(PathGeometry path)
    {
        var figure = path.Figures[0];
        var curve = figure.Segments[0] as PolyBezierSegment;
        return !path.IsFrozen && figure.IsFilled && figure.IsClosed && figure.StartPoint == new Point(40, 24) && figure.Segments.Count == 1 && curve != null && curve.Points.Count == 12 && curve.IsStroked && curve.IsSmoothJoin && path.Transform.Value.OffsetX == 5 && path.Transform.Value.OffsetY == 7;
    }
}
public static class OrdinaryRectanglePathCaller
{
    public static PathGeometry Create() => PathGeometry.CreateFromGeometry(new RectangleGeometry(new Rect(10, 20, 100, 60), -20, 10, new TranslateTransform(3, 4)));
    public static bool Check(PathGeometry path)
    {
        var figure = path.Figures[0];
        return !path.IsFrozen && figure.IsFilled && figure.IsClosed && figure.StartPoint == new Point(10, 30) && figure.Segments.Count == 7 && figure.Segments[0] is BezierSegment && figure.Segments[1] is LineSegment && figure.Segments[6] is BezierSegment && !figure.Segments[0].IsSmoothJoin && path.Transform.Value.OffsetX == 3 && path.Transform.Value.OffsetY == 4;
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

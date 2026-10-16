using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var before = Capture(args[0]);
var after = Capture(args[1]);
var changed = before.Where(pair => !after.TryGetValue(pair.Key,out var hash) || hash != pair.Value).Select(pair => pair.Key).ToArray();
var added = after.Keys.Except(before.Keys).ToArray();
var beforeFields = Fields(args[0]);
var afterFields = Fields(args[1]);
var fieldsUnchanged = beforeFields.SequenceEqual(afterFields);
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Existing RPF bodies and initializers plus all field declaration tokens; no Microsoft source bodies", beforeEntries=before.Count, afterEntries=after.Count, changed, added, beforeFields=beforeFields.Length, afterFields=afterFields.Length, fieldsUnchanged, unchanged=changed.Length==0 && added.Length==0 && fieldsUnchanged },new JsonSerializerOptions { WriteIndented=true }));
return changed.Length==0 && added.Length==0 && fieldsUnchanged ? 0:1;
static string[] Fields(string path) => CSharpSyntaxTree.ParseText(File.ReadAllText(path),new CSharpParseOptions(LanguageVersion.Preview)).GetRoot().DescendantNodes().OfType<FieldDeclarationSyntax>().Select(field=>string.Join(" ",field.DescendantTokens().Select(token=>token.Text))).ToArray();
static Dictionary<string,string> Capture(string path)
{
    var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path),new CSharpParseOptions(LanguageVersion.Preview)).GetRoot();
    var result = new Dictionary<string,string>();
    foreach(var node in root.DescendantNodes())
    {
        var owner=string.Join(".",node.Ancestors().OfType<TypeDeclarationSyntax>().Reverse().Select(t=>t.Identifier.Text));
        var entry = node switch
        {
            MethodDeclarationSyntax m => ("method:"+m.Identifier.Text+m.ParameterList.ToString().Replace("?", ""),(SyntaxNode?)m.Body??m.ExpressionBody),
            ConstructorDeclarationSyntax c => ("ctor:"+c.Identifier.Text+c.ParameterList.ToString().Replace("?", ""),(SyntaxNode?)c.Body??c.ExpressionBody),
            ConstructorInitializerSyntax i => ("ctorinitializer:"+((ConstructorDeclarationSyntax)i.Parent!).Identifier.Text+((ConstructorDeclarationSyntax)i.Parent!).ParameterList.ToString().Replace("?", ""),(SyntaxNode?)i),
            PropertyDeclarationSyntax p when p.ExpressionBody is not null => ("property:"+p.Identifier.Text,(SyntaxNode?)p.ExpressionBody),
            AccessorDeclarationSyntax a => ("accessor:"+AccessorName(a)+":"+a.Keyword.Text,(SyntaxNode?)a.Body??a.ExpressionBody),
            VariableDeclaratorSyntax v when v.Initializer is not null && v.Parent?.Parent is FieldDeclarationSyntax => ("field:"+v.Identifier.Text,(SyntaxNode?)v.Initializer),
            PropertyDeclarationSyntax p when p.Initializer is not null => ("propertyinitializer:"+p.Identifier.Text,(SyntaxNode?)p.Initializer),
            _ => ((string?)null,(SyntaxNode?)null)
        };
        if(entry.Item1 is null || entry.Item2 is null)continue;
        var text=string.Join(" ",entry.Item2.DescendantTokens().Select(t=>t.Text));
        result.Add(owner+"::"+entry.Item1,Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))));
    }
    return result;
}
static string AccessorName(AccessorDeclarationSyntax accessor)=>accessor.Parent!.Parent switch
{
    PropertyDeclarationSyntax property=>property.Identifier.Text,
    EventDeclarationSyntax @event=>@event.Identifier.Text,
    _=>throw new InvalidOperationException("Unexpected accessor owner.")
};

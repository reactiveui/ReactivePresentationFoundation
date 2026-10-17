using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class SyntaxCheck
{
 internal static void Run(string root)
 {
  string[] sources=Directory.GetFiles(root,"*.cs",SearchOption.AllDirectories).Where(p=>!p.Contains("/obj/",StringComparison.Ordinal)&&!p.Contains("/bin/",StringComparison.Ordinal)&&!p.Contains("/Frozen/",StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
  var failures=new List<string>();
  foreach(string path in sources)
  {
   var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(path),new CSharpParseOptions(LanguageVersion.Preview),path);
   failures.AddRange(tree.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error).Select(d=>d.ToString()));
  }
  if(failures.Count>0)throw new InvalidOperationException(string.Join(Environment.NewLine,failures));
  Console.WriteLine($"Parsed {sources.Length} C# files without syntax errors. Syntax only: no binding, compilation or execution of Focused, Launcher, Coverage or product.");
 }
}

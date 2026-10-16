using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;
if(args[0]=="--clean"){foreach(string path in args.Skip(1)){var seen=new HashSet<string>();var lines=new List<string>();foreach(string line in File.ReadAllLines(path)){if(!line.TrimStart().StartsWith("///",StringComparison.Ordinal))seen.Clear();int pi=line.IndexOf("<param name=\"",StringComparison.Ordinal);if(pi>=0){string key=line[(pi+13)..];key=key[..key.IndexOf('"')];if(!seen.Add(key))continue;}lines.Add(line);}File.WriteAllText(path,string.Join("\n",lines)+"\n");}return;}
foreach (string path in args)
{
    string source=File.ReadAllText(path);
    var root=CSharpSyntaxTree.ParseText(source).GetRoot();
    root=new Rewrite().Visit(root);
    string output=root.NormalizeWhitespace("    ", "\n").ToFullString().Replace("cref = ","cref=").Replace("name = ","name=");
    var lines=output.Split("\n");var final=new List<string>();foreach(string line in lines){if(line.TrimStart().StartsWith("///",StringComparison.Ordinal)&&final.Count>0&&final[^1].Trim().Length>0&&!final[^1].TrimStart().StartsWith("///",StringComparison.Ordinal)&&final[^1].Trim()!="{")final.Add("");final.Add(line);}
    File.WriteAllText(path,string.Join("\n",final)+"\n");
}
sealed class Rewrite:CSharpSyntaxRewriter
{
    public override SyntaxNode VisitIfStatement(IfStatementSyntax n)
    {
        n=(IfStatementSyntax)base.VisitIfStatement(n);
        if(n.Statement is not BlockSyntax)n=n.WithStatement(Block(n.Statement));
        if(n.Else is not null&&n.Else.Statement is not BlockSyntax and not IfStatementSyntax)n=n.WithElse(n.Else.WithStatement(Block(n.Else.Statement)));
        return n;
    }
    public override SyntaxNode VisitForEachStatement(ForEachStatementSyntax n)
    { n=(ForEachStatementSyntax)base.VisitForEachStatement(n);return n.Statement is BlockSyntax?n:n.WithStatement(Block(n.Statement)); }
    public override SyntaxNode VisitClassDeclaration(ClassDeclarationSyntax n)
    {
        n=(ClassDeclarationSyntax)base.VisitClassDeclaration(n);
        List<MemberDeclarationSyntax> members=new();
        foreach(var m in n.Members)
        {
            if(m is FieldDeclarationSyntax f&&f.Declaration.Variables.Count>1)
                foreach(var v in f.Declaration.Variables)members.Add(f.WithDeclaration(f.Declaration.WithVariables(SingletonSeparatedList(v))).WithLeadingTrivia());
            else members.Add(m);
        }
        int Rank(MemberDeclarationSyntax m)=>m switch{FieldDeclarationSyntax=>0,ConstructorDeclarationSyntax=>1,PropertyDeclarationSyntax=>2,OperatorDeclarationSyntax=>3,MethodDeclarationSyntax method when method.Modifiers.Any(SyntaxKind.StaticKeyword)=>3,MethodDeclarationSyntax=>4,_=>5};
        return Doc(n.WithMembers(List(members.OrderBy(Rank).Select(Doc))));
    }
    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax n)
    {n=(StructDeclarationSyntax)base.VisitStructDeclaration(n);return Doc(n.WithMembers(List(n.Members.Select(Doc))));}
    MemberDeclarationSyntax Doc(MemberDeclarationSyntax m)
    {
        string name=m switch{BaseTypeDeclarationSyntax t=>t.Identifier.Text,ConstructorDeclarationSyntax c=>c.Identifier.Text,MethodDeclarationSyntax f=>f.Identifier.Text,PropertyDeclarationSyntax p=>p.Identifier.Text,FieldDeclarationSyntax f=>f.Declaration.Variables[0].Identifier.Text,OperatorDeclarationSyntax o=>"operator "+o.OperatorToken.Text,_=>"member"};
        string leading=m.GetLeadingTrivia().ToFullString();
        bool inherited=leading.Contains("<inheritdoc");
        if(!leading.Contains("///"))
        {
            string text=m switch{FieldDeclarationSyntax=>"Stores the "+name.TrimStart('_')+" state.",PropertyDeclarationSyntax=>"Gets the "+name+" value.",BaseTypeDeclarationSyntax=>"Provides "+name+" implementation support.",_=>"Performs the "+name+" lookup."};
            leading+="\n/// <summary>"+text+"</summary>\n";
        }
        if(m is ConstructorDeclarationSyntax ctor)
        {
            int start=leading.IndexOf("/// <summary>"),end=leading.IndexOf("</summary>",start);
            if(start>=0&&end>=0)leading=leading[..start]+"/// <summary>Initializes a new instance of the <see cref=\""+name+"\"/> class.</summary>"+leading[(end+10)..];
        }
        if(!inherited)
        {
            var parameters=m switch{BaseMethodDeclarationSyntax b=>b.ParameterList.Parameters,ClassDeclarationSyntax c when c.ParameterList is not null=>c.ParameterList.Parameters,_=>default};
            foreach(var p in parameters)
            {string pn=p.Identifier.Text;if(!leading.Contains("<param name=\""+pn+"\""))leading+="/// <param name=\""+pn+"\">The "+pn+" value.</param>\n";}
            if(m is MethodDeclarationSyntax method&&method.ReturnType.ToString()!="void"&&!leading.Contains("<returns>"))leading+="/// <returns>The lookup result.</returns>\n";
            if(m is OperatorDeclarationSyntax&&!leading.Contains("<returns>"))leading+="/// <returns>Whether the descriptors satisfy the comparison.</returns>\n";
        }
        return m.WithLeadingTrivia(ParseLeadingTrivia(leading));
    }
}

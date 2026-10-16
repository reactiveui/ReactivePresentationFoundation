using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Text.Json;
var before=Capture(Path.GetFullPath(args[0]));
var after=Capture(Path.GetFullPath(args[1]));
var changed=before.Where(p=>!after.TryGetValue(p.Key,out var value)||value!=p.Value).Select(p=>p.Key).ToArray();
var added=after.Keys.Except(before.Keys).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new {scope="RPF implementation IL only; Freezable and every nested type (all methods and constructors), symbolic metadata operands, locals and exception regions; no Microsoft method bodies",beforeEntries=before.Count,afterEntries=after.Count,changed,added,unchanged=changed.Length==0&&added.Length==0},new JsonSerializerOptions {WriteIndented=true}));
return changed.Length==0&&added.Length==0?0:1;
static Dictionary<string,string> Capture(string directory)
{
    var context=new RuntimeContext(directory);
    context.LoadFromAssemblyPath(Path.Combine(directory,"WindowsBase.dll"));
    var result=new Dictionary<string,string>();
    foreach(var type in Types(context.LoadFromAssemblyPath(Path.Combine(directory,"RPF.WindowsBase.dll")).GetType("System.Windows.Freezable",true)!))
    {
        const BindingFlags flags=BindingFlags.DeclaredOnly|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        foreach(var method in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags)))
        {
            var body=method.GetMethodBody();
            if(body is null)continue;
            var il=body.GetILAsByteArray()!;
            var entries=new List<string>{"init:"+body.InitLocals,"stack:"+body.MaxStackSize};
            entries.AddRange(body.LocalVariables.Select(l=>"local:"+l.LocalType+":"+l.IsPinned));
            entries.AddRange(body.ExceptionHandlingClauses.Select(e=>"exception:"+e.Flags+":"+e.TryOffset+":"+e.TryLength+":"+e.HandlerOffset+":"+e.HandlerLength+(e.Flags==ExceptionHandlingClauseOptions.Clause?":"+e.CatchType:e.Flags==ExceptionHandlingClauseOptions.Filter?":"+e.FilterOffset:"")));
            for(var offset=0;offset<il.Length;)
            {
                var code=il[offset++];
                var opcodeValue=code==0xfe?(ushort)(0xfe00|il[offset++]):code;
                var opcode=Ops.Values.First(o=>(ushort)o.Value==opcodeValue);
                var size=opcode.OperandType switch {OperandType.InlineNone=>0,OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar=>1,OperandType.InlineVar=>2,OperandType.InlineI8 or OperandType.InlineR=>8,OperandType.InlineSwitch=>4+4*BitConverter.ToInt32(il,offset),_=>4};
                var operand=opcode.OperandType switch
                {
                    OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineType or OperandType.InlineTok=>Identity(method.Module.ResolveMember(BitConverter.ToInt32(il,offset),type.GetGenericArguments(),method.IsGenericMethod?method.GetGenericArguments():null)!),
                    OperandType.InlineString=>"string:"+method.Module.ResolveString(BitConverter.ToInt32(il,offset)),
                    OperandType.InlineSig=>Convert.ToHexString(method.Module.ResolveSignature(BitConverter.ToInt32(il,offset))),
                    _=>Convert.ToHexString(il.AsSpan(offset,size))
                };
                entries.Add(opcode.Name+":"+operand);offset+=size;
            }
            result.Add(Identity(method),string.Join("\n",entries));
        }
    }
    return result;
}
static string Identity(MemberInfo member)=>member.DeclaringType?.FullName+"::"+member;
static IEnumerable<Type> Types(Type root)
{
    yield return root;
    foreach(var nested in root.GetNestedTypes(BindingFlags.Public|BindingFlags.NonPublic))
        foreach(var type in Types(nested))yield return type;
}
static class Ops
{
    public static readonly OpCode[] Values=typeof(OpCodes).GetFields(BindingFlags.Public|BindingFlags.Static).Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)!).ToArray();
}
internal sealed class RuntimeContext(string directory):AssemblyLoadContext("RPF-IL-only",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path=Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}

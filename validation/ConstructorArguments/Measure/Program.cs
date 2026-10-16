using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;
var count=100_000;
var supplied=new string('m',17);
var value=new ConstructorArgumentAttribute(supplied);
RunGetter(value,count);RunConstructor(supplied,count);RunPositive(count);
var start=GC.GetAllocatedBytesForCurrentThread();RunGetter(value,count);var getter=GC.GetAllocatedBytesForCurrentThread()-start;
start=GC.GetAllocatedBytesForCurrentThread();RunConstructor(supplied,count);var constructor=GC.GetAllocatedBytesForCurrentThread()-start;
start=GC.GetAllocatedBytesForCurrentThread();RunPositive(count);var positive=GC.GetAllocatedBytesForCurrentThread()-start;
var assembly=typeof(ConstructorArgumentAttribute).Assembly;
Console.WriteLine(JsonSerializer.Serialize(new{scope="Warmed managed allocation observations only; no CPU/native WPF comparison",count,getterBytes=getter,constructorBytes=constructor,constructorBytesPerInstance=(double)constructor/count,positiveBytes=positive,positiveBytesPerInstance=(double)positive/count,owner=assembly.Location,ownerSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))),context=AssemblyLoadContext.GetLoadContext(assembly)?.Name,passed=getter==0&&constructor>0&&positive>0},new JsonSerializerOptions{WriteIndented=true}));
return getter==0&&constructor>0&&positive>0?0:1;
[MethodImpl(MethodImplOptions.NoInlining)]static void RunGetter(ConstructorArgumentAttribute value,int count){for(var i=0;i<count;i++)Volatile.Write(ref Sink.Value,value.ArgumentName);}
[MethodImpl(MethodImplOptions.NoInlining)]static void RunConstructor(string name,int count){for(var i=0;i<count;i++)Volatile.Write(ref Sink.Value,new ConstructorArgumentAttribute(name));}
[MethodImpl(MethodImplOptions.NoInlining)]static void RunPositive(int count){for(var i=0;i<count;i++)Volatile.Write(ref Sink.Value,new object());}
internal static class Sink { internal static object? Value; }

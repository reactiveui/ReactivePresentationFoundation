using System;
using System.ComponentModel;
using System.Windows;
using System.Threading.Tasks;
public static class Program
{
    [STAThread]public static void Main()
    {
        var provider=TypeDescriptor.GetProvider(typeof(DependencyObject));var first=new DependencyObject();var table=provider.GetCache(first);
        Console.WriteLine($"mutable;{table?.GetType().FullName};{table?.Count};{ReferenceEquals(table,provider.GetCache(first))};{first.GetLocalValueEnumerator().Count}");
        Console.WriteLine($"distinct;{ReferenceEquals(table,provider.GetCache(new DependencyObject()))}");
        var cold=new Frozen();cold.Freeze();Console.WriteLine($"cold-frozen;{provider.GetCache(cold) is null}");
        var warm=new Frozen();var warmTable=provider.GetCache(warm);warm.Freeze();Console.WriteLine($"warm-frozen;{warmTable?.GetType().FullName};{ReferenceEquals(warmTable,provider.GetCache(warm))}");
        Console.WriteLine($"thread;{Task.Run(()=>ReferenceEquals(warmTable,provider.GetCache(warm))).GetAwaiter().GetResult()};{Task.Run(()=>provider.GetCache(cold) is null).GetAwaiter().GetResult()}");
        var source=new Frozen();var sourceTable=provider.GetCache(source);
        if(sourceTable is null){Console.WriteLine("clone;NO_CACHE");Console.WriteLine("clone-current;NO_CACHE");}
        else
        {
            sourceTable["sentinel"]="retained";var clone=source.Clone();var cloneTable=provider.GetCache(clone)!;var frozenClone=source.GetAsFrozen();Console.WriteLine($"clone;{ReferenceEquals(sourceTable,cloneTable)};{cloneTable.Count};{provider.GetCache(frozenClone) is null};{sourceTable["sentinel"]}");
            var current=source.CloneCurrentValue();var currentTable=provider.GetCache(current)!;Console.WriteLine($"clone-current;{ReferenceEquals(sourceTable,currentTable)};{currentTable.Count};{provider.GetCache(source.GetCurrentValueAsFrozen()) is null}");
        }
        if(table is null)Console.WriteLine("refresh;NO_CACHE");
        else{table["sentinel"]="retained";_=TypeDescriptor.GetProperties(first);TypeDescriptor.Refresh(first);Console.WriteLine($"refresh;{ReferenceEquals(table,provider.GetCache(first))};{provider.GetCache(first)!["sentinel"]}");}
        if(warmTable is null)Console.WriteLine("frozen-table-write;NO_CACHE");
        else{warmTable["after-freeze"]="mutable cache";Console.WriteLine($"frozen-table-write;{provider.GetCache(warm)!["after-freeze"]}");}
        var proxy=new object();TypeDescriptor.CreateAssociation(proxy,first);try{Console.WriteLine($"proxy-cache;{provider.GetCache(proxy) is null}");}finally{TypeDescriptor.RemoveAssociation(proxy,first);}
        foreach(var entry in new (string,object?)[]{("null",null),("foreign",new object()),("type",typeof(DependencyObject))}){try{Console.WriteLine($"{entry.Item1};{provider.GetCache(entry.Item2!) is null}");}catch(Exception e){Console.WriteLine($"{entry.Item1};ERROR:{e.GetType().Name}");}}
    }
}
public sealed class Frozen:Freezable { protected override Freezable CreateInstanceCore()=>new Frozen(); }

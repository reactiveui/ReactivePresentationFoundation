using System;using System.Windows.Controls;
static class Program
{
 [STAThread]static void Main(){Run("cold-large",c=>c.CopyTo(Array.Empty<object>(),99));Run("cold-null",c=>c.CopyTo(null!,0));Run("cold-rank",c=>c.CopyTo(new object[1,1],0));Run("cold-negative",c=>c.CopyTo(Array.Empty<object>(),-1));Run("warm-large",c=>{c.Add("a");c.Clear();c.CopyTo(Array.Empty<object>(),99);});Run("typed-incompatible",c=>{c.Add("a");c.CopyTo(new int[1],0);});Run("short",c=>{c.Add("a");c.CopyTo(Array.Empty<object>(),0);});Run("projection",c=>{c.Add("b");c.Add("a");c.Filter=x=>Equals(x,"a");var a=new object[2];c.CopyTo(a,1);Console.WriteLine($"copied:{a[0]??"null"}/{a[1]??"null"}");});}
 static void Run(string n,Action<ItemCollection> f){try{f(new ItemsControl().Items);Console.WriteLine(n+":ok");}catch(Exception e){Console.WriteLine(n+":"+e.GetType().Name+":"+e.Message.Replace("\r","\\r").Replace("\n","\\n"));}}
}

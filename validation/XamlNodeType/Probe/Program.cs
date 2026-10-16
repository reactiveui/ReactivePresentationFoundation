using System.Reflection;
using System.Runtime.Loader;
var context = new AssemblyLoadContext("selected-system-xaml", isCollectible: true);
var selected = context.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
if (selected.GetName().Name != "System.Xaml") throw new InvalidOperationException("Unexpected assembly.");
try { Console.WriteLine(caller.GetType("Calls", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)); }
catch (TargetInvocationException error) { throw error.InnerException!; }
context.Unload();

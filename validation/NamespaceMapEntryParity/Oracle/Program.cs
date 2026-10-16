using System.Reflection;
using System.Runtime.Loader;
var root = Path.GetFullPath(args[0]);
var loader = new AssemblyLoadContext("genuine", true);
loader.Resolving += (_, name) => File.Exists(Path.Combine(root, name.Name + ".dll")) ? loader.LoadFromAssemblyPath(Path.Combine(root, name.Name + ".dll")) : null;
var caller = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
try { Console.WriteLine(caller.GetType("Calls", true)!.GetMethod("Run")!.Invoke(null, null)); }
catch (Exception error) { Console.WriteLine(error); Environment.ExitCode = 1; }

using System.Reflection;
using System.Runtime.Loader;

AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[0]));
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
try
{
    caller.EntryPoint!.Invoke(null, new object[] { Array.Empty<string>() });
}
catch (TargetInvocationException error) when (error.InnerException is not null)
{
    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
}

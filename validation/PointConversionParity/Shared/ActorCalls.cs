using System.Reflection;
using System.Runtime.Loader;

public static class ActorCalls
{
    public static string Run(string directory, string caller)
    {
        var context = new ActorContext(Path.GetFullPath(directory));
        var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(caller));
        using var scope = context.EnterContextualReflection();
        return (string)assembly.GetType("PointCalls", true)!.GetMethod("Run")!.Invoke(null, null)!;
    }
    sealed class ActorContext(string directory) : AssemblyLoadContext("PointConversionParity", true)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            var candidate = Path.Combine(directory, name.Name + ".dll");
            return File.Exists(candidate) ? LoadFromAssemblyPath(candidate) : null;
        }
    }
}

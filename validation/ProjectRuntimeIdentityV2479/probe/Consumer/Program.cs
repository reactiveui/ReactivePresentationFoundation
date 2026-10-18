using System.Reflection;
using IdentityProbe;
Console.WriteLine(typeof(Marked).GetCustomAttribute<MarkerAttribute>()!.Value);
Console.WriteLine(typeof(MarkerAttribute).Assembly.FullName);
[Marker]
internal sealed class Marked;

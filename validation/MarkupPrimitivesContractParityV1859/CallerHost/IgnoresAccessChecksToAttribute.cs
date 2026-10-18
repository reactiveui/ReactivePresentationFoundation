namespace System.Runtime.CompilerServices;

// Test-only runtime emission mechanism, never included in a production assembly.
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class IgnoresAccessChecksToAttribute(string assemblyName) : Attribute
{
    public string AssemblyName { get; } = assemblyName;
}

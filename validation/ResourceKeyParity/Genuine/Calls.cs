using System.Reflection;
using System.Windows;

public static class Calls
{
    public static (bool Same, bool AssemblyWasRead, string? ProviderError) Observe()
    {
        var key = new PublicResourceKey();
        ResourceKey typed = key;
        var same = ReferenceEquals(typed.ProvideValue(null!), key);
        string? providerError = null;
        try { same &= ReferenceEquals(typed.ProvideValue(new ThrowingProvider()), key); }
        catch (Exception error) { providerError = error.GetType().FullName; }
        return (same, key.AssemblyWasRead, providerError);
    }

    public sealed class PublicResourceKey : ResourceKey
    {
        public bool AssemblyWasRead { get; private set; }
        public override Assembly Assembly { get { AssemblyWasRead = true; return typeof(PublicResourceKey).Assembly; } }
    }

    private sealed class ThrowingProvider : IServiceProvider
    {
        public object? GetService(Type serviceType) => throw new InvalidOperationException("provider touched");
    }
}

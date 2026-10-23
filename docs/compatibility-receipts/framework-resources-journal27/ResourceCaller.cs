#nullable enable
using System.Windows;
public static class ResourceCaller
{
    public static ResourceDictionary Replace(FrameworkElement owner, ResourceDictionary? resources)
    {
        owner.Resources = resources;
        _ = owner.ShouldSerializeResources();
        return owner.Resources!;
    }
}

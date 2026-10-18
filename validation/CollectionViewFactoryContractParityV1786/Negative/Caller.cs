using System.ComponentModel;
public static class UnsupportedOverload
{
    public static ICollectionView Invoke(ICollectionViewFactory factory) => factory.CreateView(0);
}

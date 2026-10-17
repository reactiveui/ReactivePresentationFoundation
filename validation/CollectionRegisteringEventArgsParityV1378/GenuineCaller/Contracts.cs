using System.Collections;
using System.Windows.Data;

public static class CollectionRegisteringReferenceCaller
{
    public static void Verify(CollectionRegisteringEventArgs args, IEnumerable? collection, object? parent)
    {
        EventArgs baseArgs = args;
        if (!ReferenceEquals(baseArgs, args) || !ReferenceEquals(args.Collection, collection) || !ReferenceEquals(args.Parent, parent))
            throw new InvalidOperationException("Public collection registration getters lost identity.");
    }
}

using System;
using System.ComponentModel;

// Consumer-owned implementation: exercises the interface and factory dispatch.
// No collection view implementation or product view manager is supplied here.
public static class CollectionViewFactoryContractCalls
{
    public static int Observe()
    {
        var implementation = new NullReturningConsumer();
        ICollectionViewFactory factory = implementation;
        ICollectionView view = factory.CreateView();
        Func<ICollectionView> bound = factory.CreateView;
        ICollectionView second = bound();
        return view is null && second is null && implementation.Calls == 2 ? 31 : 0;
    }

    private sealed class NullReturningConsumer : ICollectionViewFactory
    {
        public int Calls { get; private set; }

        // Canonical legacy-oblivious return accepts null without asserting nullable
        // annotations on the public factory interface. This is consumer behavior.
        public ICollectionView CreateView()
        {
            Calls++;
            return null!;
        }
    }
}

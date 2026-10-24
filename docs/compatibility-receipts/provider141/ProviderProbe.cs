using System.Collections;
using System.Windows.Data;
using System.Windows.Threading;

internal static class Program
{
    private static int Main()
    {
        var provider = new ProbeProvider();
        var source = new CollectionViewSource { Source = provider };
        if (provider.Queries != 1 || source.View?.SourceCollection != provider.Data)
        {
            return 1;
        }

        var replacement = new ArrayList { "replacement" };
        provider.Publish(replacement);
        if (!ReferenceEquals(source.View?.SourceCollection, replacement))
        {
            return 2;
        }

        var detached = new ArrayList { "detached" };
        source.Source = detached;
        provider.Publish(new ArrayList { "ignored" });
        if (!ReferenceEquals(source.View?.SourceCollection, detached))
        {
            return 3;
        }

        source.Source = null;
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        Console.WriteLine("Provider initial query, publication, view replacement and detachment passed.");
        return 0;
    }

    private sealed class ProbeProvider : DataSourceProvider
    {
        internal int Queries { get; private set; }
        internal void Publish(object value) => OnQueryFinished(value);
        protected override void BeginQuery()
        {
            Queries++;
            OnQueryFinished(new ArrayList { "initial" });
        }
    }
}

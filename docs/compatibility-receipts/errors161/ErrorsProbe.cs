using System.Collections;
using System.ComponentModel;
using System.Windows.Threading;

internal static class Program
{
    private static int Main()
    {
        var source = new Source();
        var calls = 0;
        EventHandler<DataErrorsChangedEventArgs> handler = (_, _) => Interlocked.Increment(ref calls);
        ErrorsChangedEventManager.AddHandler(source, handler);
        source.Raise();
        var worker = new Thread(source.Raise);
        worker.Start();
        worker.Join();
        ErrorsChangedEventManager.RemoveHandler(source, handler);
        source.Raise();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
        if (calls != 2 || source.Attached != 0)
        {
            return 1;
        }

        Console.WriteLine("Error notification delivery, captured worker table and detachment passed.");
        return 0;
    }

    private sealed class Source : INotifyDataErrorInfo
    {
        private EventHandler<DataErrorsChangedEventArgs>? _errorsChanged;
        public bool HasErrors => false;
        internal int Attached { get; private set; }
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged
        {
            add { Attached++; _errorsChanged += value; }
            remove { Attached--; _errorsChanged -= value; }
        }

        public IEnumerable GetErrors(string? propertyName) => Array.Empty<string>();
        internal void Raise() => _errorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(null));
    }
}

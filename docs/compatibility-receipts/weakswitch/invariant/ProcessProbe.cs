using System.Windows;
using System.Windows.Threading;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length != 1) return 64;
        return Probe.Run(args[0]);
    }

    private sealed class Probe : WeakEventManager
    {
        internal static int Run(string mode)
        {
            if (mode == "typed") return TypedSmoke();
            var listener = new DecliningListener();
            var list = new ListenerList();
            if (mode == "declined")
            {
                list.Add(listener);
                _ = list.DeliverEvent(null, EventArgs.Empty, typeof(Probe));
            }
            else if (mode == "in-use")
            {
                _ = list.BeginUse();
                list.Add(listener);
            }
            else return 65;
            GC.KeepAlive(listener);
            return 70;
        }

        protected override ListenerList NewListenerList() => new ListenerList<EventArgs>();

        protected override void StartListening(object source) => ((SmokeSource)source).Raised += OnRaised;

        protected override void StopListening(object source) => ((SmokeSource)source).Raised -= OnRaised;

        private static int TypedSmoke()
        {
            var manager = new Probe();
            var source = new SmokeSource();
            var target = new Counter();
            EventHandler<EventArgs> handler = target.Receive;
            manager.ProtectedAddHandler(source, handler);
            source.Raise();
            var worker = new Thread(source.Raise);
            worker.Start();
            if (!worker.Join(TimeSpan.FromSeconds(5))) return 71;
            manager.ProtectedRemoveHandler(source, handler);
            source.Raise();
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            if (target.Calls != 2) return 72;
            Console.WriteLine("Typed weak handler delivery, captured worker table, removal and shutdown passed.");
            GC.KeepAlive(target);
            return 0;
        }

        private void OnRaised(object sender, EventArgs args) => DeliverEvent(sender, args);
    }

    private sealed class SmokeSource
    {
        public event EventHandler Raised;

        public void Raise() => Raised?.Invoke(this, EventArgs.Empty);
    }

    private sealed class Counter
    {
        public int Calls { get; private set; }

        public void Receive(object sender, EventArgs args) => Calls++;
    }

    private sealed class DecliningListener : IWeakEventListener
    {
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => false;
    }
}

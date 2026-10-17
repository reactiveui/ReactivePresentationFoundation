using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

// This consumer is compiled exclusively against Microsoft.WindowsDesktop.App.Ref 10.0.13.
public static class Caller
{
    public sealed class Provider : DataSourceProvider
    {
        public int Queries;
        public int Begins;
        public int Ends;
        public int Completions;
        public bool Deferred => IsRefreshDeferred;
        public Dispatcher Owner { get => Dispatcher; set => Dispatcher = value; }
        public Action? Query;
        public void Publish(object? value) => OnQueryFinished(value!);
        public void Publish(object? value, Exception? error, DispatcherOperationCallback? completion = null, object? argument = null) => OnQueryFinished(value!, error!, completion!, argument!);
        public void Notify(PropertyChangedEventArgs args) => OnPropertyChanged(args);
        public void AddProtected(PropertyChangedEventHandler handler) => PropertyChanged += handler;
        public void RemoveProtected(PropertyChangedEventHandler handler) => PropertyChanged -= handler;
        protected override void BeginQuery() { base.BeginQuery(); Queries++; Query?.Invoke(); }
        protected override void BeginInit() { Begins++; base.BeginInit(); }
        protected override void EndInit() { Ends++; base.EndInit(); }
        protected override void OnQueryFinished(object newData, Exception error, DispatcherOperationCallback completionWork, object callbackArguments)
        {
            Completions++;
            base.OnQueryFinished(newData, error, completionWork, callbackArguments);
        }
    }

    public sealed class EmptyProvider : DataSourceProvider { }

    public sealed class EventProvider : DataSourceProvider
    {
        public int Adds;
        public int Removes;
        protected override event PropertyChangedEventHandler PropertyChanged
        {
            add { Adds++; base.PropertyChanged += value; }
            remove { Removes++; base.PropertyChanged -= value; }
        }
        public override IDisposable DeferRefresh() => base.DeferRefresh();
    }

    public static void Initialize(DataSourceProvider provider) => ((ISupportInitialize)provider).BeginInit();
    public static void EndInitialize(DataSourceProvider provider) => ((ISupportInitialize)provider).EndInit();
    public static void Subscribe(DataSourceProvider provider, PropertyChangedEventHandler handler) => ((INotifyPropertyChanged)provider).PropertyChanged += handler;
    public static void Unsubscribe(DataSourceProvider provider, PropertyChangedEventHandler handler) => ((INotifyPropertyChanged)provider).PropertyChanged -= handler;
}

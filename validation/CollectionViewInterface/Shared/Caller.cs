using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;

// SOURCE PROPOSAL ONLY: not compiled or executed in this admission epoch.
// This fixture owns its behavior. It tests an interface/forwarder, not an RPF view engine.
public static class CollectionViewContractCalls
{
    public static int Control()
    {
        var change = new CurrentChangingEventArgs(isCancelable: true);
        change.Cancel = true;
        var sorts = new SortDescriptionCollection { new("Name", ListSortDirection.Ascending) };
        return change.Cancel && sorts.Count == 1 && sorts[0].IsSealed ? 31 : 0;
    }

    public static int Prerequisite()
    {
        GroupDescription group = new IdentityGroup();
        group.GroupNames.Add("named");
        return group.GroupNames.Count == 1 && ReferenceEquals(group.GroupNameFromItem(group, 0, CultureInfo.InvariantCulture), group) ? 31 : 0;
    }

    public static int Properties()
    {
        var implementation = new SuppliedView();
        ICollectionView view = implementation;
        Predicate<object> filter = static item => item is string;
        var culture = CultureInfo.InvariantCulture;
        view.Culture = culture;
        view.Filter = filter;
        view.SortDescriptions.Add(new("Name", ListSortDirection.Ascending));
        view.GroupDescriptions.Add(new IdentityGroup());
        var enumerator = ((IEnumerable)view).GetEnumerator();
        return ReferenceEquals(view.Culture, culture) && ReferenceEquals(view.Filter, filter) &&
            ReferenceEquals(view.SourceCollection, implementation.Source) &&
            view.CanFilter && view.CanSort && view.CanGroup && !view.IsEmpty &&
            view.SortDescriptions.Count == 1 && view.GroupDescriptions.Count == 1 &&
            view.Groups.Count == 1 && ReferenceEquals(view.Groups[0], implementation.Source[0]) &&
            ReferenceEquals(view.CurrentItem, implementation.Source[0]) && view.CurrentPosition == 0 &&
            !view.IsCurrentAfterLast && !view.IsCurrentBeforeFirst &&
            enumerator.MoveNext() && ReferenceEquals(enumerator.Current, implementation.Source[0]) ? 31 : 0;
    }

    public static int MethodsAndEvents()
    {
        var implementation = new SuppliedView();
        ICollectionView view = implementation;
        var changed = 0;
        var changing = 0;
        var collection = 0;
        EventHandler onChanged = (_, _) => changed++;
        CurrentChangingEventHandler onChanging = (_, _) => changing++;
        NotifyCollectionChangedEventHandler onCollection = (_, _) => collection++;
        view.CurrentChanged += onChanged;
        view.CurrentChanging += onChanging;
        ((INotifyCollectionChanged)view).CollectionChanged += onCollection;
        var methods = view.Contains(item: implementation.Source[0]) &&
            view.MoveCurrentTo(item: implementation.Source[0]) && view.MoveCurrentToFirst() &&
            view.MoveCurrentToLast() && view.MoveCurrentToNext() && view.MoveCurrentToPrevious() &&
            view.MoveCurrentToPosition(position: 0);
        var token = view.DeferRefresh();
        view.Refresh();
        token.Dispose();
        implementation.Publish();
        view.CurrentChanged -= onChanged;
        view.CurrentChanging -= onChanging;
        ((INotifyCollectionChanged)view).CollectionChanged -= onCollection;
        implementation.Publish();
        return methods && implementation.Calls == 511 && implementation.Disposals == 1 &&
            changed == 1 && changing == 1 && collection == 1 ? 31 : 0;
    }

    public static int NullableCalls()
    {
        ICollectionView view = new SuppliedView();
        ForwardNullable(view, null, null, null);
        object current = ReturnCurrent(view);
        IEnumerable source = ReturnSource(view);
        ObservableCollection<GroupDescription> groups = ReturnDescriptions(view);
        ReadOnlyObservableCollection<object> roots = ReturnGroups(view);
        Predicate<object> filter = ReturnFilter(view);
        CultureInfo culture = ReturnCulture(view);
        return current is null && source is not null && groups is not null && roots is not null &&
            filter is null && culture is null ? 31 : 0;
    }

    private static void ForwardNullable(ICollectionView view, object? item, Predicate<object>? filter, CultureInfo? culture)
    {
        view.Filter = filter;
        view.Culture = culture;
        _ = view.Contains(item);
        _ = view.MoveCurrentTo(item);
    }

    private static object ReturnCurrent(ICollectionView view) => view.CurrentItem;
    private static IEnumerable ReturnSource(ICollectionView view) => view.SourceCollection;
    private static ObservableCollection<GroupDescription> ReturnDescriptions(ICollectionView view) => view.GroupDescriptions;
    private static ReadOnlyObservableCollection<object> ReturnGroups(ICollectionView view) => view.Groups;
    private static Predicate<object> ReturnFilter(ICollectionView view) => view.Filter;
    private static CultureInfo ReturnCulture(ICollectionView view) => view.Culture;

#nullable disable annotations
    private sealed class IdentityGroup : GroupDescription
    {
        public override object GroupNameFromItem(object item, int level, CultureInfo culture) => item;
    }

    // Explicit routes ensure every canonical declaration must be implementable by ordinary source.
    // Method return values and events below are fixture-owned; they certify no sorting/currency engine.
    private sealed class SuppliedView : ICollectionView
    {
        private EventHandler _currentChanged;
        private CurrentChangingEventHandler _currentChanging;
        private NotifyCollectionChangedEventHandler _collectionChanged;
        private CultureInfo _culture = CultureInfo.InvariantCulture;
        private Predicate<object> _filter;
        private object _current;
        private readonly SortDescriptionCollection _sorts = new();
        private readonly ObservableCollection<GroupDescription> _descriptions = new();
        private readonly ReadOnlyObservableCollection<object> _groups;

        internal SuppliedView()
        {
            Source = new object[] { new object() };
            _current = Source[0];
            _groups = new(new ObservableCollection<object>(Source));
        }

        internal object[] Source { get; }
        internal int Calls { get; private set; }
        internal int Disposals { get; private set; }
        CultureInfo ICollectionView.Culture { get => _culture; set => _culture = value; }
        IEnumerable ICollectionView.SourceCollection => Source;
        Predicate<object> ICollectionView.Filter { get => _filter; set => _filter = value; }
        bool ICollectionView.CanFilter => true;
        SortDescriptionCollection ICollectionView.SortDescriptions => _sorts;
        bool ICollectionView.CanSort => true;
        bool ICollectionView.CanGroup => true;
        ObservableCollection<GroupDescription> ICollectionView.GroupDescriptions => _descriptions;
        ReadOnlyObservableCollection<object> ICollectionView.Groups => _groups;
        bool ICollectionView.IsEmpty => false;
        object ICollectionView.CurrentItem => _current;
        int ICollectionView.CurrentPosition => 0;
        bool ICollectionView.IsCurrentAfterLast => false;
        bool ICollectionView.IsCurrentBeforeFirst => false;
        event EventHandler ICollectionView.CurrentChanged { add => _currentChanged += value; remove => _currentChanged -= value; }
        event CurrentChangingEventHandler ICollectionView.CurrentChanging { add => _currentChanging += value; remove => _currentChanging -= value; }
        event NotifyCollectionChangedEventHandler INotifyCollectionChanged.CollectionChanged { add => _collectionChanged += value; remove => _collectionChanged -= value; }
        IEnumerator IEnumerable.GetEnumerator() => Source.GetEnumerator();
        bool ICollectionView.Contains(object item) { Calls |= 1; return ReferenceEquals(item, Source[0]); }
        bool ICollectionView.MoveCurrentTo(object item) { Calls |= 2; _current = item; return true; }
        bool ICollectionView.MoveCurrentToFirst() { Calls |= 4; return true; }
        bool ICollectionView.MoveCurrentToLast() { Calls |= 8; return true; }
        bool ICollectionView.MoveCurrentToNext() { Calls |= 16; return true; }
        bool ICollectionView.MoveCurrentToPrevious() { Calls |= 32; return true; }
        bool ICollectionView.MoveCurrentToPosition(int position) { Calls |= 64; return position == 0; }
        IDisposable ICollectionView.DeferRefresh() { Calls |= 128; return new DeferToken(this); }
        void ICollectionView.Refresh() => Calls |= 256;

        internal void Publish()
        {
            _currentChanging?.Invoke(this, new CurrentChangingEventArgs(true));
            _currentChanged?.Invoke(this, EventArgs.Empty);
            _collectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        private sealed class DeferToken : IDisposable
        {
            private SuppliedView _owner;
            internal DeferToken(SuppliedView owner) => _owner = owner;
            public void Dispose()
            {
                var owner = _owner;
                _owner = null;
                if (owner is not null)
                {
                    owner.Disposals++;
                }
            }
        }
    }
#nullable restore annotations
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RPF.WindowsBase.Tests;

/// <summary>Supplies caller-owned implementations for interface dispatch checks.</summary>
public sealed partial class CollectionViewInterfaceTests
{
    /// <summary>The named position used to distinguish the actual supplied argument.</summary>
    private const int NamedPosition = 7;

    /// <summary>The complete set of nine method dispatch bits.</summary>
    private const int AllMethods = 511;

    /// <summary>The Contains dispatch bit.</summary>
    private const int ContainsCall = 1;

    /// <summary>The MoveCurrentTo dispatch bit.</summary>
    private const int MoveCall = 2;

    /// <summary>The MoveCurrentToFirst dispatch bit.</summary>
    private const int FirstCall = 4;

    /// <summary>The MoveCurrentToLast dispatch bit.</summary>
    private const int LastCall = 8;

    /// <summary>The MoveCurrentToNext dispatch bit.</summary>
    private const int NextCall = 16;

    /// <summary>The MoveCurrentToPrevious dispatch bit.</summary>
    private const int PreviousCall = 32;

    /// <summary>The MoveCurrentToPosition dispatch bit.</summary>
    private const int PositionCall = 64;

    /// <summary>The DeferRefresh dispatch bit.</summary>
    private const int DeferCall = 128;

    /// <summary>The Refresh dispatch bit.</summary>
    private const int RefreshCall = 256;

    /// <summary>Supplies the required grouping-description signature dependency.</summary>
    private sealed class IdentityGroup : GroupDescription
    {
        /// <inheritdoc />
        public override object? GroupNameFromItem(object? item, int level, CultureInfo? culture) => item;
    }

    /// <summary>Owns a finite test contract, with no sorting/filter/currency engine claim.</summary>
    [SuppressMessage("Usage", "SST2315", Justification = "The supplied disposable owns no resources and records only the caller's explicit disposal of the exact returned object.")]
    private sealed class SuppliedView : ICollectionView
    {
        /// <summary>Stores the current-item event clients.</summary>
        private EventHandler? _changed;

        /// <summary>Stores the impending current-item event clients.</summary>
        private CurrentChangingEventHandler? _changing;

        /// <summary>Stores inherited collection event clients.</summary>
        private NotifyCollectionChangedEventHandler? _collection;

        /// <summary>Initializes a new instance of the <see cref="SuppliedView"/> class.</summary>
        internal SuppliedView()
        {
            Source = [new object()];
            Current = Source[0];
            Groups = new(new ObservableCollection<object>(Source));
        }

        /// <summary>Gets the source payloads.</summary>
        internal object[] Source { get; }

        /// <summary>Gets the actual returned disposable.</summary>
        internal SuppliedToken Token { get; } = new();

        /// <summary>Gets the observed method bit set.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the captured object argument.</summary>
        internal object? Item { get; private set; }

        /// <summary>Gets the captured position argument.</summary>
        internal int Position { get; private set; }

        /// <summary>Gets or sets the application-owned culture.</summary>
        private CultureInfo? Culture { get; set; } = CultureInfo.InvariantCulture;

        /// <summary>Gets or sets the application-owned filter.</summary>
        private Predicate<object>? Filter { get; set; }

        /// <summary>Gets or sets the application-owned current item.</summary>
        private object? Current { get; set; }

        /// <summary>Gets the caller-owned sort collection.</summary>
        private SortDescriptionCollection Sorts { get; } = new();

        /// <summary>Gets the caller-owned group descriptions.</summary>
        private ObservableCollection<GroupDescription> Descriptions { get; } = new();

        /// <summary>Gets the caller-owned group payloads.</summary>
        private ReadOnlyObservableCollection<object> Groups { get; }

        CultureInfo? ICollectionView.Culture { get => Culture; set => Culture = value; }

        IEnumerable ICollectionView.SourceCollection => Source;

        Predicate<object>? ICollectionView.Filter { get => Filter; set => Filter = value; }

        bool ICollectionView.CanFilter => true;

        SortDescriptionCollection ICollectionView.SortDescriptions => Sorts;

        bool ICollectionView.CanSort => true;

        bool ICollectionView.CanGroup => true;

        ObservableCollection<GroupDescription> ICollectionView.GroupDescriptions => Descriptions;

        ReadOnlyObservableCollection<object> ICollectionView.Groups => Groups;

        bool ICollectionView.IsEmpty => false;

        object? ICollectionView.CurrentItem => Current;

        int ICollectionView.CurrentPosition => 0;

        bool ICollectionView.IsCurrentAfterLast => false;

        bool ICollectionView.IsCurrentBeforeFirst => false;

        event EventHandler? ICollectionView.CurrentChanged { add => _changed += value; remove => _changed -= value; }

        event CurrentChangingEventHandler? ICollectionView.CurrentChanging { add => _changing += value; remove => _changing -= value; }

        event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged { add => _collection += value; remove => _collection -= value; }

        IEnumerator IEnumerable.GetEnumerator() => Source.GetEnumerator();

        bool ICollectionView.Contains(object? item)
        {
            Calls |= ContainsCall;
            Item = item;
            return true;
        }

        bool ICollectionView.MoveCurrentTo(object? item)
        {
            Calls |= MoveCall;
            Current = item;
            return true;
        }

        bool ICollectionView.MoveCurrentToFirst()
        {
            Calls |= FirstCall;
            return true;
        }

        bool ICollectionView.MoveCurrentToLast()
        {
            Calls |= LastCall;
            return true;
        }

        bool ICollectionView.MoveCurrentToNext()
        {
            Calls |= NextCall;
            return true;
        }

        bool ICollectionView.MoveCurrentToPrevious()
        {
            Calls |= PreviousCall;
            return true;
        }

        bool ICollectionView.MoveCurrentToPosition(int position)
        {
            Calls |= PositionCall;
            Position = position;
            return true;
        }

        IDisposable ICollectionView.DeferRefresh()
        {
            Calls |= DeferCall;
            return Token;
        }

        void ICollectionView.Refresh() => Calls |= RefreshCall;

        /// <summary>Publishes exact caller-supplied arguments in a finite sequence.</summary>
        /// <param name="changing">The impending-current arguments.</param>
        /// <param name="changed">The current-item arguments.</param>
        /// <param name="collection">The collection arguments.</param>
        internal void Publish(CurrentChangingEventArgs changing, EventArgs changed, NotifyCollectionChangedEventArgs collection)
        {
            _changing?.Invoke(this, changing);
            _changed?.Invoke(this, changed);
            _collection?.Invoke(this, collection);
        }
    }

    /// <summary>Distinguishes the actual event argument from EventArgs.Empty or a replacement object.</summary>
    private sealed class SentEventArgs : EventArgs;

    /// <summary>Records disposal through an implementation-supplied contract.</summary>
    private sealed class SuppliedToken : IDisposable
    {
        /// <summary>Gets the number of explicit disposal calls.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Disposals++;
    }
}

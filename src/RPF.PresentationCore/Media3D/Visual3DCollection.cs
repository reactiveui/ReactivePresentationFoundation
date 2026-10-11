// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Media3D;

/// <summary>Owns three-dimensional visual nodes and enforces single-parent, cycle-free attachment.</summary>
public sealed class Visual3DCollection : IList<Visual3D>, System.Collections.IList
{
    /// <summary>Stores the owner value.</summary>
    private readonly DependencyObject _owner;

    /// <summary>Stores the items value.</summary>
    private readonly List<Visual3D> _items = [];

    /// <summary>Stores the version value.</summary>
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="Visual3DCollection"/> class.</summary>
    /// <param name="owner">The owner value.</param>
    internal Visual3DCollection(DependencyObject owner) => _owner = owner;

    /// <summary>Gets the number of owned visuals.</summary>
    public int Count
    {
        get
        {
            _owner.VerifyAccess();
            return _items.Count;
        }
    }

    /// <summary>Gets or replaces an owned child visual.</summary>
    public Visual3D this[int index]
    {
        get
        {
            _owner.VerifyAccess();
            return _items[index];
        }

        set
        {
            _owner.VerifyAccess();
            var previous = _items[index];
            if (ReferenceEquals(previous, value))
            {
                return;
            }

            Visual3D.ValidateChild(_owner, value);
            _items[index] = value;
            _version++;
            var previousParent = previous.CommitParent(null);
            var valueParent = value.CommitParent(_owner);
            SceneCallbacks.Run(() => previous.NotifyParentChanged(previousParent), () => value.NotifyParentChanged(valueParent), () => Notify(value, previous));
        }
    }

    /// <summary>Gets whether generic child edits are disabled.</summary>
    bool ICollection<Visual3D>.IsReadOnly => false;

    /// <summary>Gets whether untyped child edits are disabled.</summary>
    bool System.Collections.IList.IsReadOnly => false;

    /// <summary>Gets whether the owned child count is fixed.</summary>
    bool System.Collections.IList.IsFixedSize => false;

    /// <summary>Gets whether collection access is synchronized.</summary>
    bool System.Collections.ICollection.IsSynchronized => false;

    /// <summary>Gets the collection synchronization owner.</summary>
    object System.Collections.ICollection.SyncRoot => _owner;

    /// <summary>Gets or replaces the untyped owned child.</summary>
    object? System.Collections.IList.this[int index]
    {
        get => this[index];
        set => this[index] = Cast(value);
    }

    /// <summary>Adds an unparented child visual.</summary>
    /// <param name="value">The value to inspect.</param>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public void Add(Visual3D value) => Insert(Count, value);

    /// <summary>Detaches every owned visual.</summary>
    public void Clear()
    {
        _owner.VerifyAccess();
        var detached = _items.ToArray();
        _items.Clear();
        _version++;
        foreach (var visual in detached)
        {
            _ = visual.CommitParent(null);
        }

        var callbacks = new List<Action>();
        foreach (var visual in detached)
        {
            callbacks.Add(() => visual.NotifyParentChanged(_owner));
            callbacks.Add(() => Notify(null, visual));
        }

        SceneCallbacks.Run(callbacks.ToArray());
    }

    /// <summary>Checks whether the child is owned by this collection.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public bool Contains(Visual3D value)
    {
        _owner.VerifyAccess();
        return _items.Contains(value);
    }

    /// <summary>Copies the child identities into an array.</summary>
    /// <param name="array">The array value.</param>
    /// <param name="index">The index value.</param>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public void CopyTo(Visual3D[] array, int index)
    {
        _owner.VerifyAccess();
        _items.CopyTo(array, index);
    }

    /// <summary>Enumerates the owned children.</summary>
    /// <returns>The computed value.</returns>
    public Enumerator GetEnumerator()
    {
        _owner.VerifyAccess();
        return new(this);
    }

    /// <summary>Returns the child's index, or minus one.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public int IndexOf(Visual3D value)
    {
        _owner.VerifyAccess();
        return _items.IndexOf(value);
    }

    /// <summary>Inserts an unparented child visual.</summary>
    /// <param name="index">The index value.</param>
    /// <param name="value">The value to inspect.</param>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public void Insert(int index, Visual3D value)
    {
        _owner.VerifyAccess();
        if ((uint)index > (uint)_items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        Visual3D.ValidateChild(_owner, value);
        _items.Insert(index, value);
        _version++;
        var previous = value.CommitParent(_owner);
        SceneCallbacks.Run(() => value.NotifyParentChanged(previous), () => Notify(value, null));
    }

    /// <summary>Removes a child visual.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    [SuppressMessage(
        "StyleSharp",
        "SST1318",
        Justification = "Public WPF reference XML preserves these parameter names, including value and CopyTo index.")]
    public bool Remove(Visual3D value)
    {
        _owner.VerifyAccess();
        var index = _items.IndexOf(value);
        if (index < 0)
        {
            return false;
        }

        RemoveAt(index);
        return true;
    }

    /// <summary>Removes the child at the supplied index.</summary>
    /// <param name="index">The index value.</param>
    public void RemoveAt(int index)
    {
        _owner.VerifyAccess();
        var value = _items[index];
        _items.RemoveAt(index);
        _version++;
        var previous = value.CommitParent(null);
        SceneCallbacks.Run(() => value.NotifyParentChanged(previous), () => Notify(null, value));
    }

    /// <summary>Stores the Cast value.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    private static Visual3D Cast(object? value) => value as Visual3D ?? throw new ArgumentException("The collection accepts Visual3D children.", nameof(value));

    /// <summary>Stores the Notify value.</summary>
    /// <param name="added">The added value.</param>
    /// <param name="removed">The removed value.</param>
    private void Notify(Visual3D? added, Visual3D? removed)
    {
        if (removed is not null)
        {
            SceneTree.Viewport(_owner)?.SceneSource.ForgetVisual(removed, true);
        }

        if (_owner is Visual3D visual)
        {
            SceneCallbacks.Run(() => visual.OnVisualChildrenChanged(added, removed), visual.InvalidateScene);
        }
        else if (_owner is Viewport3DVisual viewport)
        {
            viewport.InvalidateScene();
        }
    }

    /// <summary>Stores the Add value.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    int System.Collections.IList.Add(object? value)
    {
        Add(Cast(value));
        return Count - 1;
    }

    /// <summary>Stores the Contains value.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    bool System.Collections.IList.Contains(object? value)
    {
        _owner.VerifyAccess();
        return value is Visual3D visual && Contains(visual);
    }

    /// <summary>Stores the CopyTo value.</summary>
    /// <param name="array">The array value.</param>
    /// <param name="index">The index value.</param>
    void System.Collections.ICollection.CopyTo(Array array, int index)
    {
        _owner.VerifyAccess();
        ((System.Collections.ICollection)_items).CopyTo(array, index);
    }

    /// <summary>Stores the GetEnumerator value.</summary>
    /// <returns>The computed value.</returns>
    IEnumerator<Visual3D> IEnumerable<Visual3D>.GetEnumerator() => GetEnumerator();

    /// <summary>Stores the GetEnumerator value.</summary>
    /// <returns>The computed value.</returns>
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => ((IEnumerable<Visual3D>)this).GetEnumerator();

    /// <summary>Stores the IndexOf value.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    int System.Collections.IList.IndexOf(object? value)
    {
        _owner.VerifyAccess();
        return value is Visual3D visual ? IndexOf(visual) : -1;
    }

    /// <summary>Stores the Insert value.</summary>
    /// <param name="index">The index value.</param>
    /// <param name="value">The value to inspect.</param>
    void System.Collections.IList.Insert(int index, object? value) => Insert(index, Cast(value));

    /// <summary>Stores the Remove value.</summary>
    /// <param name="value">The value to inspect.</param>
    void System.Collections.IList.Remove(object? value)
    {
        _owner.VerifyAccess();
        if (value is not Visual3D visual)
        {
            return;
        }

        _ = Remove(visual);
    }

    /// <summary>Enumerates children and rejects modifications during traversal.</summary>
    [SuppressMessage(
        "PerformanceSharp",
        "PSH1005",
        Justification = "Verified WPF Visual3DCollection.Enumerator metadata declares no equality interface, methods, or operators.")]
    public struct Enumerator : IEnumerator<Visual3D>
    {
        /// <summary>Stores the collection being enumerated.</summary>
        private readonly Visual3DCollection _owner;

        /// <summary>Stores the collection version observed at creation.</summary>
        private readonly int _version;

        /// <summary>Stores the current item index.</summary>
        private int _index;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="owner">The collection being enumerated.</param>
        internal Enumerator(Visual3DCollection owner)
        {
            _owner = owner;
            _version = owner._version;
            _index = -1;
        }

        /// <summary>Gets the current child after validating access and version.</summary>
        public readonly Visual3D Current
        {
            get
            {
                Check();
                if ((uint)_index >= (uint)_owner._items.Count)
                {
                    throw new InvalidOperationException("There is no current child.");
                }

                return _owner._items[_index];
            }
        }

        /// <summary>Gets the current child for untyped consumers.</summary>
        readonly object System.Collections.IEnumerator.Current => Current;

        /// <summary>Moves to the next child.</summary>
        /// <returns>Whether another child is available.</returns>
        public bool MoveNext()
        {
            Check();
            if (_index < _owner._items.Count)
            {
                _index++;
            }

            return _index < _owner._items.Count;
        }

        /// <summary>Moves before the first child.</summary>
        public void Reset()
        {
            Check();
            _index = -1;
        }

        /// <summary>Releases this value enumerator.</summary>
        readonly void IDisposable.Dispose()
        {
        }

        /// <summary>Validates owner-thread access and collection stability.</summary>
        private readonly void Check()
        {
            if (_owner is null)
            {
                throw new InvalidOperationException("The enumerator is uninitialized.");
            }

            _owner._owner.VerifyAccess();
            if (_version == _owner._version)
            {
                return;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks default binding conversion from list sources.</summary>
public sealed class BindingListSourceConversionTests
{
    /// <summary>A list source is converted using its list, including when the source changes to null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayBindingGetsListAndTransfersNull()
    {
        var first = new ListSource();
        var source = new Source { Value = first };
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
        });

        await Assert.That(target.Value).IsSameReferenceAs(first.List);
        await Assert.That(first.GetListCalls).IsGreaterThan(0);

        var second = new ListSource();
        source.Value = second;
        await Assert.That(target.Value).IsSameReferenceAs(second.List);
        await Assert.That(second.GetListCalls).IsGreaterThan(0);

        source.Value = null;
        await Assert.That(target.Value).IsNull();
    }

    /// <summary>A reverse list conversion writes null to the list source property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayBindingWritesNullWhenListIsUpdated()
    {
        var initial = new ListSource();
        var source = new Source { Value = initial };
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(target.Value).IsSameReferenceAs(initial.List);
        await Assert.That(initial.GetListCalls).IsGreaterThan(0);
        var writesBeforeUpdate = source.Writes;
        target.SetCurrentValue(Target.ValueProperty, new ArrayList { "edited" });
        expression.UpdateSource();

        await Assert.That(source.Value).IsNull();
        await Assert.That(source.Writes).IsEqualTo(writesBeforeUpdate + 1);
    }

    /// <summary>A noncritical GetList failure uses the fallback value and reports a target error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetListFailureUsesFallback()
    {
        var listSource = new ListSource { ThrowOnGetList = true };
        var source = new Source { Value = listSource };
        var fallback = new ArrayList { "fallback" };
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.OneWay,
            FallbackValue = fallback,
        });

        await Assert.That(listSource.GetListCalls).IsGreaterThan(0);
        await Assert.That(target.Value).IsSameReferenceAs(fallback);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
    }

    /// <summary>A directly assignable source is converted only when a reverse converter is needed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssignableListSourceDependsOnBindingDirection()
    {
        var listSource = new AssignableListSource();
        var source = new AssignableSource(listSource);
        var oneWayTarget = new Target();
        using var oneWay = oneWayTarget.SetBinding(Target.ValueProperty, new Binding
        {
            Source = source,
            Path = new("(0)", AssignableSource.ValueProperty),
            Mode = BindingMode.OneWay,
        });

        await Assert.That(oneWayTarget.Value).IsSameReferenceAs(listSource);
        await Assert.That(listSource.GetListCalls).IsEqualTo(0);

        var twoWayTarget = new Target();
        using var twoWay = twoWayTarget.SetBinding(Target.ValueProperty, new Binding
        {
            Source = source,
            Path = new("(0)", AssignableSource.ValueProperty),
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        await Assert.That(twoWayTarget.Value).IsSameReferenceAs(listSource.List);
        await Assert.That(listSource.GetListCalls).IsGreaterThan(0);
    }

    /// <summary>Exposes a notifying, strongly typed list source property.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the list source.</summary>
        public IListSource? Value
        {
            get;
            set
            {
                field = value;
                Writes++;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Gets the number of property writes.</summary>
        internal int Writes { get; private set; }
    }

    /// <summary>Records requests for a list.</summary>
    private sealed class ListSource : IListSource
    {
        /// <inheritdoc />
        public bool ContainsListCollection => false;

        /// <summary>Gets the returned list.</summary>
        internal IList List { get; } = new ArrayList { "item" };

        /// <summary>Gets the number of list requests.</summary>
        internal int GetListCalls { get; private set; }

        /// <summary>Gets or sets whether requesting the list fails.</summary>
        internal bool ThrowOnGetList { get; set; }

        /// <inheritdoc />
        public IList GetList()
        {
            GetListCalls++;
            if (ThrowOnGetList)
            {
                throw new InvalidOperationException("GetList failed");
            }

            return List;
        }
    }

    /// <summary>Exposes a source whose declared type is also an IList.</summary>
    private sealed class AssignableSource : DependencyObject
    {
        /// <summary>Identifies the writable source value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(AssignableListSource), typeof(AssignableSource));

        /// <summary>Initializes a new instance of the <see cref="AssignableSource"/> class.</summary>
        /// <param name="value">The source list.</param>
        internal AssignableSource(AssignableListSource value) => SetValue(ValueProperty, value);

        /// <summary>Gets the list source.</summary>
        public AssignableListSource Value => (AssignableListSource)GetValue(ValueProperty);
    }

    /// <summary>A list source that also implements IList.</summary>
    private sealed class AssignableListSource : IList, IListSource
    {
        /// <summary>The underlying list implementation.</summary>
        private readonly ArrayList _items = new();

        /// <inheritdoc />
        public bool ContainsListCollection => false;

        /// <inheritdoc />
        public bool IsFixedSize => _items.IsFixedSize;

        /// <inheritdoc />
        public bool IsReadOnly => _items.IsReadOnly;

        /// <inheritdoc />
        public int Count => _items.Count;

        /// <inheritdoc />
        public bool IsSynchronized => _items.IsSynchronized;

        /// <inheritdoc />
        public object SyncRoot => _items.SyncRoot;

        /// <summary>Gets the list returned by GetList.</summary>
        internal IList List { get; } = new ArrayList { "converted" };

        /// <summary>Gets the number of list requests.</summary>
        internal int GetListCalls { get; private set; }

        /// <inheritdoc />
        public object? this[int index] { get => _items[index]; set => _items[index] = value; }

        /// <inheritdoc />
        public IList GetList()
        {
            GetListCalls++;
            return List;
        }

        /// <inheritdoc />
        public int Add(object? value) => _items.Add(value);

        /// <inheritdoc />
        public void Clear() => _items.Clear();

        /// <inheritdoc />
        public bool Contains(object? value) => _items.Contains(value);

        /// <inheritdoc />
        public int IndexOf(object? value) => _items.IndexOf(value);

        /// <inheritdoc />
        public void Insert(int index, object? value) => _items.Insert(index, value);

        /// <inheritdoc />
        public void Remove(object? value) => _items.Remove(value);

        /// <inheritdoc />
        public void RemoveAt(int index) => _items.RemoveAt(index);

        /// <inheritdoc />
        public void CopyTo(Array array, int index) => _items.CopyTo(array, index);

        /// <inheritdoc />
        public IEnumerator GetEnumerator() => _items.GetEnumerator();
    }

    /// <summary>Exposes an IList dependency property.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the value property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(IList), typeof(Target));

        /// <summary>Gets the converted value.</summary>
        public IList? Value => (IList?)GetValue(ValueProperty);
    }
}

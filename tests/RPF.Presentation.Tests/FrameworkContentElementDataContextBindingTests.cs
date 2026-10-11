// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks captured parent context, native initial transfers and owned content binding lifetimes.</summary>
[NotInParallel]
public sealed class FrameworkContentElementDataContextBindingTests
{
    /// <summary>An ordinary local context replacement.</summary>
    private const string LocalValue = "local";

    /// <summary>The first parent source value.</summary>
    private const string First = "first";

    /// <summary>The replacement parent source value.</summary>
    private const string Second = "second";

    /// <summary>The live notification value.</summary>
    private const string Changed = "changed";

    /// <summary>The fallback without an admitted parent context.</summary>
    private const string Fallback = "fallback";

    /// <summary>Selects the actual content or framework parent, including an inherited parent context.</summary>
    /// <param name="kind">The content, inherited-content or framework parent route.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ParentContextValueAndReplacement(int kind)
    {
        var first = new Source(First);
        var second = new Source(Second);
        FrameworkContentElement? content = null;
        TextBlock? element = null;
        var run = new Run { DataContext = LocalValue };
        if (kind == 0)
        {
            content = new Span { DataContext = first };
            ((Span)content).Inlines.Add(run);
        }
        else if (kind == 1)
        {
            var outer = new Span { DataContext = first };
            var nested = new Span();
            outer.Inlines.Add(nested);
            nested.Inlines.Add(run);
            content = outer;
        }
        else
        {
            element = new TextBlock { DataContext = first };
            element.Inlines.Add(run);
        }

        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)));
        var initial = run.DataContext;
        first.Name = Changed;
        var changed = run.DataContext;
        if (content is not null)
        {
            content.DataContext = second;
        }
        else
        {
            element!.DataContext = second;
        }

        var replacement = run.DataContext;
        var data = ((BindingExpression)expression).DataItem;
        run.ClearValue(FrameworkContentElement.DataContextProperty);
        var clear = run.DataContext;
        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(changed).IsEqualTo(Changed);
        await Assert.That(replacement).IsEqualTo(Second);
        await Assert.That(data).IsSameReferenceAs(second);
        await Assert.That(clear).IsSameReferenceAs(second);
    }

    /// <summary>Retains the originally selected parent through removal and reparenting.</summary>
    /// <param name="mode">The admitted source observation mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.OneTime)]
    public async Task DetachmentAndReparentRetainCapturedContext(BindingMode mode)
    {
        var first = new Source(First);
        var second = new Source(Second);
        var one = new Span { DataContext = first };
        var two = new Span { DataContext = second };
        var run = new Run();
        one.Inlines.Add(run);
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { Mode = mode });
        _ = one.Inlines.Remove(run);
        first.Name = Changed;
        var detached = run.DataContext;
        two.Inlines.Add(run);
        var moved = run.DataContext;
        one.DataContext = new Source("old-parent");
        var originalParent = run.DataContext;
        two.DataContext = new Source("new-parent");
        var ignoredParent = run.DataContext;
        expression.UpdateTarget();
        var refreshed = run.DataContext;
        await Assert.That(detached).IsEqualTo(mode == BindingMode.OneWay ? Changed : First);
        await Assert.That(moved).IsEqualTo(detached);
        await Assert.That(originalParent).IsEqualTo("old-parent");
        await Assert.That(ignoredParent).IsEqualTo(originalParent);
        await Assert.That(refreshed).IsEqualTo(originalParent);
    }

    /// <summary>Keeps the initial fallback until deferred source attachment is processed.</summary>
    /// <param name="mode">The admitted source observation mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.OneTime)]
    public async Task InitiallyDetachedRetainsFallback(BindingMode mode)
    {
        var run = new Run { DataContext = LocalValue };
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { Mode = mode, FallbackValue = Fallback });
        var initial = run.DataContext;
        var parent = new Span { DataContext = new Source(First) };
        parent.Inlines.Add(run);
        expression.UpdateTarget();
        var attached = run.DataContext;
        parent.DataContext = new Source(Second);
        var changed = run.DataContext;
        await Assert.That(initial).IsEqualTo(Fallback);
        await Assert.That(attached).IsEqualTo(Fallback);
        await Assert.That(changed).IsEqualTo(Fallback);
    }

    /// <summary>Rejects ordinary property storage as a framework parent context.</summary>
    /// <param name="contentOwner">Whether the storing owner is framework content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryPropertyOwnershipDoesNotInventParentMentor(bool contentOwner)
    {
        var run = new Run();
        DependencyObject owner = contentOwner ? new Span { DataContext = new Source(First), Tag = run } : new FrameworkElement { DataContext = new Source(First), Tag = run };
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { FallbackValue = Fallback });
        var value = run.DataContext;
        var data = ((BindingExpression)expression).DataItem;
        await Assert.That(run.Parent).IsNull();
        await Assert.That(value).IsEqualTo(Fallback);
        await Assert.That(data).IsNull();
        GC.KeepAlive(owner);
    }

    /// <summary>Distinguishes an explicit null parent from a default context awaiting deferred attachment.</summary>
    /// <param name="explicitNull">Whether the parent owns an explicit null context.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullParentContextCanChange(bool explicitNull)
    {
        var parent = new Span();
        if (explicitNull)
        {
            parent.DataContext = null;
        }

        var run = new Run();
        parent.Inlines.Add(run);
        _ = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { FallbackValue = Fallback });
        var initial = run.DataContext;
        parent.DataContext = new Source(First);
        var changed = run.DataContext;
        await Assert.That(initial).IsEqualTo(Fallback);
        await Assert.That(changed).IsEqualTo(explicitNull ? First : Fallback);
    }

    /// <summary>Keeps the first pending value while converter reentry selects the current source root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentReplacementDuringConverterKeepsNewestSource()
    {
        var parent = new Span { DataContext = new Source(First) };
        var run = new Run();
        parent.Inlines.Add(run);
        var converter = new CallbackConverter(() => parent.DataContext = new Source(Second));
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { Converter = converter });
        var value = run.DataContext;
        var root = ((BindingExpression)expression).DataItem;
        await Assert.That(value).IsEqualTo(First);
        await Assert.That(root).IsSameReferenceAs(parent.DataContext);
    }

    /// <summary>Keeps the first pending value while getter reentry selects the current source root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentReplacementDuringGetterKeepsNewestSource()
    {
        var first = new Source(First);
        var second = new Source(Second);
        var parent = new Span { DataContext = first };
        var run = new Run();
        parent.Inlines.Add(run);
        first.ReadOnce = () => parent.DataContext = second;
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)));
        var value = run.DataContext;
        var root = ((BindingExpression)expression).DataItem;
        await Assert.That(value).IsEqualTo(First);
        await Assert.That(root).IsSameReferenceAs(second);
    }

    /// <summary>Retires the parent and source observation after a local replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingRetiresContextAndSourceListeners()
    {
        var source = new Source(First);
        var parent = new Span { DataContext = source };
        var run = new Run();
        parent.Inlines.Add(run);
        _ = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)));
        run.DataContext = LocalValue;
        source.Name = Changed;
        parent.DataContext = new Source(Second);
        var local = run.DataContext;
        var binding = run.GetBindingExpression(FrameworkContentElement.DataContextProperty);
        await Assert.That(local).IsEqualTo(LocalValue);
        await Assert.That(binding).IsNull();
    }

    /// <summary>Supplies observed member changes and one initial getter callback.</summary>
    /// <param name="name">The initial source value.</param>
    private sealed class Source(string name) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets a callback consumed by the next source getter.</summary>
        public Action? ReadOnce
        {
            get;
            set;
        }

        /// <summary>Gets or sets the observed value.</summary>
        public string Name
        {
            get
            {
                var read = ReadOnce;
                ReadOnce = null;
                read?.Invoke();
                return field;
            }
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        } = name;
    }

    /// <summary>Invokes one application callback during the initial conversion.</summary>
    /// <param name="callback">The application callback.</param>
    private sealed class CallbackConverter(Action callback) : IValueConverter
    {
        /// <summary>Retains the callback until its single invocation.</summary>
        private Action? _callback = callback;

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var callback = _callback;
            _callback = null;
            callback?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the admitted single-source content binding cohort and its explicit boundaries.</summary>
[NotInParallel]
public sealed class FrameworkContentElementBindingTests
{
    /// <summary>The initial observed value.</summary>
    private const string InitialValue = "first";

    /// <summary>The observed notification result.</summary>
    private const string ChangedValue = "changed";

    /// <summary>Reserves a target whose default direction must not silently become one way.</summary>
    private static readonly DependencyProperty TwoWayProperty = DependencyProperty.RegisterAttached(
        "ContentBindingTwoWay",
        typeof(object),
        typeof(FrameworkContentElementBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>The native wrappers retain their declared types, parameter names and nonvirtual shape.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredNativeWrapperShape()
    {
        var type = typeof(FrameworkContentElement);
        var get = type.GetMethod(nameof(FrameworkContentElement.GetBindingExpression), [typeof(DependencyProperty)])!;
        var define = type.GetMethod(nameof(FrameworkContentElement.SetBinding), [typeof(DependencyProperty), typeof(BindingBase)])!;
        var path = type.GetMethod(nameof(FrameworkContentElement.SetBinding), [typeof(DependencyProperty), typeof(string)])!;
        await Assert.That(get.DeclaringType).IsEqualTo(type);
        await Assert.That(get.ReturnType).IsEqualTo(typeof(BindingExpression));
        await Assert.That(define.ReturnType).IsEqualTo(typeof(BindingExpressionBase));
        await Assert.That(path.ReturnType).IsEqualTo(typeof(BindingExpression));
        await Assert.That(get.IsVirtual || define.IsVirtual || path.IsVirtual).IsFalse();
        await Assert.That(get.GetParameters()[0].Name).IsEqualTo("dp");
        await Assert.That(define.GetParameters()[1].Name).IsEqualTo("binding");
        await Assert.That(path.GetParameters()[1].Name).IsEqualTo("path");
    }

    /// <summary>Local and inherited contexts move real observers to the current source.</summary>
    /// <param name="inherited">Whether the context comes from an actual document owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContextAndSourceNotificationsRetainExpression(bool inherited)
    {
        var first = new Source();
        var second = new Source { Name = "second" };
        var owner = new Span { DataContext = first };
        var run = new Run();
        if (inherited)
        {
            owner.Inlines.Add(run);
        }
        else
        {
            run.DataContext = first;
        }

        var expression = run.SetBinding(FrameworkContentElement.TagProperty, nameof(Source.Name));
        var initial = run.Tag;
        first.Name = ChangedValue;
        var changed = run.Tag;
        if (inherited)
        {
            owner.DataContext = second;
        }
        else
        {
            run.DataContext = second;
        }

        var replacement = run.Tag;
        first.Name = "obsolete";
        second.Name = "current";
        var current = run.Tag;
        var queried = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        BindingOperations.ClearBinding(run, FrameworkContentElement.TagProperty);
        second.Name = "cleared";
        var cleared = run.Tag;
        var detached = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(replacement).IsEqualTo("second");
        await Assert.That(current).IsEqualTo("current");
        await Assert.That(queried).IsSameReferenceAs(expression);
        await Assert.That(cleared).IsNull();
        await Assert.That(detached).IsNull();
    }

    /// <summary>Explicit sources and whole-source paths use the same actual local binding identity.</summary>
    /// <param name="path">The source object path admitted by native WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments(".")]
    public async Task WholeSourcePaths(string? path)
    {
        var source = new Source();
        var run = new Run { DataContext = source };
        var expression = run.SetBinding(FrameworkContentElement.TagProperty, path!);
        var value = run.Tag;
        var raw = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var retainedPath = expression.ParentBinding.Path?.Path;
        await Assert.That(value).IsSameReferenceAs(source);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(retainedPath).IsEqualTo(path ?? string.Empty);
    }

    /// <summary>One-time context changes select a new source while ordinary notifications remain ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneTimeContextReplacement()
    {
        var source = new Source();
        var run = new Run { DataContext = source };
        var expression = run.SetBinding(FrameworkContentElement.TagProperty, new Binding(nameof(Source.Name)) { Mode = BindingMode.OneTime });
        source.Name = "ignored";
        var ignored = run.Tag;
        run.DataContext = new Source { Name = "replacement" };
        var changed = run.Tag;
        var queried = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        await Assert.That(ignored).IsEqualTo(InitialValue);
        await Assert.That(changed).IsEqualTo("replacement");
        await Assert.That(queried).IsSameReferenceAs(expression);
    }

    /// <summary>Explicit Source also supports binding the DataContext property without a self-source cycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitSourceAndOrdinaryReplacement()
    {
        var source = new Source();
        var run = new Run();
        var expression = run.SetBinding(FrameworkContentElement.DataContextProperty, new Binding(nameof(Source.Name)) { Source = source });
        source.Name = ChangedValue;
        var changed = run.DataContext;
        run.DataContext = "local";
        source.Name = "obsolete";
        var local = run.DataContext;
        var queried = run.GetBindingExpression(FrameworkContentElement.DataContextProperty);
        await Assert.That(changed).IsEqualTo(ChangedValue);
        await Assert.That(local).IsEqualTo("local");
        await Assert.That(queried).IsNull();
        await Assert.That(expression).IsTypeOf<BindingExpression>();
    }

    /// <summary>Expression identity lookup is allowed from another thread; assignment remains dispatcher-affine.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadLookupAndSetter()
    {
        var run = new Run { DataContext = new Source() };
        var expression = run.SetBinding(FrameworkContentElement.TagProperty, nameof(Source.Name));
        BindingExpression? found = null;
        BindingExpressionBase? throughOperations = null;
        Exception? getterFailure = null;
        Exception? setterFailure = null;
        Exception? nullFailure = null;
        var thread = new Thread(() =>
        {
            getterFailure = Capture(() =>
            {
                found = run.GetBindingExpression(FrameworkContentElement.TagProperty);
                throughOperations = BindingOperations.GetBindingExpressionBase(run, FrameworkContentElement.TagProperty);
            });
            setterFailure = Capture(() => run.SetBinding(FrameworkContentElement.TagProperty, nameof(Source.Name)));
            nullFailure = Capture(() => run.GetBindingExpression(null!));
        });
        thread.Start();
        thread.Join();
        await Assert.That(getterFailure).IsNull();
        await Assert.That(found).IsSameReferenceAs(expression);
        await Assert.That(throughOperations).IsSameReferenceAs(expression);
        await Assert.That(setterFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(nullFailure).IsTypeOf<ArgumentNullException>();
        await Assert.That((nullFailure as ArgumentException)?.ParamName).IsEqualTo("dp");
    }

    /// <summary>Unsupported aggregates, source routes and directions fail before replacing an installed value.</summary>
    /// <param name="shape">The currently unsupported content binding route.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("multi")]
    [Arguments("priority")]
    [Arguments("element")]
    [Arguments("relative")]
    [Arguments("two-way")]
    [Arguments("to-source")]
    [Arguments("default-two-way")]
    [Arguments("context-target")]
    public async Task UnsupportedRoutesPreserveInstalledBinding(string shape)
    {
        var run = new Run { DataContext = new Source() };
        var property = shape switch
        {
            "default-two-way" => TwoWayProperty,
            "context-target" => FrameworkContentElement.DataContextProperty,
            _ => FrameworkContentElement.TagProperty,
        };
        var original = run.SetBinding(property, new Binding(nameof(Source.Name)) { Source = new Source(), Mode = BindingMode.OneWay });
        BindingBase requested = shape switch
        {
            "multi" => new MultiBinding(),
            "priority" => new PriorityBinding(),
            "element" => new Binding(nameof(Source.Name)) { ElementName = "source" },
            "relative" => new Binding(nameof(Source.Name)) { RelativeSource = RelativeSource.Self },
            "two-way" => new Binding(nameof(Source.Name)) { Mode = BindingMode.TwoWay },
            "to-source" => new Binding(nameof(Source.Name)) { Mode = BindingMode.OneWayToSource },
            _ => new Binding(nameof(Source.Name)),
        };
        var failure = Capture(() => run.SetBinding(property, requested));
        var queried = run.GetBindingExpression(property);
        var value = run.GetValue(property);
        await Assert.That(failure).IsTypeOf<NotSupportedException>();
        await Assert.That(queried).IsSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(InitialValue);
    }

    /// <summary>Null arguments follow the native wrapper's dependency-property-first validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullValidationOrder()
    {
        var run = new Run();
        var both = Capture(() => run.SetBinding(null!, (BindingBase)null!));
        var binding = Capture(() => run.SetBinding(FrameworkContentElement.TagProperty, (BindingBase)null!));
        var path = Capture(() => run.SetBinding(null!, (string)null!));
        await Assert.That(both).IsTypeOf<ArgumentNullException>();
        await Assert.That((both as ArgumentException)?.ParamName).IsEqualTo("dp");
        await Assert.That(binding).IsTypeOf<ArgumentNullException>();
        await Assert.That((binding as ArgumentException)?.ParamName).IsEqualTo("binding");
        await Assert.That(path).IsTypeOf<ArgumentNullException>();
        await Assert.That((path as ArgumentException)?.ParamName).IsEqualTo("dp");
    }

    /// <summary>Captures failures while keeping all dispatcher-affine work before asynchronous assertions.</summary>
    /// <param name="action">The operation being observed.</param>
    /// <returns>The operation's exception, or null after success.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Supplies live source notifications without a framework dependency.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the observed source value.</summary>
        public string Name
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        } = InitialValue;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF base callback dispatch independently of a XAML type's invoker.</summary>
public sealed class XamlSetCallBaseParityTests
{
    /// <summary>The intermediate callback marker.</summary>
    private const string MiddleMarker = "middle";

    /// <summary>The root callback marker.</summary>
    private const string RootMarker = "root";

    /// <summary>The number of callbacks expected in a two-level walk.</summary>
    private const int ExpectedCallbacks = 2;

    /// <summary>Markup-extension handlers receive the original target in base-type order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupExtensionUsesBaseTypeHandlerWithoutConsultingInvoker()
    {
        var schema = new XamlSchemaContext();
        var target = new object();
        var calls = new List<string>();
        object? firstSender = null;
        object? secondSender = null;
        XamlSetMarkupExtensionEventArgs? firstArgs = null;
        XamlSetMarkupExtensionEventArgs? secondArgs = null;
        var root = new CallbackXamlType(schema, null)
        {
            MarkupHandler = (sender, args) =>
            {
                calls.Add(RootMarker);
                secondSender = sender;
                secondArgs = args;
            },
        };
        var middle = new CallbackXamlType(schema, root)
        {
            MarkupHandler = (sender, args) =>
            {
                calls.Add(MiddleMarker);
                firstSender = sender;
                firstArgs = args;
                args.CallBase();
            },
        };
        var leaf = new CallbackXamlType(schema, middle);
        var args = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        SetCallbackState(args, leaf, target);

        args.CallBase();
        args.CallBase();

        await Assert.That(calls.Count).IsEqualTo(ExpectedCallbacks);
        await Assert.That(calls[0]).IsEqualTo(MiddleMarker);
        await Assert.That(calls[1]).IsEqualTo(RootMarker);
        await Assert.That(firstSender).IsSameReferenceAs(target);
        await Assert.That(secondSender).IsSameReferenceAs(target);
        await Assert.That(firstArgs).IsSameReferenceAs(args);
        await Assert.That(secondArgs).IsSameReferenceAs(args);
        await Assert.That(GetCurrentType(args)).IsSameReferenceAs(root);
        await Assert.That(middle.InvokerLookups + root.InvokerLookups).IsEqualTo(0);
    }

    /// <summary>Type-converter callbacks advance before invocation, even when a callback throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeConverterAdvancesBeforeFailureWithoutConsultingInvoker()
    {
        var schema = new XamlSchemaContext();
        var target = new object();
        var failure = new InvalidOperationException("base handler");
        var calls = new List<string>();
        object? rootSender = null;
        XamlSetTypeConverterEventArgs? rootArgs = null;
        var root = new CallbackXamlType(schema, null)
        {
            ConverterHandler = (sender, args) =>
            {
                calls.Add(RootMarker);
                rootSender = sender;
                rootArgs = args;
            },
        };
        var middle = new CallbackXamlType(schema, root)
        {
            ConverterHandler = (_, _) =>
            {
                calls.Add(MiddleMarker);
                throw failure;
            },
        };
        var leaf = new CallbackXamlType(schema, middle);
        var args = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        SetCallbackState(args, leaf, target);

        var observed = CaptureFailure(args.CallBase);
        var afterFailure = GetCurrentType(args);
        args.CallBase();
        args.CallBase();

        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(afterFailure).IsSameReferenceAs(middle);
        await Assert.That(calls.Count).IsEqualTo(ExpectedCallbacks);
        await Assert.That(calls[0]).IsEqualTo(MiddleMarker);
        await Assert.That(calls[1]).IsEqualTo(RootMarker);
        await Assert.That(rootSender).IsSameReferenceAs(target);
        await Assert.That(rootArgs).IsSameReferenceAs(args);
        await Assert.That(GetCurrentType(args)).IsSameReferenceAs(root);
        await Assert.That(middle.InvokerLookups + root.InvokerLookups).IsEqualTo(0);
    }

    /// <summary>An unset callback position is a no-op for both event argument types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingCurrentTypeDoesNothing()
    {
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        var markupFailure = CaptureFailure(markup.CallBase);
        var converterFailure = CaptureFailure(converter.CallBase);

        await Assert.That(markupFailure).IsNull();
        await Assert.That(converterFailure).IsNull();
        await Assert.That(GetCurrentType(markup)).IsNull();
        await Assert.That(GetCurrentType(converter)).IsNull();
    }

    /// <summary>A base without a handler still becomes the current callback type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingBaseHandlersAdvanceWithoutConsultingInvoker()
    {
        var schema = new XamlSchemaContext();
        var ancestor = new CallbackXamlType(schema, null);
        var leaf = new CallbackXamlType(schema, ancestor);
        var markup = new XamlSetMarkupExtensionEventArgs(null!, null!, null!);
        var converter = new XamlSetTypeConverterEventArgs(null!, null!, null!, null!, null!);
        SetCallbackState(markup, leaf, new());
        SetCallbackState(converter, leaf, new());

        markup.CallBase();
        converter.CallBase();
        markup.CallBase();
        converter.CallBase();

        await Assert.That(GetCurrentType(markup)).IsSameReferenceAs(ancestor);
        await Assert.That(GetCurrentType(converter)).IsSameReferenceAs(ancestor);
        await Assert.That(ancestor.InvokerLookups).IsEqualTo(0);
    }

    /// <summary>Sets the internal callback position and target used by the XAML writer.</summary>
    /// <param name="args">The set-value event data.</param>
    /// <param name="currentType">The type whose base handler will run.</param>
    /// <param name="target">The object receiving the assignment.</param>
    private static void SetCallbackState(XamlSetValueEventArgs args, XamlType currentType, object target)
    {
        var type = args.GetType();
        type.GetProperty("CurrentType", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(args, currentType);
        type.GetProperty("TargetObject", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(args, target);
    }

    /// <summary>Returns the internal callback position.</summary>
    /// <param name="args">The set-value event data.</param>
    /// <returns>The current XAML type, or null.</returns>
    private static object? GetCurrentType(XamlSetValueEventArgs args) =>
        args.GetType().GetProperty("CurrentType", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(args);

    /// <summary>Captures an exception without altering its identity.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Supplies independently controlled type callbacks and a failing custom invoker.</summary>
    private sealed class CallbackXamlType : XamlType
    {
        /// <summary>The next base type in the synthetic hierarchy.</summary>
        private readonly XamlType? _baseType;

        /// <summary>Initializes a new instance of the <see cref="CallbackXamlType"/> class.</summary>
        /// <param name="schema">The schema context.</param>
        /// <param name="baseType">The next base type.</param>
        public CallbackXamlType(XamlSchemaContext schema, XamlType? baseType)
            : base(typeof(CallbackXamlType), schema) => _baseType = baseType;

        /// <summary>Gets or sets the markup-extension handler.</summary>
        public EventHandler<XamlSetMarkupExtensionEventArgs>? MarkupHandler { get; set; }

        /// <summary>Gets or sets the type-converter handler.</summary>
        public EventHandler<XamlSetTypeConverterEventArgs>? ConverterHandler { get; set; }

        /// <summary>Gets the number of attempts to resolve the invoker.</summary>
        public int InvokerLookups { get; private set; }

        /// <inheritdoc/>
        protected override XamlType LookupBaseType() => _baseType!;

        /// <inheritdoc/>
        protected override EventHandler<XamlSetMarkupExtensionEventArgs> LookupSetMarkupExtensionHandler() => MarkupHandler!;

        /// <inheritdoc/>
        protected override EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler() => ConverterHandler!;

        /// <inheritdoc/>
        protected override XamlTypeInvoker LookupInvoker()
        {
            InvokerLookups++;
            throw new InvalidOperationException("CallBase must not inspect an invoker.");
        }
    }
}

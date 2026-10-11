// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Provides reflected objects and schema invokers for construction reentrancy checks.</summary>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>A reflected constructor and factory with per-test construction callbacks.</summary>
    [XamlSetMarkupExtension(nameof(ReceiveMarkupExtension))]
    public sealed class ConstructionRoot : ISupportInitialize, IComponentConnector, IUriContext
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructionRoot"/> class.</summary>
        public ConstructionRoot()
        {
            Events.Add(ConstructorEvent);
            var context = ConstructionContext.Current;
            if (context is null)
            {
                return;
            }

            context.ConstructionCount++;
            if (context.Factory)
            {
                return;
            }

            context.OnConstruction?.Invoke();
        }

        /// <summary>Gets the ordered lifecycle observations.</summary>
        public List<string> Events { get; } = [];

        /// <summary>Gets or sets the initialization callback, consumed before invocation.</summary>
        public Action? OnBegin { get; set; }

        /// <summary>Gets or sets the completion callback, consumed before invocation.</summary>
        public Action? OnEnd { get; set; }

        /// <summary>Gets the target of the automatic root connection.</summary>
        public object? ConnectionTarget { get; private set; }

        /// <summary>Gets the identifier of the automatic root connection.</summary>
        public int ConnectionId { get; private set; } = -1;

        /// <summary>Gets or sets a normal instance member.</summary>
        public string Label
        {
            get;

            set
            {
                field = value;
                Events.Add("Label");
            }
        } = string.Empty;

        /// <summary>Gets or sets an ordinary member that accepts the returned object without conversion.</summary>
        public object? Payload { get; set; }

        /// <summary>Gets or sets the failure emitted when the construction URI is applied.</summary>
        public Exception? BaseUriFailure { get; set; }

        /// <summary>Gets or sets the URI observed before the optional setter failure.</summary>
        public Uri? BaseUri
        {
            get;

            set
            {
                field = value;
                Events.Add(BaseUriEvent);
                if (BaseUriFailure is not { } failure)
                {
                    return;
                }

                throw failure;
            }
        }

        /// <summary>Dispatches the optional test receiver against its original target and event data.</summary>
        /// <param name="targetObject">The object originally receiving the extension value.</param>
        /// <param name="eventArgs">The event data shared with the writer's markup-extension path.</param>
        public static void ReceiveMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs) =>
            ConstructionContext.Current?.OnMarkupReceiver?.Invoke(targetObject, eventArgs);

        /// <summary>Creates an object and invokes the active factory callback before returning.</summary>
        /// <returns>The new instance.</returns>
        public static ConstructionRoot Create()
        {
            var root = new ConstructionRoot();
            root.Events.Add("Factory");
            ConstructionContext.Current?.OnConstruction?.Invoke();
            return root;
        }

        /// <summary>Invokes the reentry callback and returns null.</summary>
        /// <returns>The null factory result.</returns>
        public static object? CreateNull()
        {
            ConstructionContext.Current?.OnFactoryReturn?.Invoke();
            return null;
        }

        /// <summary>Invokes the reentry callback and returns a type incompatible with this declaration.</summary>
        /// <returns>The incompatible factory result.</returns>
        public static object CreateIncompatible()
        {
            RejectedFactoryResult result = new();
            var context = ConstructionContext.Current;
            if (context is null)
            {
                return result;
            }

            context.RejectedResult = result;
            context.OnFactoryReturn?.Invoke();
            return result;
        }

        /// <inheritdoc/>
        public void BeginInit()
        {
            var context = ConstructionContext.Current;
            context?.Roots.Add(this);
            Events.Add(BeginEvent);
            context?.OnBeginRoot?.Invoke(this);
            var callback = OnBegin;
            OnBegin = null;
            callback?.Invoke();
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            Events.Add(EndEvent);
            var callback = OnEnd;
            OnEnd = null;
            callback?.Invoke();
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target)
        {
            ConnectionId = connectionId;
            ConnectionTarget = target;
            Events.Add(ConnectEvent);
        }

        /// <inheritdoc/>
        public void InitializeComponent() => Events.Add(InitializeComponentEvent);
    }

    /// <summary>The replacement parent created within a construction callback.</summary>
    public sealed class ReplacementRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the child populated by the suspended constructor return.</summary>
        public ConstructionRoot? Child { get; set; }

        /// <inheritdoc/>
        public void BeginInit() => ConstructionContext.Current?.OnReplacement?.Invoke(this);

        /// <inheritdoc/>
        public void EndInit()
        {
        }
    }

    /// <summary>Detects any premature initialization of an incompatible factory result.</summary>
    public sealed class RejectedFactoryResult : ISupportInitialize, IComponentConnector
    {
        /// <summary>Initializes a new instance of the <see cref="RejectedFactoryResult"/> class.</summary>
        public RejectedFactoryResult() => Events.Add(ConstructorEvent);

        /// <summary>Gets the lifecycle observations for the rejected return or replacement root.</summary>
        public List<string> Events { get; } = [];

        /// <inheritdoc/>
        public void BeginInit() => Events.Add(BeginEvent);

        /// <inheritdoc/>
        public void EndInit() => Events.Add(EndEvent);

        /// <inheritdoc/>
        public void Connect(int connectionId, object target) => Events.Add(ConnectEvent);

        /// <inheritdoc/>
        public void InitializeComponent() => Events.Add(InitializeComponentEvent);
    }

    /// <summary>Retains the writer factory and namespace resolver obtained from a live service context.</summary>
    /// <param name="factory">The factory carrying the saved ambient stack.</param>
    /// <param name="resolver">The resolver associated with the originating writer.</param>
    public sealed class CapturedWriterServices(IXamlObjectWriterFactory factory, IXamlNamespaceResolver resolver)
    {
        /// <summary>Gets the factory carrying the saved context.</summary>
        public IXamlObjectWriterFactory Factory { get; } = factory;

        /// <summary>Gets the namespace resolver backed by its writer context.</summary>
        public IXamlNamespaceResolver Resolver { get; } = resolver;
    }

    /// <summary>Captures both saved-context construction and namespace-resolution services.</summary>
    public sealed class CaptureWriterServicesExtension : MarkupExtension
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => new CapturedWriterServices(
            (IXamlObjectWriterFactory)serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!,
            (IXamlNamespaceResolver)serviceProvider.GetService(typeof(IXamlNamespaceResolver))!);
    }

    /// <summary>Records whether ProvideValue sees the receiver's replacement parent.</summary>
    public sealed class ReceiverProbeExtension : MarkupExtension, ISupportInitialize
    {
        /// <summary>Gets the number of value evaluations.</summary>
        public int ProvideCount { get; private set; }

        /// <summary>Gets the number of object initialization completions.</summary>
        public int EndCount { get; private set; }

        /// <summary>Gets or sets the callback consumed during object initialization completion.</summary>
        public Action? OnEnd { get; set; }

        /// <summary>Gets the parent observed through the live value target service.</summary>
        public object? ObservedTargetObject { get; private set; }

        /// <summary>Gets the property observed through the live value target service.</summary>
        public object? ObservedTargetProperty { get; private set; }

        /// <summary>Gets the object supplied when the receiver leaves the extension unhandled.</summary>
        public object ReturnedValue { get; } = new();

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            ProvideCount++;
            var target = (IProvideValueTarget)serviceProvider.GetService(typeof(IProvideValueTarget))!;
            ObservedTargetObject = target.TargetObject;
            ObservedTargetProperty = target.TargetProperty;
            return ReturnedValue;
        }

        /// <inheritdoc/>
        public void BeginInit()
        {
        }

        /// <inheritdoc/>
        public void EndInit()
        {
            EndCount++;
            var callback = OnEnd;
            OnEnd = null;
            callback?.Invoke();
        }
    }

    /// <summary>Provides a distinct receiver handler and member for extension completion scope replacement.</summary>
    [XamlSetMarkupExtension(nameof(ReceiveAlternateMarkupExtension))]
    public sealed class AlternateReceiverRoot : ISupportInitialize
    {
        /// <summary>Gets or sets the member selected after the original extension changes its parent.</summary>
        public object? Value { get; set; }

        /// <summary>Gets the number of object initialization starts.</summary>
        public int BeginCount { get; private set; }

        /// <summary>Gets the number of object initialization completions.</summary>
        public int EndCount { get; private set; }

        /// <summary>Dispatches the alternate type's receiver without using the original parent's handler.</summary>
        /// <param name="targetObject">The current replacement parent.</param>
        /// <param name="eventArgs">The current member and extension supplied by the writer.</param>
        public static void ReceiveAlternateMarkupExtension(object targetObject, XamlSetMarkupExtensionEventArgs eventArgs) =>
            ConstructionContext.Current?.OnAlternateMarkupReceiver?.Invoke(targetObject, eventArgs);

        /// <inheritdoc/>
        public void BeginInit() => BeginCount++;

        /// <inheritdoc/>
        public void EndInit() => EndCount++;
    }

    /// <summary>Retains the original receiver inputs without using constructor callbacks.</summary>
    private sealed class MarkupReceiverObservation
    {
        /// <summary>Gets or sets the number of receiver invocations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the original parent supplied to the receiver.</summary>
        public object? Sender { get; set; }

        /// <summary>Gets or sets the original receiver event data.</summary>
        public XamlSetMarkupExtensionEventArgs? Args { get; set; }
    }

    /// <summary>Exposes a custom construction invoker through the public schema extensibility contract.</summary>
    /// <param name="underlyingType">The CLR type represented by this descriptor.</param>
    /// <param name="schemaContext">The schema context shared with the writer.</param>
    /// <param name="create">The instance factory used after the initial null return.</param>
    private sealed class NullThenInstanceType(Type underlyingType, XamlSchemaContext schemaContext, Func<object> create) : XamlType(underlyingType, schemaContext)
    {
        /// <summary>The invoker allocated only after this type descriptor has been constructed.</summary>
        private NullThenInstanceInvoker? _invoker;

        /// <inheritdoc/>
        protected override XamlTypeInvoker LookupInvoker() => _invoker ??= new(this, create);
    }

    /// <summary>Returns null once, then exposes the actual root used by subsequent nodes.</summary>
    /// <param name="type">The custom schema type whose construction is being retried.</param>
    /// <param name="create">The instance factory used after the initial null return.</param>
    private sealed class NullThenInstanceInvoker(XamlType type, Func<object> create) : XamlTypeInvoker(type)
    {
        /// <summary>Gets the number of instance creation attempts.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the real value returned on the second attempt.</summary>
        public object? Instance { get; private set; }

        /// <inheritdoc/>
        public override object? CreateInstance(object[] arguments)
        {
            Calls++;
            return Calls == 1 ? null : (Instance ??= create());
        }
    }

    /// <summary>Isolates reflected construction callbacks between parallel TUnit cases.</summary>
    private sealed class ConstructionContext : IDisposable
    {
        /// <summary>The scenario local to the current asynchronous test flow.</summary>
        private static readonly AsyncLocal<ConstructionContext?> Active = new();

        /// <summary>The scenario restored after this test.</summary>
        private readonly ConstructionContext? _previous;

        /// <summary>Whether a reentrant completion callback successfully disposed this writer.</summary>
        private bool _writerDisposed;

        /// <summary>Initializes a new instance of the <see cref="ConstructionContext"/> class.</summary>
        /// <param name="factory">Whether to use a factory construction directive.</param>
        /// <param name="suppliedRoot">The optional root supplied by the caller.</param>
        /// <param name="configureSettings">The optional settings configuration before writer creation.</param>
        private ConstructionContext(bool factory, ConstructionRoot? suppliedRoot, Action<XamlObjectWriterSettings>? configureSettings)
        {
            Factory = factory;
            _previous = Active.Value;
            var afterBegin = AfterBegin;
            var before = Before;
            var after = After;
            var afterEnd = AfterEnd;
            XamlObjectWriterSettings settings = new()
            {
                RootObjectInstance = suppliedRoot,
                AfterBeginInitHandler = (_, args) =>
                {
                    Record(args.Instance, afterBegin, "AfterBeginInit");
                    if (args.Instance is not ReceiverProbeExtension extension)
                    {
                        return;
                    }

                    Current?.OnBeginExtension?.Invoke(extension);
                },
                BeforePropertiesHandler = (_, args) => Record(args.Instance, before, "BeforeProperties"),
                AfterPropertiesHandler = (_, args) => Record(args.Instance, after, "AfterProperties"),
                AfterEndInitHandler = (_, args) =>
                {
                    Record(args.Instance, afterEnd, "AfterEndInit");
                    if (args.Instance is ReceiverProbeExtension extension)
                    {
                        Current?.OnAfterEndExtension?.Invoke(extension);
                        return;
                    }

                    if (args.Instance is not ConstructionRoot root)
                    {
                        return;
                    }

                    Current?.OnAfterEndRoot?.Invoke(root);
                },
            };
            configureSettings?.Invoke(settings);
            Writer = new(new(), settings);
            RootType = Writer.SchemaContext.GetXamlType(typeof(ConstructionRoot));
        }

        /// <summary>Gets the construction scenario for the current test flow.</summary>
        public static ConstructionContext? Current => Active.Value;

        /// <summary>Gets whether the writer is using a static factory.</summary>
        public bool Factory { get; }

        /// <summary>Gets or sets the factory method name written into the construction directive.</summary>
        public string FactoryMethod { get; set; } = FactoryName;

        /// <summary>Gets the writer owned by this scenario.</summary>
        public XamlObjectWriter Writer { get; }

        /// <summary>Gets the schema type shared by original and recovery scopes.</summary>
        public XamlType RootType { get; }

        /// <summary>Gets the constructed root identities observed at initialization.</summary>
        public List<ConstructionRoot> Roots { get; } = [];

        /// <summary>Gets or sets the number of real reflected constructor invocations.</summary>
        public int ConstructionCount { get; set; }

        /// <summary>Gets the after-begin hook instances.</summary>
        public List<object> AfterBegin { get; } = [];

        /// <summary>Gets the before-properties hook instances.</summary>
        public List<object> Before { get; } = [];

        /// <summary>Gets the after-properties hook instances.</summary>
        public List<object> After { get; } = [];

        /// <summary>Gets the after-end hook instances.</summary>
        public List<object> AfterEnd { get; } = [];

        /// <summary>Gets or sets the callback run inside the constructor or factory.</summary>
        public Action? OnConstruction { get; set; }

        /// <summary>Gets or sets the callback run during initialization before URI assignment.</summary>
        public Action<ConstructionRoot>? OnBeginRoot { get; set; }

        /// <summary>Gets or sets the callback invoked after recording the root's completed initialization.</summary>
        public Action<ConstructionRoot>? OnAfterEndRoot { get; set; }

        /// <summary>Gets or sets the markup receiver invoked before the extension's value evaluation.</summary>
        public Action<object, XamlSetMarkupExtensionEventArgs>? OnMarkupReceiver { get; set; }

        /// <summary>Gets or sets the distinct replacement type's markup receiver.</summary>
        public Action<object, XamlSetMarkupExtensionEventArgs>? OnAlternateMarkupReceiver { get; set; }

        /// <summary>Gets or sets the callback recording a probe extension before its members are written.</summary>
        public Action<ReceiverProbeExtension>? OnBeginExtension { get; set; }

        /// <summary>Gets or sets the callback recording a probe extension after EndInit returns.</summary>
        public Action<ReceiverProbeExtension>? OnAfterEndExtension { get; set; }

        /// <summary>Gets or sets the callback invoked before an invalid factory result is returned.</summary>
        public Action? OnFactoryReturn { get; set; }

        /// <summary>Gets or sets the incompatible result retained before the factory returns.</summary>
        public RejectedFactoryResult? RejectedResult { get; set; }

        /// <summary>Gets or sets the callback that captures the replacement parent.</summary>
        public Action<ReplacementRoot>? OnReplacement { get; set; }

        /// <summary>Creates the scenario before exposing it to reflected constructors.</summary>
        /// <param name="factory">Whether to use a static factory directive.</param>
        /// <param name="suppliedRoot">The optional root supplied by the caller.</param>
        /// <param name="configureSettings">The optional settings configuration before writer creation.</param>
        /// <returns>The activated construction scenario.</returns>
        public static ConstructionContext Create(bool factory, ConstructionRoot? suppliedRoot = null, Action<XamlObjectWriterSettings>? configureSettings = null)
        {
            ConstructionContext context = new(factory, suppliedRoot, configureSettings);
            Active.Value = context;
            return context;
        }

        /// <summary>Writes a root and any factory directive without triggering construction.</summary>
        public void StartRoot()
        {
            Writer.WriteStartObject(RootType);
            if (!Factory)
            {
                return;
            }

            Writer.WriteStartMember(XamlLanguage.FactoryMethod);
            Writer.WriteValue(FactoryMethod);
            Writer.WriteEndMember();
        }

        /// <summary>Clears the writer and optionally disposes it from an initialization callback.</summary>
        /// <param name="dispose">Whether to dispose the writer after clearing.</param>
        public void ClearForCompletion(bool dispose)
        {
            Writer.Clear();
            if (!dispose)
            {
                return;
            }

            ((IDisposable)Writer).Dispose();
            _writerDisposed = true;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            try
            {
                if (_writerDisposed)
                {
                    return;
                }

                ClearForCompletion(dispose: true);
            }
            finally
            {
                Active.Value = _previous;
            }
        }

        /// <summary>Records callbacks only for the root fixture and preserves argument identity.</summary>
        /// <param name="instance">The callback instance.</param>
        /// <param name="instances">The captured identities for this callback.</param>
        /// <param name="eventName">The lifecycle event name.</param>
        private static void Record(object instance, List<object> instances, string eventName)
        {
            if (instance is not ConstructionRoot root)
            {
                return;
            }

            instances.Add(instance);
            root.Events.Add(eventName);
        }
    }
}

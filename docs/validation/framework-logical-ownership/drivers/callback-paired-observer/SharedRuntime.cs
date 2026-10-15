// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using LinqExpression = System.Linq.Expressions.Expression;

namespace RPF.BindingBase.Evidence;

/// <summary>Measures genuine binding operations through setup-only reflection and warmed compiled delegates.</summary>
internal static partial class Program
{
    /// <summary>The warm operation count outside each measured interval.</summary>
    private const int Warmup = 5000;

    /// <summary>The independent operations in each measured interval.</summary>
    private const int Iterations = 100_000;

    /// <summary>The required command-line argument count.</summary>
    private const int ArgumentCount = 2;

    /// <summary>The elapsed time conversion factor.</summary>
    private const int NanosecondsPerSecond = 1_000_000_000;

    /// <summary>The original source text.</summary>
    private const string InitialText = "initial";

    /// <summary>The changed source text.</summary>
    private const string ChangedText = "changed";

    /// <summary>The shared observation serialization options.</summary>
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Attaches and checks a real source path before any measured retirement.</summary>
    /// <param name="bridge">The compiled operation bridge.</param>
    /// <param name="target">The actual text target.</param>
    /// <param name="model">The notification producer.</param>
    private static void Attach(BindingRuntime bridge, object target, Model model)
    {
        var binding = bridge.NewPathBinding();
        bridge.SetSource(binding, model);
        _ = bridge.Attach(target, binding);
        RequireTransfer(bridge, target, model);
    }

    /// <summary>Checks every measured producer change reaches the actual target property.</summary>
    /// <param name="bridge">The compiled target reader.</param>
    /// <param name="target">The actual target.</param>
    /// <param name="model">The actual source.</param>
    private static void RequireTransfer(BindingRuntime bridge, object target, Model model)
    {
        if (bridge.GetText(target) == model.Text)
        {
            return;
        }

        throw new InvalidOperationException("The real binding did not transfer the producer's current value.");
    }

    /// <summary>Hashes one complete managed input outside measured intervals.</summary>
    /// <param name="path">The exact input path.</param>
    /// <returns>The lower-case SHA256 identity.</returns>
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Checks ordinary warmed assignments and clearing through identical compiled delegate hops.</summary>
    private static void CheckUnbound(BindingRuntime bridge, object target, bool current)
    {
        if (current) bridge.SetUnboundCurrent(target, InitialText);
        else bridge.SetUnbound(target, InitialText);
        if (!ReferenceEquals(bridge.ReadUnbound(target), InitialText)) throw new InvalidOperationException("Ordinary assignment did not commit.");
        bridge.ClearUnbound(target);
        if (bridge.ReadUnbound(target) is not null) throw new InvalidOperationException("Ordinary clearing did not restore the default.");
    }

    /// <summary>Compiles the same object-typed consumer hops against each actual public API surface.</summary>
    private sealed class BindingRuntime
    {
        /// <summary>Initializes a new instance of the <see cref="BindingRuntime"/> class.</summary>
        /// <param name="assembly">The actual PresentationFramework product.</param>
        internal BindingRuntime(Assembly assembly)
        {
            var binding = RequiredType(assembly, "System.Windows.Data.Binding");
            var element = RequiredType(assembly, "System.Windows.FrameworkElement");
            var text = RequiredType(assembly, "System.Windows.Controls.TextBlock");
            var expression = RequiredType(assembly, "System.Windows.Data.BindingExpression");
            var property = text.GetField("TextProperty", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)!.GetValue(null)!;
            var propertyType = property.GetType();
            var definition = assembly.GetType("System.Windows.Data.BindingBase") ?? binding;
            var method = element.GetMethod("SetBinding", [propertyType, definition])!;
            AttachSignature = method.ToString()!;
            var target = LinqExpression.Parameter(typeof(object), "target");
            var value = LinqExpression.Parameter(typeof(object), "value");
            var owner = LinqExpression.Convert(target, element);
            var dp = LinqExpression.Constant(property, propertyType);
            NewTarget = LinqExpression.Lambda<Func<object>>(LinqExpression.New(text)).Compile();
            NewBinding = LinqExpression.Lambda<Func<object>>(LinqExpression.New(binding)).Compile();
            NewPathBinding = LinqExpression.Lambda<Func<object>>(LinqExpression.New(binding.GetConstructor([typeof(string)])!, LinqExpression.Constant(nameof(Model.Text)))).Compile();
            var source = LinqExpression.Property(LinqExpression.Convert(target, binding), "Source");
            SetSource = LinqExpression.Lambda<Action<object, object>>(LinqExpression.Assign(source, value), target, value).Compile();
            var context = LinqExpression.Property(owner, "DataContext");
            SetDataContext = LinqExpression.Lambda<Action<object, object>>(LinqExpression.Assign(context, value), target, value).Compile();
            var attach = LinqExpression.Call(owner, method, dp, LinqExpression.Convert(value, definition));
            Attach = LinqExpression.Lambda<Func<object, object, object>>(LinqExpression.Convert(attach, typeof(object)), target, value).Compile();
            Clear = LinqExpression.Lambda<Action<object>>(LinqExpression.Call(owner, element.GetMethod("ClearBinding", [propertyType])!, dp), target).Compile();
            var read = LinqExpression.Call(owner, element.GetMethod("GetBindingExpression", [propertyType])!, dp);
            GetExpression = LinqExpression.Lambda<Func<object, object>>(LinqExpression.Convert(read, typeof(object)), target).Compile();
            GetText = LinqExpression.Lambda<Func<object, string>>(LinqExpression.Property(LinqExpression.Convert(target, text), "Text"), target).Compile();
            UpdateTarget = LinqExpression.Lambda<Action<object>>(LinqExpression.Call(LinqExpression.Convert(target, expression), expression.GetMethod(nameof(UpdateTarget))!), target).Compile();
            var contextRefresh = element.GetMethod(nameof(RefreshBindings), BindingFlags.Instance | BindingFlags.NonPublic)!;
            RefreshBindings = LinqExpression.Lambda<Action<object>>(LinqExpression.Call(owner, contextRefresh), target).Compile();
            var dependencyObject = propertyType.Assembly.GetType("System.Windows.DependencyObject", throwOnError: true)!;
            var ordinaryProperty = propertyType.GetMethod("Register", [typeof(string), typeof(Type), typeof(Type)])!.Invoke(null, ["CallbackObserverValue", typeof(string), dependencyObject])!;
            var ordinaryDp = LinqExpression.Constant(ordinaryProperty, propertyType);
            var ordinaryOwner = LinqExpression.Convert(target, dependencyObject);
            NewDependencyObject = LinqExpression.Lambda<Func<object>>(LinqExpression.New(dependencyObject)).Compile();
            NewFrameworkElement = LinqExpression.Lambda<Func<object>>(LinqExpression.New(element)).Compile();
            SetUnbound = LinqExpression.Lambda<Action<object, object>>(LinqExpression.Call(ordinaryOwner, dependencyObject.GetMethod("SetValue", [propertyType, typeof(object)])!, ordinaryDp, value), target, value).Compile();
            SetUnboundCurrent = LinqExpression.Lambda<Action<object, object>>(LinqExpression.Call(ordinaryOwner, dependencyObject.GetMethod("SetCurrentValue", [propertyType, typeof(object)])!, ordinaryDp, value), target, value).Compile();
            ClearUnbound = LinqExpression.Lambda<Action<object>>(LinqExpression.Call(ordinaryOwner, dependencyObject.GetMethod("ClearValue", [propertyType])!, ordinaryDp), target).Compile();
            ReadUnbound = LinqExpression.Lambda<Func<object, object?>>(LinqExpression.Call(ordinaryOwner, dependencyObject.GetMethod("GetValue", [propertyType])!, ordinaryDp), target).Compile();
        }

        /// <summary>Gets the real target constructor.</summary>
        internal Func<object> NewTarget { get; }

        /// <summary>Gets the default definition constructor.</summary>
        internal Func<object> NewBinding { get; }

        /// <summary>Gets the definition constructor for the actual source path.</summary>
        internal Func<object> NewPathBinding { get; }

        /// <summary>Gets the real source assignment.</summary>
        internal Action<object, object> SetSource { get; }

        /// <summary>Gets the actual local source-context assignment.</summary>
        internal Action<object, object> SetDataContext { get; }

        /// <summary>Gets the real binding attachment call.</summary>
        internal Func<object, object, object> Attach { get; }

        /// <summary>Gets the real binding retirement call.</summary>
        internal Action<object> Clear { get; }

        /// <summary>Gets the installed expression reader.</summary>
        internal Func<object, object> GetExpression { get; }

        /// <summary>Gets the real target value reader.</summary>
        internal Func<object, string> GetText { get; }

        /// <summary>Gets the real expression update call.</summary>
        internal Action<object> UpdateTarget { get; }

        /// <summary>Gets the existing internal template-owner context refresh.</summary>
        internal Action<object> RefreshBindings { get; }

        /// <summary>Gets the exact public attachment signature selected for this closure.</summary>
        internal string AttachSignature { get; }

        internal Func<object> NewDependencyObject { get; }

        internal Func<object> NewFrameworkElement { get; }

        internal Action<object, object> SetUnbound { get; }

        internal Action<object, object> SetUnboundCurrent { get; }

        internal Action<object> ClearUnbound { get; }

        internal Func<object, object?> ReadUnbound { get; }

        /// <summary>Resolves one actual public product type during setup.</summary>
        /// <param name="assembly">The product assembly.</param>
        /// <param name="name">The public type name.</param>
        /// <returns>The actual product type.</returns>
        private static Type RequiredType(Assembly assembly, string name) => assembly.GetType(name, throwOnError: true)!;
    }

    /// <summary>Supplies real notifications using event arguments allocated before measurement.</summary>
    private sealed class Model : INotifyPropertyChanged
    {
        /// <summary>The reused notification arguments.</summary>
        private static readonly PropertyChangedEventArgs Changed = new(nameof(Text));

        /// <summary>The actual producer event handlers.</summary>
        private PropertyChangedEventHandler? _changed;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _changed += value;
                Subscribers++;
            }

            remove
            {
                _changed -= value;
                Subscribers--;
            }
        }

        /// <summary>Gets the number of actual producer subscriptions.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets or sets the notified source text.</summary>
        public string Text
        {
            get;
            set
            {
                field = value;
                _changed?.Invoke(this, Changed);
            }
        } = InitialText;
    }

    /// <summary>Retains the result of one bounded operation.</summary>
    /// <param name="Name">The operation name.</param>
    /// <param name="BytesPerOperation">Managed bytes per operation.</param>
    /// <param name="NanosecondsPerOperation">Observed elapsed nanoseconds per operation.</param>
    private sealed record Measurement(string Name, double BytesPerOperation, double NanosecondsPerOperation);
}

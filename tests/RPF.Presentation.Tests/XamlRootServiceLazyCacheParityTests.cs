// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime of the root instance exposed by writer services.</summary>
public sealed class XamlRootServiceLazyCacheParityTests
{
    /// <summary>The initialization starts before and after the reentrant clear.</summary>
    private const int BothBeginCalls = 2;

    /// <summary>The initial and deferred markup-extension evaluations.</summary>
    private const int ReparseEvaluations = 2;

    /// <summary>The name resolved by the deferred evaluation.</summary>
    private const string LaterName = "later";

    /// <summary>Clear retains the cached root for both previously obtained and new services.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearRetainsRootForOldAndNewProviders()
    {
        using var writer = new XamlObjectWriter(new());
        var first = WriteProbeRoot(writer);
        var retained = first.Provider!;
        await Assert.That(retained.RootObject).IsSameReferenceAs(first);

        writer.Clear();
        var second = WriteProbeRoot(writer);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(writer.Result).IsSameReferenceAs(second);
        await Assert.That(retained.RootObject).IsSameReferenceAs(first);
        await Assert.That(second.Provider!.RootObject).IsSameReferenceAs(first);
    }

    /// <summary>Saved writers resolve their roots from their own cloned stacks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SavedFactoriesUseTheirCapturedStacksAfterParentClear()
    {
        using var parent = new XamlObjectWriter(new());
        var first = WriteProbeRoot(parent, captureFactory: true);
        await Assert.That(first.Provider!.RootObject).IsSameReferenceAs(first);
        parent.Clear();
        var second = WriteProbeRoot(parent, captureFactory: true);
        await Assert.That(second.Provider!.RootObject).IsSameReferenceAs(first);

        using var firstChild = first.Factory!.GetXamlObjectWriter(new());
        using var secondChild = second.Factory!.GetXamlObjectWriter(new());
        var firstLocal = WriteProbeRoot(firstChild);
        var secondLocal = WriteProbeRoot(secondChild);
        await Assert.That(firstLocal.Provider!.RootObject).IsSameReferenceAs(first);
        await Assert.That(secondLocal.Provider!.RootObject).IsSameReferenceAs(second);
        await Assert.That(firstLocal).IsNotSameReferenceAs(first);
        await Assert.That(secondLocal).IsNotSameReferenceAs(second);
    }

    /// <summary>A retrieved instance returned into Clear's live frame does not replace a cached root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearDuringGetterRetainsCachedRootWhenSentinelBecomesNextObject()
    {
        ProbeRoot? first = null;
        var replacement = new ProbeRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => first ??= args.Instance as ProbeRoot,
        });
        var type = writer.SchemaContext.GetXamlType(typeof(ProbeRoot));
        writer.WriteStartObject(type);
        WriteExtension(writer, type.GetMember(nameof(ProbeRoot.Provider)), typeof(ProviderExtension));
        var retained = first!.Provider!;
        first.ReturnedValue = replacement;
        first.OnGet = writer.Clear;
        XamlMember member = new(typeof(ProbeRoot).GetProperty(nameof(ProbeRoot.Value))!, writer.SchemaContext);
        writer.WriteStartMember(member);
        writer.WriteGetObject();
        writer.WriteStartObject(type);
        WriteExtension(writer, type.GetMember(nameof(ProbeRoot.Provider)), typeof(ProviderExtension));
        writer.WriteEndObject();

        await Assert.That(writer.Result).IsSameReferenceAs(replacement);
        await Assert.That(retained.RootObject).IsSameReferenceAs(first);
        await Assert.That(replacement.Provider!.RootObject).IsSameReferenceAs(first);
    }

    /// <summary>A null root read after reentrant Clear does not prevent a later root from being cached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearDuringFirstBeginInitDoesNotCacheNull()
    {
        var root = new ClearingRoot();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { RootObjectInstance = root });
        root.OnBegin = writer.Clear;
        var type = writer.SchemaContext.GetXamlType(typeof(ClearingRoot));
        writer.WriteStartObject(type);
        await Assert.That(root.BeginCount).IsEqualTo(1);
        await Assert.That(root.ConnectionCount).IsEqualTo(0);

        writer.WriteStartObject(type);
        await Assert.That(root.BeginCount).IsEqualTo(BothBeginCalls);
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        writer.WriteEndObject();
        await Assert.That(writer.Result).IsSameReferenceAs(root);
    }

    /// <summary>A markup-extension reparse reads the root from its saved stack after Clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReparseUsesSavedRootInsteadOfParentCachedRoot()
    {
        ProbeRoot? first = null;
        var observations = new List<object?>();
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            AfterBeginInitHandler = (_, args) => first ??= args.Instance as ProbeRoot,
        });
        var rootType = writer.SchemaContext.GetXamlType(typeof(ProbeRoot));
        var extensionType = writer.SchemaContext.GetXamlType(typeof(ReparseRootExtension));
        writer.WriteStartObject(rootType);
        WriteExtension(writer, rootType.GetMember(nameof(ProbeRoot.Provider)), typeof(ProviderExtension));
        writer.Clear();

        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(ProbeRoot.Resolved)));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(ReparseRootExtension.Observations)));
        writer.WriteValue(observations);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteStartMember(rootType.GetMember(nameof(ProbeRoot.Child)));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(LaterName);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();

        var second = (ProbeRoot)writer.Result;
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Child).IsNotNull();
        await Assert.That(observations.Count).IsEqualTo(ReparseEvaluations);
        await Assert.That(observations[0]).IsSameReferenceAs(first);
        await Assert.That(observations[1]).IsSameReferenceAs(second);
        await Assert.That(second.Resolved).IsSameReferenceAs(second);
    }

    /// <summary>Writes a root that captures the root service and optionally its writer factory.</summary>
    /// <param name="writer">The writer being exercised.</param>
    /// <param name="captureFactory">Whether to capture a saved-context writer factory.</param>
    /// <returns>The constructed root.</returns>
    private static ProbeRoot WriteProbeRoot(XamlObjectWriter writer, bool captureFactory = false)
    {
        var type = writer.SchemaContext.GetXamlType(typeof(ProbeRoot));
        writer.WriteStartObject(type);
        WriteExtension(writer, type.GetMember(nameof(ProbeRoot.Provider)), typeof(ProviderExtension));
        if (captureFactory)
        {
            WriteExtension(writer, type.GetMember(nameof(ProbeRoot.Factory)), typeof(FactoryExtension));
        }

        writer.WriteEndObject();
        return (ProbeRoot)writer.Result;
    }

    /// <summary>Writes a markup extension as a member value.</summary>
    /// <param name="writer">The writer being exercised.</param>
    /// <param name="member">The destination member.</param>
    /// <param name="extensionType">The extension type.</param>
    private static void WriteExtension(XamlObjectWriter writer, XamlMember member, Type extensionType)
    {
        writer.WriteStartMember(member);
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(extensionType));
        writer.WriteEndObject();
        writer.WriteEndMember();
    }

    /// <summary>A root whose getter can reenter its writer.</summary>
    public sealed class ProbeRoot
    {
        /// <summary>Gets or sets the retained root service.</summary>
        public IRootObjectProvider? Provider { get; set; }

        /// <summary>Gets or sets the captured child writer factory.</summary>
        public IXamlObjectWriterFactory? Factory { get; set; }

        /// <summary>Gets or sets the value assigned after a forward-name fixup.</summary>
        public object? Resolved { get; set; }

        /// <summary>Gets or sets the named child used to complete a fixup.</summary>
        public ProbeRoot? Child { get; set; }

        /// <summary>Gets or sets the getter callback.</summary>
        public Action? OnGet { get; set; }

        /// <summary>Gets or sets the getter's return value.</summary>
        public object? ReturnedValue { get; set; }

        /// <summary>Gets the supplied object after invoking the callback.</summary>
        public object? Value
        {
            get
            {
                OnGet?.Invoke();
                return ReturnedValue;
            }
        }
    }

    /// <summary>Returns the root service without reading its root.</summary>
    public sealed class ProviderExtension : MarkupExtension
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => serviceProvider.GetService(typeof(IRootObjectProvider))!;
    }

    /// <summary>Captures a saved-context writer factory.</summary>
    public sealed class FactoryExtension : MarkupExtension
    {
        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => serviceProvider.GetService(typeof(IXamlObjectWriterFactory))!;
    }

    /// <summary>Records root identity before and after a forward-name reparse.</summary>
    public sealed class ReparseRootExtension : MarkupExtension
    {
        /// <summary>Gets or sets the observed root identities.</summary>
        public object? Observations { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            var root = ((IRootObjectProvider)serviceProvider.GetService(typeof(IRootObjectProvider))!).RootObject;
            ((List<object?>)Observations!).Add(root);
            var names = (IXamlNameResolver)serviceProvider.GetService(typeof(IXamlNameResolver))!;
            return names.Resolve(LaterName) is null ? names.GetFixupToken([LaterName], false) : root;
        }
    }

    /// <summary>A supplied root that can clear its writer during initialization.</summary>
    public sealed class ClearingRoot : ISupportInitialize, IComponentConnector
    {
        /// <summary>Gets or sets the one-shot begin callback.</summary>
        public Action? OnBegin { get; set; }

        /// <summary>Gets the number of initialization starts.</summary>
        public int BeginCount { get; private set; }

        /// <summary>Gets the number of automatic connections.</summary>
        public int ConnectionCount { get; private set; }

        /// <inheritdoc/>
        public void BeginInit()
        {
            BeginCount++;
            var callback = OnBegin;
            OnBegin = null;
            callback?.Invoke();
        }

        /// <inheritdoc/>
        public void EndInit()
        {
        }

        /// <inheritdoc/>
        public void Connect(int connectionId, object target) => ConnectionCount++;

        /// <inheritdoc/>
        public void InitializeComponent()
        {
        }
    }
}

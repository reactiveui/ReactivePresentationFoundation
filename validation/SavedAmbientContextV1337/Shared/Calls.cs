using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using XamlReader = System.Xaml.XamlReader;

namespace SavedAmbientContextV1337;

public static class Calls
{
    private static readonly XamlSchemaContext Schema = new();
    private static readonly XamlType OwnerType = Schema.GetXamlType(typeof(Owner));
    private static readonly XamlMember Ambient = OwnerType.GetMember(nameof(Owner.Ambient));
    private static readonly XamlMember Other = OwnerType.GetMember(nameof(Owner.Other));
    private static readonly List<string> Passed = new();

    // A public library entry point supports the repository's existing runtime hosts.
    public static string Run()
    {
        Passed.Clear();
        FactoryLifetime();
        ScalarCapture();
        DeferredCapture();
        QueryRules();
        InFlight();
        CeilingsAndFirst();
        CaptureRequestSnapshots();
        BoundaryAndIsolation();
        RetainedScalarProvider();
        SettingsAndUri();
        UnrelatedAndAttachable();
        InitializationShapes();
        DeferredReaderLifetime();
        ReceiverCapture();
        DelayedReplay();
        EmptyAmbientAndServices();
        HandledMarkupReceiver();
        NullConverterInstance();
        return string.Join("\n", Passed);
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Passed.Add(label);
    }

    private static void Probe(XamlObjectWriter writer, Action<IServiceProvider> action)
    {
        ProbeExtension.Action = action;
        try
        {
            writer.WriteStartObject(Schema.GetXamlType(typeof(ProbeExtension)));
            writer.WriteEndObject();
        }
        finally { ProbeExtension.Action = null; }
    }

    private static IAmbientProvider AmbientService(IServiceProvider services) => (IAmbientProvider)services.GetService(typeof(IAmbientProvider));
    private static IXamlObjectWriterFactory Factory(IServiceProvider services) => (IXamlObjectWriterFactory)services.GetService(typeof(IXamlObjectWriterFactory));
    private static object[] Values(IServiceProvider services, bool live = false) => AmbientService(services).GetAllAmbientValues(null, live, null, Ambient).Select(v => v.Value).ToArray();

    private static void BeginOwner(XamlObjectWriter writer)
    {
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Payload)));
    }

    private static IXamlObjectWriterFactory Capture(XamlObjectWriter writer)
    {
        IXamlObjectWriterFactory result = null;
        Probe(writer, s => result = Factory(s));
        return result;
    }

    private static void FinishOwner(XamlObjectWriter writer)
    {
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    private static void AssertSaved(IXamlObjectWriterFactory factory, object expected, string label)
    {
        using var child = factory.GetXamlObjectWriter(null);
        Probe(child, services =>
        {
            Check(Values(services).SequenceEqual(new[] { expected }), label);
            Check(Values(services, true).Length == 0, label + ":live");
        });
    }

    private static void FactoryLifetime()
    {
        var owner = new Owner { Value = new object() };
        var parent = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        parent.WriteNamespace(new("urn:original", "p"));
        BeginOwner(parent);
        var factory = Capture(parent);
        FinishOwner(parent);
        AssertSaved(factory, owner.Value, "completed-parent");
        parent.Clear();
        AssertSaved(factory, owner.Value, "cleared-parent");
        BeginOwner(parent);
        Capture(parent);
        FinishOwner(parent);
        ((IDisposable)parent).Dispose();
        owner.Value = new object();
        AssertSaved(factory, owner.Value, "disposed-parent-mutated-owner");

        using var sibling = factory.GetXamlObjectWriter(null);
        using var child = factory.GetXamlObjectWriter(null);
        IXamlObjectWriterFactory nested = null;
        Probe(child, services =>
        {
            Check(((IXamlNamespaceResolver)services.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:original", "namespace-inherited");
            nested = Factory(services);
        });
        child.Clear();
        IServiceProvider retainedChild = null;
        Probe(child, s => retainedChild = s);
        child.Clear();
        Check(!AmbientService(retainedChild).GetAllAmbientValues(new XamlType[] { null }, false, null, Ambient).Any(), "retained-child-provider-null-ceiling-stops-at-isolation");
        child.WriteNamespace(new("urn:shadow", "p"));
        Probe(child, services => Check(((IXamlNamespaceResolver)services.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:shadow", "namespace-local"));
        child.Clear();
        Probe(child, services => Check(((IXamlNamespaceResolver)services.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:original", "namespace-clear-baseline"));
        ((IDisposable)child).Dispose();
        AssertSaved(nested, owner.Value, "nested-after-child-dispose-no-duplicate");
        Probe(sibling, services => Check(Values(services).Single() == owner.Value, "sibling-unaffected"));

        owner.Available = false;
        AssertSavedAbsent(factory, "availability-after-capture");
        owner.Available = true;
        owner.Value = null;
        AssertSaved(factory, null, "null-value-retained");

        var retained = CaptureWeak(out var weakWriter, out var weakExtension);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Check(!weakWriter.IsAlive && !weakExtension.IsAlive, "factory-does-not-retain-writer-or-current-extension");
        GC.KeepAlive(retained);
    }

    private static void AssertSavedAbsent(IXamlObjectWriterFactory factory, string label)
    {
        using var child = factory.GetXamlObjectWriter(null);
        Probe(child, s => Check(Values(s).Length == 0, label));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IXamlObjectWriterFactory CaptureWeak(out WeakReference writerReference, out WeakReference extensionReference)
    {
        var writer = new XamlObjectWriter(Schema);
        writerReference = new(writer);
        BeginOwner(writer);
        IXamlObjectWriterFactory factory = null;
        WeakReference extension = null;
        ProbeExtension.InstanceAction = item => extension = new(item);
        try { Probe(writer, s => factory = Factory(s)); }
        finally { ProbeExtension.InstanceAction = null; }
        extensionReference = extension;
        FinishOwner(writer);
        ((IDisposable)writer).Dispose();
        return factory;
    }

    private static void ScalarCapture()
    {
        var owner = new Owner { Value = new object() };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Converted)));
        writer.WriteValue("capture");
        writer.WriteEndMember();
        writer.WriteEndObject();
        var factory = CapturingConverter.Captured;
        CapturingConverter.Captured = null;
        AssertSaved(factory, owner.Value, "scalar-owner-retained");
    }

    private static void DeferredCapture()
    {
        var owner = new Owner { Value = new object() };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Deferred)));
        writer.WriteStartObject(Schema.GetXamlType(typeof(Payload)));
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        AssertSaved((IXamlObjectWriterFactory)owner.Deferred, owner.Value, "loader-owner-retained");
    }

    private static void QueryRules()
    {
        var owner = new Owner { Value = "ambient", OtherValue = "other" };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        BeginOwner(writer);
        Probe(writer, services =>
        {
            var ambient = AmbientService(services);
            owner.Events.Clear();
            var all = ambient.GetAllAmbientValues(null, false, new[] { OwnerType, OwnerType }, Ambient, Ambient, Other).ToArray();
            Check(all.Select(v => v.Value).SequenceEqual(new object[] { owner, owner, "ambient", "ambient", "other" }), "ordered-types-properties-duplicates");
            Check(owner.Events.SequenceEqual(new[] { "available:Ambient", "get:Ambient", "available:Ambient", "get:Ambient", "available:Other", "get:Other" }), "availability-getter-order");
            owner.Events.Clear();
            Check(ambient.GetFirstAmbientValue(null, Ambient, Other).Value.Equals("ambient"), "first-value");
            Check(owner.Events.Count == 4, "first-finishes-matching-frame");
            owner.Events.Clear();
            var eager = ambient.GetAllAmbientValues(null, Ambient);
            Check(owner.Events.Count == 2, "getall-eager");
            GC.KeepAlive(eager);
            owner.Available = false;
            owner.Events.Clear();
            Check(Values(services).Length == 0 && owner.Events.SequenceEqual(new[] { "available:Ambient" }), "unavailable-no-getter");
            owner.Available = true;
            Check(ambient.GetAllAmbientValues(OwnerType).Single() == owner, "ambient-type-only");
            Check(ambient.GetFirstAmbientValue(OwnerType) == owner, "ambient-first-type-only");
            Check(ambient.GetAllAmbientValues(null, false, new[] { Schema.GetXamlType(typeof(object)) }, Array.Empty<XamlMember>()).Single().Value == owner, "mixed-nonambient-type-allowed");
            Check(ambient.GetAllAmbientValues(null, false, new OnceTypes(new[] { OwnerType, Schema.GetXamlType(typeof(object)) }), Ambient).Select(v => v.Value).SequenceEqual(new object[] { owner, owner, "ambient" }), "mixed-requested-types-single-frame-single-enumeration");
            Expect<ArgumentException>(() => ambient.GetAllAmbientValues(Schema.GetXamlType(typeof(object))), "types", "type-nonambient-invalid");
            Expect<ArgumentNullException>(() => ambient.GetAllAmbientValues((XamlType[])null), "types", "types-null");
            Expect<ArgumentException>(() => ambient.GetFirstAmbientValue(new XamlType[] { null }), null, "type-entry-null");
            Expect<ArgumentNullException>(() => ambient.GetFirstAmbientValue(null, (XamlMember[])null), "properties", "properties-null");
            Expect<ArgumentException>(() => ambient.GetAllAmbientValues(null, new XamlMember[] { null }), null, "property-entry-null");
            Expect<ArgumentException>(() => ambient.GetFirstAmbientValue(null, OwnerType.GetMember(nameof(Owner.Payload))), "properties", "property-nonambient-invalid");
        });
        FinishOwner(writer);
    }

    private static void Expect<T>(Action action, string parameter, string label) where T : ArgumentException
    {
        try { action(); }
        catch (T error) { Check(error.GetType() == typeof(T) && error.ParamName == parameter, label); return; }
        throw new InvalidOperationException(label + ": no exception");
    }

    private static void InFlight()
    {
        var owner = new Owner();
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(Ambient);
        writer.WriteStartObject(Schema.GetXamlType(typeof(Payload)));
        writer.WriteStartMember(Schema.GetXamlType(typeof(Payload)).GetMember(nameof(Payload.Value)));
        Probe(writer, s =>
        {
            owner.Events.Clear();
            Check(Values(s).Single() is Payload && owner.Events.Count == 0, "bottom-up-no-getter-or-availability");
        });
        writer.WriteEndMember(); writer.WriteEndObject(); writer.WriteEndMember(); writer.WriteEndObject();

        writer.Clear();
        writer.WriteStartObject(OwnerType); writer.WriteStartMember(Ambient);
        Probe(writer, s =>
        {
            owner.Events.Clear();
            Check(Values(s).Length == 0 && owner.Events.Count == 0, "extension-self-suppressed");
        });
        writer.WriteEndMember(); writer.WriteEndObject();
    }

    private static void CeilingsAndFirst()
    {
        var outer = new Owner { Value = "outer" };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = outer });
        BeginOwner(writer);
        var derived = Schema.GetXamlType(typeof(DerivedOwner));
        writer.WriteStartObject(derived);
        writer.WriteStartMember(Ambient); writer.WriteValue("inner"); writer.WriteEndMember();
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Payload)));
        IXamlObjectWriterFactory saved = null;
        Probe(writer, services =>
        {
            var ambient = AmbientService(services);
            Check(ambient.GetAllAmbientValues(new[] { OwnerType }, Ambient).Select(v => v.Value).SequenceEqual(new object[] { "inner", "outer" }), "base-ceiling-does-not-stop-derived");
            Check(ambient.GetAllAmbientValues(new[] { derived }, Ambient).Select(v => v.Value).SequenceEqual(new object[] { "inner" }), "exact-ceiling-includes-matching-frame");
            outer.Events.Clear();
            Check(ambient.GetFirstAmbientValue(null, Ambient, Other).Value.Equals("inner") && outer.Events.Count == 0, "first-does-not-touch-outer");
            saved = Factory(services);
        });
        writer.WriteEndMember(); writer.WriteEndObject(); FinishOwner(writer);
        using var child = saved.GetXamlObjectWriter(null);
        Probe(child, s => Check(AmbientService(s).GetAllAmbientValues(new[] { derived }, Ambient).Count() == 1, "saved-exact-ceiling"));
    }

    private static void CaptureRequestSnapshots()
    {
        using var writer = new XamlObjectWriter(Schema);
        writer.WriteNamespace(new("urn:first", "p"));
        BeginOwner(writer);
        IXamlObjectWriterFactory first = null;
        IXamlObjectWriterFactory second = null;
        object original = null;
        Probe(writer, s =>
        {
            original = ((IProvideValueTarget)s.GetService(typeof(IProvideValueTarget))).TargetObject;
            first = Factory(s);
            second = Factory(s);
            Check(!ReferenceEquals(first, second), "factory-created-per-request");
        });
        FinishOwner(writer);
        writer.Clear();
        writer.WriteNamespace(new("urn:replacement", "p"));
        BeginOwner(writer);
        var replacement = Capture(writer);
        FinishOwner(writer);
        using var oldChild = first.GetXamlObjectWriter(null);
        Probe(oldChild, s =>
        {
            Check(ReferenceEquals(AmbientService(s).GetFirstAmbientValue(OwnerType), original), "parent-reuse-does-not-retarget-factory");
            Check(((IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:first", "old-factory-namespace-snapshot");
        });
        using var newChild = replacement.GetXamlObjectWriter(null);
        Probe(newChild, s =>
        {
            Check(!ReferenceEquals(AmbientService(s).GetFirstAmbientValue(OwnerType), original), "new-factory-replacement-owner");
            Check(((IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:replacement", "new-factory-namespace-snapshot");
        });
    }

    private static void BoundaryAndIsolation()
    {
        var outer = new Owner { Value = "saved", ThrowOnGet = true };
        using var parent = new XamlObjectWriter(Schema, new() { RootObjectInstance = outer });
        BeginOwner(parent);
        var factory = Capture(parent);
        FinishOwner(parent);
        using var child = factory.GetXamlObjectWriter(null);
        child.WriteStartObject(OwnerType);
        child.WriteStartMember(Ambient); child.WriteValue("local"); child.WriteEndMember();
        child.WriteStartMember(OwnerType.GetMember(nameof(Owner.Payload)));
        IXamlObjectWriterFactory nested = null;
        Probe(child, s =>
        {
            var ambient = AmbientService(s);
            Check(ambient.GetFirstAmbientValue(null, Ambient).Value.Equals("local"), "first-throwing-outer-not-visited");
            Check(ambient.GetAllAmbientValues(new[] { OwnerType }, Ambient).Single().Value.Equals("local"), "live-ceiling-stops-before-saved");
            Check(Values(s, true).SequenceEqual(new object[] { "local" }), "live-boundary-excludes-saved-prefix");
            // Canonical mixed queries enumerate requested types once per visited frame.
            var restarted = false;
            try
            {
                ambient.GetAllAmbientValues(null, false, new OnceTypes(new[] { OwnerType }), Array.Empty<XamlMember>()).ToArray();
            }
            catch (InvalidOperationException error) when (error.Message == "type enumerable restarted") { restarted = true; }
            Check(restarted, "mixed-requested-types-nonrestartable-rejected-across-frames");
            nested = Factory(s);
        });
        FinishOwner(child);
        outer.ThrowOnGet = false;
        child.Clear();
        using var descendant = nested.GetXamlObjectWriter(null);
        Probe(descendant, s => Check(Values(s).SequenceEqual(new object[] { "local", "saved" }), "nested-before-clear-keeps-local-ancestry"));
        Probe(child, s =>
        {
            var ceilings = new OnceTypes(new XamlType[] { null, OwnerType });
            Check(!AmbientService(s).GetAllAmbientValues(ceilings, Ambient).Any(), "null-ceiling-stops-saved-isolation-single-enumeration");
        });

        // Capture while an ambient member has an ordinary object under construction.
        using var inFlight = new XamlObjectWriter(Schema);
        inFlight.WriteStartObject(OwnerType); inFlight.WriteStartMember(Ambient);
        inFlight.WriteStartObject(Schema.GetXamlType(typeof(Payload)));
        inFlight.WriteStartMember(Schema.GetXamlType(typeof(Payload)).GetMember(nameof(Payload.Value)));
        var savedBottomUp = Capture(inFlight);
        inFlight.WriteEndMember(); inFlight.WriteEndObject(); inFlight.WriteEndMember(); inFlight.WriteEndObject();
        using var bottomChild = savedBottomUp.GetXamlObjectWriter(null);
        Probe(bottomChild, s => Check(Values(s).Single() is Payload, "saved-bottom-up-shape"));

        using var separatorParent = new XamlObjectWriter(Schema);
        separatorParent.WriteStartObject(OwnerType); separatorParent.WriteStartMember(Ambient);
        var separatorFactory = Capture(separatorParent);
        separatorParent.WriteEndMember(); separatorParent.WriteEndObject();
        using var separatorChild = separatorFactory.GetXamlObjectWriter(null);
        separatorChild.WriteStartObject(Schema.GetXamlType(typeof(Payload)));
        separatorChild.WriteStartMember(Schema.GetXamlType(typeof(Payload)).GetMember(nameof(Payload.Value)));
        Probe(separatorChild, s => Check(Values(s).Single() == null, "separator-prevents-child-root-inflight-leak"));
        separatorChild.WriteEndMember(); separatorChild.WriteEndObject();
    }

    private static void RetainedScalarProvider()
    {
        using var writer = new XamlObjectWriter(Schema);
        writer.WriteNamespace(new("urn:retained-first", "p"));
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Converted)));
        writer.WriteValue("capture"); writer.WriteEndMember();
        var provider = CapturingConverter.Provider;
        Check(Values(provider).Length == 0, "retained-scalar-provider-current-owner-excluded");
        var factory = Factory(provider);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Payload)));
        var duringPayload = Factory(provider);
        writer.WriteEndMember(); writer.WriteEndObject();
        AssertSavedAbsent(factory, "retained-provider-factory-clears-logical-current-owner");
        AssertSavedAbsent(duringPayload, "retained-provider-second-request-current-owner-excluded");
        writer.Clear();
        Check(Values(provider).Length == 0, "retained-scalar-provider-after-clear");
        writer.WriteNamespace(new("urn:retained-second", "p"));
        var afterNamespaceChange = Factory(provider);
        using (var beforeChild = factory.GetXamlObjectWriter(null))
            Probe(beforeChild, s => Check(((IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:retained-first", "retained-provider-earlier-request-namespace-snapshot"));
        using (var afterChild = afterNamespaceChange.GetXamlObjectWriter(null))
            Probe(afterChild, s => Check(((IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver))).GetNamespace("p") == "urn:retained-second", "retained-provider-later-request-namespace-snapshot"));
        ((IDisposable)writer).Dispose();
        Check(Values(provider).Length == 0, "retained-scalar-provider-after-dispose");
        CapturingConverter.Provider = null;
        CapturingConverter.Captured = null;
    }

    private static void SettingsAndUri()
    {
        var original = new Uri("https://example.test/original/");
        var context = new Uri("https://example.test/context/");
        using var writer = new XamlObjectWriter(Schema, new() { SourceBamlUri = original });
        BeginOwner(writer);
        IXamlObjectWriterFactory factory = null;
        Probe(writer, s =>
        {
            ((IUriContext)s.GetService(typeof(IUriContext))).BaseUri = context;
            factory = Factory(s);
        });
        FinishOwner(writer);
        var first = factory.GetParentSettings();
        var second = factory.GetParentSettings();
        first.SourceBamlUri = new Uri("https://example.test/mutated/");
        Check(second.SourceBamlUri == original, "parent-settings-independent-of-context-uri-and-returned-copy");
        using var child = factory.GetXamlObjectWriter(new() { SourceBamlUri = new Uri("https://example.test/supplied/") });
        Probe(child, s => Check(((IUriContext)s.GetService(typeof(IUriContext))).BaseUri == context, "captured-base-uri-independent-of-child-settings"));
    }

    private static void EmptyAmbientAndServices()
    {
        using var writer = new XamlObjectWriter(Schema);
        writer.WriteNamespace(new(XamlLanguage.Xaml2006Namespace, "x"));
        Probe(writer, s =>
        {
            var ambient = AmbientService(s);
            Check(ambient.GetFirstAmbientValue(null, Ambient) == null, "root-first-property-no-owner");
            Check(ambient.GetFirstAmbientValue(OwnerType) == null, "root-first-type-no-owner");
            Check(s.GetService(typeof(IDisposable)) == null, "unknown-service-is-null");
            Expect<ArgumentNullException>(() => s.GetService(null), "serviceType", "null-service-type");
            var namespaces = (IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver));
            Check(namespaces.GetNamespace("missing") == null, "namespace-missing-is-null");
            Check(namespaces.GetNamespacePrefixes().Any(p => p.Prefix == "x" && p.Namespace == XamlLanguage.Xaml2006Namespace), "namespace-prefix-enumeration");
            var types = (IXamlTypeResolver)s.GetService(typeof(IXamlTypeResolver));
            Check(types.Resolve("x:String") == typeof(string), "service-resolves-qualified-language-type");
            var names = (IXamlNameResolver)s.GetService(typeof(IXamlNameResolver));
            Check(!names.GetAllNamesAndValuesInScope().Any(), "root-probe-has-no-registered-names");
            Check(names.GetFixupToken(new[] { "unassigned" }) != null, "default-fixup-token-created");
            Check(names.GetFixupToken(new[] { "unassigned" }, true) != null, "direct-fixup-token-created");
        });
    }

    private static void UnrelatedAndAttachable()
    {
        var unrelatedType = Schema.GetXamlType(typeof(UnrelatedOwner));
        var member = unrelatedType.GetMember(nameof(UnrelatedOwner.Ambient));
        using var writer = new XamlObjectWriter(Schema);
        writer.WriteStartObject(unrelatedType);
        writer.WriteStartMember(unrelatedType.GetMember(nameof(UnrelatedOwner.Payload)));
        Probe(writer, s =>
        {
            Check(AmbientService(s).GetAllAmbientValues(null, member).Single().Value.Equals("unrelated"), "unrelated-owner-without-queryambient");
            var attached = Schema.GetXamlType(typeof(AttachedAmbient)).GetAttachableMember("Value");
            Check(attached != null && attached.IsAmbient, "attachable-fixture-is-ambient");
            Check(!AmbientService(s).GetAllAmbientValues(null, attached).Any(), "attachable-declaring-type-not-target-type");
            var unknown = new XamlMember("Missing", unrelatedType, false);
            Expect<ArgumentException>(() => AmbientService(s).GetFirstAmbientValue(null, unknown), "properties", "unknown-property-validation-before-traversal");
        });
        writer.WriteEndMember(); writer.WriteEndObject();
    }

    private static void InitializationShapes()
    {
        var owner = new Owner { Value = "getter" };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(OwnerType); writer.WriteStartMember(Ambient);
        var usable = Schema.GetXamlType(typeof(UsablePayload));
        writer.WriteStartObject(usable);
        writer.WriteStartMember(usable.GetMember(nameof(UsablePayload.Value)));
        Probe(writer, s =>
        {
            owner.Events.Clear();
            Check(Values(s).Single().Equals("getter") && owner.Events.SequenceEqual(new[] { "available:Ambient", "get:Ambient" }), "usable-during-initialization-uses-getter");
        });
        writer.WriteEndMember(); writer.WriteEndObject(); writer.WriteEndMember(); writer.WriteEndObject();

        using var initialization = new XamlObjectWriter(Schema);
        BeginOwner(initialization);
        var type = Schema.GetXamlType(typeof(InitializationValue));
        initialization.WriteStartObject(type);
        initialization.WriteStartMember(XamlLanguage.Initialization);
        InitializationConverter.Action = s =>
        {
            var ambient = AmbientService(s);
            Check(!ambient.GetAllAmbientValues(new[] { type }, Ambient).Any(), "null-instance-ceiling-stops-before-outer-owner");
            Check(Values(s).Length == 1, "initialization-scalar-keeps-destination-ancestry");
            Check(!ambient.GetAllAmbientValues(new[] { type }, false, new[] { type }, Array.Empty<XamlMember>()).Any(), "mixed-query-matching-uninitialized-type-has-no-instance");
            InitializationConverter.Captured = Factory(s);
        };
        try { initialization.WriteValue("initialize"); initialization.WriteEndMember(); }
        finally { InitializationConverter.Action = null; }
        initialization.WriteEndObject(); FinishOwner(initialization);
        using var captured = InitializationConverter.Captured.GetXamlObjectWriter(null);
        Probe(captured, s => Check(Values(s).Length == 1, "initialization-factory-retains-outer-owner"));
        InitializationConverter.Captured = null;
    }

    private static void DeferredReaderLifetime()
    {
        var factory = CaptureDeferredWeak(out var reader, out var writer);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Check(!reader.IsAlive && !writer.IsAlive, "deferred-factory-does-not-retain-reader-or-writer");
        using var child = factory.GetXamlObjectWriter(null);
        Probe(child, s => Check(Values(s).Single().Equals("retained-owner"), "deferred-factory-keeps-intended-owner-alive"));
        GC.KeepAlive(factory);
    }

    private static void ReceiverCapture()
    {
        var type = Schema.GetXamlType(typeof(ReceiverOwner));
        var owner = new ReceiverOwner { Value = "receiver-owner" };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(ReceiverOwner.Converted)));
        writer.WriteValue("receiver"); writer.WriteEndMember(); writer.WriteEndObject();
        AssertSaved(owner.Captured, owner.Value, "typeconverter-receiver-retains-destination-owner");
    }

    private static void DelayedReplay()
    {
        ReplayExtension.Calls = 0;
        ReplayExtension.Captured = null;
        ReplayExtension.ReplayedOwner = null;
        var rootType = Schema.GetXamlType(typeof(ReplayRoot));
        var originalUri = new Uri("https://example.test/replay-original/");
        var replayUri = new Uri("https://example.test/replay-local/");
        IServiceProvider replayProvider = null;
        using var writer = new XamlObjectWriter(Schema, new() { SourceBamlUri = originalUri });
        writer.WriteNamespace(new("urn:replay", "p"));
        ReplayExtension.ReplayAction = s =>
        {
            replayProvider = s;
            Check(Values(s).Single().Equals("replay-local"), "replay-property-query-retains-original-owner");
            var uri = (IUriContext)s.GetService(typeof(IUriContext));
            Check(uri.BaseUri == originalUri, "replay-base-uri-captured");
            uri.BaseUri = replayUri;
            Check(uri.BaseUri == replayUri, "replay-base-uri-mutable");
            var namespaces = (IXamlNamespaceResolver)s.GetService(typeof(IXamlNamespaceResolver));
            Check(namespaces.GetNamespace("p") == "urn:replay", "replay-namespace-lookup");
            Check(namespaces.GetNamespacePrefixes().Any(p => p.Prefix == "p" && p.Namespace == "urn:replay"), "replay-namespace-enumeration");
            Check(((IXamlNameResolver)s.GetService(typeof(IXamlNameResolver))).GetAllNamesAndValuesInScope().Any(p => p.Key == "later"), "replay-enumerates-resolved-name");
        };
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(XamlLanguage.Base);
        writer.WriteValue(originalUri.AbsoluteUri);
        writer.WriteEndMember();
        writer.WriteStartMember(rootType.GetMember(nameof(ReplayRoot.Items)));
        writer.WriteGetObject(); writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(Ambient); writer.WriteValue("replay-local"); writer.WriteEndMember();
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Payload)));
        writer.WriteStartObject(Schema.GetXamlType(typeof(ReplayExtension))); writer.WriteEndObject();
        writer.WriteEndMember(); writer.WriteEndObject();
        writer.WriteStartObject(Schema.GetXamlType(typeof(Payload)));
        writer.WriteStartMember(XamlLanguage.Name); writer.WriteValue("later"); writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember(); writer.WriteEndObject(); writer.WriteEndMember(); writer.WriteEndObject();
        ReplayExtension.ReplayAction = null;
        Check(ReplayExtension.Calls == 2 && ReplayExtension.ReplayedOwner is Owner, "name-fixup-replays-providevalue-with-original-owner");
        Check(((IUriContext)replayProvider.GetService(typeof(IUriContext))).BaseUri == replayUri, "retained-replay-uri-after-completion");
        AssertSaved(ReplayExtension.Captured, "replay-local", "name-fixup-replay-factory-captures-original-owner");
        using (var child = ReplayExtension.Captured.GetXamlObjectWriter(null))
            Probe(child, s => Check(((IUriContext)s.GetService(typeof(IUriContext))).BaseUri == replayUri, "replay-factory-inherits-updated-context-uri"));
        ReplayExtension.Captured = null;
        ReplayExtension.ReplayedOwner = null;
    }

    private static void HandledMarkupReceiver()
    {
        HandledExtension.Provides = 0;
        var owner = new MarkupReceiverOwner { Value = "handled-markup-owner" };
        var type = Schema.GetXamlType(typeof(MarkupReceiverOwner));
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(type);
        writer.WriteStartMember(type.GetMember(nameof(Owner.Payload)));
        writer.WriteStartObject(Schema.GetXamlType(typeof(HandledExtension)));
        writer.WriteEndObject(); writer.WriteEndMember(); writer.WriteEndObject();
        Check(owner.Calls == 1 && HandledExtension.Provides == 0 && ReferenceEquals(owner.Payload, owner.Assigned)
            && owner.ValidTarget,
            "handled-markup-receiver-assigns-without-providevalue");
        AssertSaved(owner.Captured, owner.Value, "handled-markup-receiver-factory-retains-owner");
    }

    private static void NullConverterInstance()
    {
        var owner = new NullConverterOwner();
        var member = new NullConverterMember(Schema);
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writer.WriteStartObject(Schema.GetXamlType(typeof(NullConverterOwner)));
        writer.WriteStartMember(member);
        writer.WriteValue("unchanged-input"); writer.WriteEndMember(); writer.WriteEndObject();
        Check(member.Descriptor.ConverterType == typeof(CapturingConverter) && member.Descriptor.Creates > 0
            && owner.Value is string value && value == "unchanged-input" && owner.ReceiverCalls == 0,
            "null-converter-instance-preserves-input-without-receiver");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IXamlObjectWriterFactory CaptureDeferredWeak(out WeakReference reader, out WeakReference writerReference)
    {
        var owner = new Owner { Value = "retained-owner" };
        using var writer = new XamlObjectWriter(Schema, new() { RootObjectInstance = owner });
        writerReference = new(writer);
        writer.WriteStartObject(OwnerType);
        writer.WriteStartMember(OwnerType.GetMember(nameof(Owner.Deferred)));
        writer.WriteStartObject(Schema.GetXamlType(typeof(Payload))); writer.WriteEndObject();
        writer.WriteEndMember(); writer.WriteEndObject();
        reader = CapturingLoader.Reader;
        CapturingLoader.Reader = null;
        return (IXamlObjectWriterFactory)owner.Deferred;
    }
}

[Ambient]
public class Owner : IQueryAmbient
{
    public object Value;
    public object OtherValue;
    public bool Available = true;
    public bool ThrowOnGet;
    public readonly List<string> Events = new();
    [Ambient]
    public object Ambient { get { Events.Add("get:Ambient"); if (ThrowOnGet) throw new InvalidOperationException("outer getter visited"); return Value; } set => Value = value; }
    [Ambient]
    public object Other { get { Events.Add("get:Other"); return OtherValue; } set => OtherValue = value; }
    public object Payload { get; set; }
    [TypeConverter(typeof(CapturingConverter))]
    public Converted Converted { get; set; }
    [XamlDeferLoad(typeof(CapturingLoader), typeof(object))]
    public object Deferred { get; set; }
    public bool IsAmbientPropertyAvailable(string propertyName) { Events.Add("available:" + propertyName); return Available; }
}

public sealed class Payload { public object Value { get; set; } }
[UsableDuringInitialization(true)]
public sealed class UsablePayload { public object Value { get; set; } }
[TypeConverter(typeof(InitializationConverter))]
public sealed class InitializationValue { }
public sealed class InitializationConverter : TypeConverter
{
    public static Action<IServiceProvider> Action;
    public static IXamlObjectWriterFactory Captured;
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type type) => type == typeof(string);
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        Action(context);
        return new InitializationValue();
    }
}
public sealed class DerivedOwner : Owner { }
[XamlSetTypeConverter(nameof(Receive))]
public sealed class ReceiverOwner : Owner
{
    public IXamlObjectWriterFactory Captured;
    public static void Receive(object sender, XamlSetTypeConverterEventArgs args)
    {
        var owner = (ReceiverOwner)sender;
        owner.Captured = (IXamlObjectWriterFactory)args.ServiceProvider.GetService(typeof(IXamlObjectWriterFactory));
        owner.Converted = new Converted();
        args.Handled = true;
    }
}
[ContentProperty(nameof(Items))]
public sealed class ReplayRoot { public List<object> Items { get; } = new(); }
public sealed class ReplayExtension : MarkupExtension
{
    public static int Calls;
    public static object ReplayedOwner;
    public static IXamlObjectWriterFactory Captured;
    public static Action<IServiceProvider> ReplayAction;
    public override object ProvideValue(IServiceProvider services)
    {
        Calls++;
        var names = (IXamlNameResolver)services.GetService(typeof(IXamlNameResolver));
        var target = names.Resolve("later");
        if (target == null) return names.GetFixupToken(new[] { "later" }, false);
        ReplayAction?.Invoke(services);
        var ambient = (IAmbientProvider)services.GetService(typeof(IAmbientProvider));
        ReplayedOwner = ambient.GetFirstAmbientValue(new XamlSchemaContext().GetXamlType(typeof(Owner)));
        Captured = (IXamlObjectWriterFactory)services.GetService(typeof(IXamlObjectWriterFactory));
        return target;
    }
}
public sealed class Converted { }
[XamlSetMarkupExtension(nameof(Receive))]
public sealed class MarkupReceiverOwner : Owner
{
    public readonly object Assigned = new();
    public int Calls;
    public bool ValidTarget;
    public IXamlObjectWriterFactory Captured;
    public static void Receive(object sender, XamlSetMarkupExtensionEventArgs args)
    {
        var owner = (MarkupReceiverOwner)sender;
        if (args.Member.Name != nameof(Payload) || args.MarkupExtension is not HandledExtension)
            throw new InvalidOperationException("Unexpected markup receiver destination");
        owner.Calls++;
        var target = (IProvideValueTarget)args.ServiceProvider.GetService(typeof(IProvideValueTarget));
        owner.ValidTarget = ReferenceEquals(target.TargetObject, owner) && target.TargetProperty != null;
        owner.Captured = (IXamlObjectWriterFactory)args.ServiceProvider.GetService(typeof(IXamlObjectWriterFactory));
        owner.Payload = owner.Assigned;
        args.Handled = true;
    }
}
public sealed class HandledExtension : MarkupExtension
{
    public static int Provides;
    public override object ProvideValue(IServiceProvider services) { Provides++; throw new InvalidOperationException("Handled extension must not evaluate"); }
}
[XamlSetTypeConverter(nameof(Receive))]
public sealed class NullConverterOwner
{
    public object Value { get; set; }
    public int ReceiverCalls;
    public static void Receive(object sender, XamlSetTypeConverterEventArgs args) => ((NullConverterOwner)sender).ReceiverCalls++;
}
public sealed class NullConverterMember : XamlMember
{
    public readonly NullInstanceDescriptor Descriptor = new();
    public NullConverterMember(XamlSchemaContext schema) : base(typeof(NullConverterOwner).GetProperty(nameof(NullConverterOwner.Value)), schema) { }
    protected override XamlValueConverter<TypeConverter> LookupTypeConverter() => Descriptor;
}
public sealed class NullInstanceDescriptor : XamlValueConverter<TypeConverter>
{
    public int Creates;
    public NullInstanceDescriptor() : base(typeof(CapturingConverter), null) { }
    protected override TypeConverter CreateInstance() { Creates++; return null; }
}
public sealed class CapturingConverter : TypeConverter
{
    public static IXamlObjectWriterFactory Captured;
    public static IServiceProvider Provider;
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type type) => type == typeof(string);
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        Provider = context;
        Captured = (IXamlObjectWriterFactory)context.GetService(typeof(IXamlObjectWriterFactory));
        return new Converted();
    }
}

[Ambient]
public sealed class UnrelatedOwner
{
    [Ambient] public object Ambient { get; set; } = "unrelated";
    public object Payload { get; set; }
}

public static class AttachedAmbient
{
    [Ambient] public static object GetValue(UnrelatedOwner target) => "attached";
    public static void SetValue(UnrelatedOwner target, object value) { }
}

public sealed class OnceTypes : IEnumerable<XamlType>
{
    private readonly XamlType[] _types;
    private bool _enumerated;
    public OnceTypes(XamlType[] types) => _types = types;
    public IEnumerator<XamlType> GetEnumerator()
    {
        if (_enumerated) throw new InvalidOperationException("type enumerable restarted");
        _enumerated = true;
        return ((IEnumerable<XamlType>)_types).GetEnumerator();
    }
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
public sealed class CapturingLoader : XamlDeferringLoader
{
    public static WeakReference Reader;
    public override object Load(XamlReader reader, IServiceProvider services)
    {
        Reader = new(reader);
        return services.GetService(typeof(IXamlObjectWriterFactory));
    }
    public override XamlReader Save(object value, IServiceProvider services) => throw new NotSupportedException();
}
public sealed class ProbeExtension : MarkupExtension
{
    public static Action<IServiceProvider> Action;
    public static Action<ProbeExtension> InstanceAction;
    public override object ProvideValue(IServiceProvider services) { InstanceAction?.Invoke(this); Action?.Invoke(services); return null; }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the native element of a provider through the function tables of its interfaces, as the UI Automation core does, with a replaced core.</summary>
public sealed class UiaElementTests
{
    /// <summary>The index of <c>get_ProviderOptions</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int OptionsMethod = 0;

    /// <summary>The index of <c>GetPatternProvider</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PatternMethod = 1;

    /// <summary>The index of <c>GetPropertyValue</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PropertyMethod = 2;

    /// <summary>The index of <c>Navigate</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int NavigateMethod = 0;

    /// <summary>The index of <c>GetRuntimeId</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int RuntimeIdMethod = 1;

    /// <summary>The index of <c>get_BoundingRectangle</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int BoundsMethod = 2;

    /// <summary>The index of <c>GetEmbeddedFragmentRoots</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int EmbeddedMethod = 3;

    /// <summary>The index of <c>SetFocus</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int FocusMethod = 4;

    /// <summary>The index of <c>get_FragmentRoot</c> in <c>IRawElementProviderFragment</c>.</summary>
    private const int FragmentRootMethod = 5;

    /// <summary>The index of <c>ElementProviderFromPoint</c> in <c>IRawElementProviderFragmentRoot</c>.</summary>
    private const int FromPointMethod = 0;

    /// <summary>The index of <c>GetFocus</c> in <c>IRawElementProviderFragmentRoot</c>.</summary>
    private const int GetFocusMethod = 1;

    /// <summary>The index of <c>AdviseEventAdded</c> in <c>IRawElementProviderAdviseEvents</c>.</summary>
    private const int AdviseAddedMethod = 0;

    /// <summary>The index of <c>AdviseEventRemoved</c> in <c>IRawElementProviderAdviseEvents</c>.</summary>
    private const int AdviseRemovedMethod = 1;

    /// <summary>The index of <c>GetOverrideProviderForHwnd</c> in <c>IRawElementProviderHwndOverride</c>, after the four methods of <c>IRawElementProviderSimple</c>.</summary>
    private const int OverrideMethod = 4;

    /// <summary>The window handle that the tests use.</summary>
    private const nint Window = 0x4321;

    /// <summary>The screen position of the left edge of the client area.</summary>
    private const double OriginX = 100;

    /// <summary>The screen position of the top edge of the client area.</summary>
    private const double OriginY = 200;

    /// <summary>The pixels per unit.</summary>
    private const double Scale = 1.5;

    /// <summary>The identifier of the automation event that the test advises.</summary>
    private const int AdvisedEvent = 20_003;

    /// <summary>The number of references while two interfaces of one object are held.</summary>
    private const int SharedReferences = 2;

    /// <summary>The number of properties that the test advises.</summary>
    private const int AdvisedProperties = 2;

    /// <summary>The value of the control type property of a button.</summary>
    private const int ButtonControlType = 50_000;

    /// <summary>The first number of the test rectangles.</summary>
    private const double First = 1;

    /// <summary>The second number of the test rectangles.</summary>
    private const double Second = 2;

    /// <summary>The third number of the test rectangles.</summary>
    private const double Third = 3;

    /// <summary>The fourth number of the test rectangles.</summary>
    private const double Fourth = 4;

    /// <summary>Verifies that an element offers the interfaces its provider implements and no others.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ElementOffersTheInterfacesOfItsProvider()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement full = new();
        var identity = bridge.Wrap(full).Acquire(UiaElementVtables.SimpleIid);
        var fragment = UiaCalls.Query(identity, UiaElementVtables.FragmentIid);
        var root = UiaCalls.Query(identity, UiaElementVtables.RootIid);
        var advise = UiaCalls.Query(identity, UiaElementVtables.AdviseIid);
        var invoke = UiaCalls.Query(identity, UiaInvokePattern.Iid);
        var plain = bridge.Wrap(new PlainProvider()).Acquire(UiaElementVtables.SimpleIid);
        var plainFragment = UiaCalls.Query(plain, UiaElementVtables.FragmentIid);
        await Assert.That(fragment).IsNotEqualTo((nint)0);
        await Assert.That(root).IsNotEqualTo((nint)0);
        await Assert.That(advise).IsNotEqualTo((nint)0);
        await Assert.That(invoke).IsEqualTo((nint)0);
        await Assert.That(plain).IsNotEqualTo((nint)0);
        await Assert.That(plainFragment).IsEqualTo((nint)0);
    }

    /// <summary>Verifies that the provider options come from the provider and that every call is marshalled to the provider thread.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ProviderOptionsAreMarshalledToTheProviderThread()
    {
        var (bridge, _, thread) = Create();
        FakeUiaElement provider = new() { ProviderOptions = ProviderOptions.ServerSideProvider | ProviderOptions.UseComThreading };
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        var result = UiaCalls.Get(element, OptionsMethod, out int options);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(options).IsEqualTo((int)(ProviderOptions.ServerSideProvider | ProviderOptions.UseComThreading));
        await Assert.That(thread.Calls).IsEqualTo(1);
    }

    /// <summary>Verifies that property values reach the client as variants of the types UI Automation expects.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PropertyValuesBecomeVariants()
    {
        var (bridge, services, _) = Create();
        FakeUiaElement provider = new();
        provider.Properties[AutomationElementIdentifiers.NameProperty.Id] = "Save";
        provider.Properties[AutomationElementIdentifiers.IsEnabledProperty.Id] = true;
        provider.Properties[AutomationElementIdentifiers.ControlTypeProperty.Id] = ButtonControlType;
        provider.Properties[AutomationElementIdentifiers.OrientationProperty.Id] = OrientationType.Vertical;
        provider.Properties[AutomationElementIdentifiers.ProcessIdProperty.Id] = Second;
        provider.Properties[AutomationElementIdentifiers.LabeledByProperty.Id] = null;
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.NameProperty.Id)).IsEqualTo("Save");
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.IsEnabledProperty.Id) is true).IsTrue();
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.ControlTypeProperty.Id)).IsEqualTo(ButtonControlType);
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.OrientationProperty.Id)).IsEqualTo((int)OrientationType.Vertical);
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.ProcessIdProperty.Id)).IsEqualTo(Second);
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.LabeledByProperty.Id)).IsNull();
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.HelpTextProperty.Id)).IsNull();
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that the bounding rectangle and the clickable point are converted from units of the window to screen pixels.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GeometryPropertiesAreInScreenPixels()
    {
        var (bridge, services, _) = Create();
        FakeUiaElement provider = new();
        provider.FragmentRoot = provider;
        provider.Properties[AutomationElementIdentifiers.BoundingRectangleProperty.Id] = new[] { First, Second, Third, Fourth };
        provider.Properties[AutomationElementIdentifiers.ClickablePointProperty.Id] = new[] { First, Second };
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        _ = bridge.ReturnRawElementProvider(Window, 0, 0, provider);
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.BoundingRectangleProperty.Id))
            .IsEquivalentTo(new[] { OriginX + (First * Scale), OriginY + (Second * Scale), Third * Scale, Fourth * Scale });
        await Assert.That(ReadProperty(services, element, AutomationElementIdentifiers.ClickablePointProperty.Id))
            .IsEquivalentTo(new[] { OriginX + (First * Scale), OriginY + (Second * Scale) });
        await Assert.That(services.LiveArrays).IsEqualTo(0);
    }

    /// <summary>Verifies that failures of the provider become the <c>HRESULT</c>s that UI Automation reports and never cross the native boundary.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FailuresBecomeHResults()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement provider = new();
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid);
        provider.Failure = new ElementNotAvailableException();
        await Assert.That(UiaCalls.GetWith(element, PropertyMethod, 1, out UiaVariant _)).IsEqualTo(UiaConstants.ElementNotAvailable);
        provider.Failure = new ElementNotEnabledException();
        await Assert.That(UiaCalls.GetWith(element, PropertyMethod, 1, out UiaVariant _)).IsEqualTo(UiaConstants.ElementNotEnabled);
        provider.Failure = new InvalidOperationException();
        await Assert.That(UiaCalls.GetWith(element, PropertyMethod, 1, out UiaVariant _)).IsEqualTo(UiaConstants.InvalidOperation);
        provider.Failure = new ArgumentException("x");
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, 1, out nint _)).IsEqualTo(OleConstants.InvalidArgument);
        provider.Failure = new NotSupportedException();
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, 1, out nint _)).IsEqualTo(UiaConstants.NotSupported);
        provider.Failure = new IOException();
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, 1, out nint _)).IsEqualTo(UiaConstants.Failed);
    }

    /// <summary>Verifies that the native blocks live while references are held, that all interfaces share one count and that a released object can be handed out again.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NativeBlocksLiveWhileReferencesAreHeld()
    {
        var (bridge, _, _) = Create();
        var obj = bridge.Wrap(new FakeUiaElement());
        var identity = obj.Acquire(UiaElementVtables.SimpleIid);
        var fragment = UiaCalls.Query(identity, UiaElementVtables.FragmentIid);
        await Assert.That(obj.References).IsEqualTo(SharedReferences);
        await Assert.That(ComClient.Release(fragment)).IsEqualTo(1U);
        await Assert.That(ComClient.Release(identity)).IsEqualTo(0U);
        await Assert.That(obj.References).IsEqualTo(0);
        var again = obj.Acquire(UiaElementVtables.SimpleIid);
        await Assert.That(UiaCalls.Get(again, OptionsMethod, out int _)).IsEqualTo(OleConstants.Ok);
        await Assert.That(bridge.Wrap(obj.Target is UiaElement element ? element.Provider : null!)).IsSameReferenceAs(obj);
    }

    /// <summary>Verifies navigation: a neighbour gets its own native object, a missing neighbour gives a null pointer, and the pointer is of the fragment interface.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NavigateHandsOutTheNeighbour()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement parent = new();
        FakeUiaElement child = new();
        parent.Neighbours[NavigateDirection.FirstChild] = child;
        var element = bridge.Wrap(parent).Acquire(UiaElementVtables.FragmentIid);
        var result = UiaCalls.GetWith(element, NavigateMethod, (int)NavigateDirection.FirstChild, out nint found);
        var none = UiaCalls.GetWith(element, NavigateMethod, (int)NavigateDirection.NextSibling, out nint missing);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsEqualTo(bridge.Wrap(child).Acquire(UiaElementVtables.FragmentIid));
        await Assert.That(none).IsEqualTo(OleConstants.Ok);
        await Assert.That(missing).IsEqualTo((nint)0);
    }

    /// <summary>Verifies the runtime identifier, the embedded roots, the focus call and the fragment root.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task FragmentMembersReachTheProvider()
    {
        var (bridge, services, _) = Create();
        FakeUiaElement root = new();
        FakeUiaElement provider = new() { FragmentRoot = root, Embedded = { root } };
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.FragmentIid);
        await Assert.That(UiaCalls.Get(element, RuntimeIdMethod, out nint ids)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.ReadInts(services, ids)).IsEquivalentTo(provider.RuntimeId);
        await Assert.That(UiaCalls.Get(element, EmbeddedMethod, out nint embedded)).IsEqualTo(OleConstants.Ok);
        await Assert.That(services.ReadPointers(embedded)).IsEquivalentTo([bridge.Wrap(root).Acquire(UiaElementVtables.SimpleIid)]);
        await Assert.That(UiaCalls.Call(element, FocusMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(provider.Log).Contains("focus");
        await Assert.That(UiaCalls.Get(element, FragmentRootMethod, out nint found)).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsEqualTo(bridge.Wrap(root).Acquire(UiaElementVtables.RootIid));
        provider.EmbeddedMissing = true;
        await Assert.That(UiaCalls.Get(element, EmbeddedMethod, out nint none)).IsEqualTo(OleConstants.Ok);
        await Assert.That(none).IsEqualTo((nint)0);
        services.FreeArray(ids);
        services.FreeArray(embedded);
    }

    /// <summary>Verifies that the bounding rectangle of a fragment is given in screen pixels, from the position of the window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task BoundingRectangleIsInScreenPixels()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement provider = new();
        provider.FragmentRoot = provider;
        _ = bridge.ReturnRawElementProvider(Window, 0, 0, provider);
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.FragmentIid);
        await Assert.That(UiaCalls.Get(element, BoundsMethod, out UiaRect rectangle)).IsEqualTo(OleConstants.Ok);
        var bounds = provider.BoundingRectangle;
        UiaRect expected = new() { Left = OriginX + (bounds.X * Scale), Top = OriginY + (bounds.Y * Scale), Width = bounds.Width * Scale, Height = bounds.Height * Scale };
        await Assert.That(rectangle).IsEqualTo(expected);
    }

    /// <summary>Verifies hit testing: the screen point is given to the provider in units of the window, and the element and the focused element come back as fragments.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RootHitTestsInUnitsOfTheWindow()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement hit = new();
        FakeUiaElement root = new() { AtPoint = hit, Focused = hit };
        root.FragmentRoot = root;
        _ = bridge.ReturnRawElementProvider(Window, 0, 0, root);
        var element = bridge.Wrap(root).Acquire(UiaElementVtables.RootIid);
        var result = UiaCalls.GetWith(element, FromPointMethod, OriginX + (Third * Scale), OriginY + (Fourth * Scale), out var found);
        await Assert.That(result).IsEqualTo(OleConstants.Ok);
        await Assert.That(root.LastPoint).IsEqualTo(new(Third, Fourth));
        await Assert.That(found).IsEqualTo(bridge.Wrap(hit).Acquire(UiaElementVtables.FragmentIid));
        await Assert.That(UiaCalls.Get(element, GetFocusMethod, out nint focused)).IsEqualTo(OleConstants.Ok);
        await Assert.That(focused).IsEqualTo(found);
    }

    /// <summary>Verifies that advising an event is recorded and handed to the provider with the properties of the client.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AdviseEventsAreRecordedAndForwarded()
    {
        var (bridge, services, _) = Create();
        FakeUiaElement provider = new();
        var element = bridge.Wrap(provider).Acquire(UiaElementVtables.AdviseIid);
        var properties = services.CreateVector(UiaConstants.VtInt, AdvisedProperties);
        await Assert.That(UiaCalls.CallWithArray(element, AdviseAddedMethod, AdvisedEvent, properties)).IsEqualTo(OleConstants.Ok);
        await Assert.That(bridge.Events.IsAdvised(AdvisedEvent)).IsTrue();
        await Assert.That(provider.AddedEvents).IsEquivalentTo([AdvisedEvent]);
        await Assert.That(provider.Log).Contains($"advise {AdvisedProperties}");
        await Assert.That(UiaCalls.CallWithArray(element, AdviseRemovedMethod, AdvisedEvent, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(bridge.Events.IsAdvised(AdvisedEvent)).IsFalse();
        await Assert.That(provider.RemovedEvents).IsEquivalentTo([AdvisedEvent]);
        services.FreeArray(properties);
    }

    /// <summary>Verifies that only a provider that implements the window override interface answers it, and that the call reaches the provider with the window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HwndOverrideIsOfferedByOverrideProvidersOnly()
    {
        var (bridge, _, _) = Create();
        FakeUiaElement replacement = new();
        OverrideProvider provider = new(replacement);
        var plain = bridge.Wrap(new PlainProvider()).Acquire(UiaElementVtables.SimpleIid);
        var native = bridge.Wrap(provider).Acquire(UiaElementVtables.OverrideIid);
        await Assert.That(UiaCalls.Query(plain, UiaElementVtables.OverrideIid)).IsEqualTo((nint)0);
        await Assert.That(UiaCalls.Get(native, OptionsMethod, out int options)).IsEqualTo(OleConstants.Ok);
        await Assert.That(options).IsEqualTo((int)ProviderOptions.ServerSideProvider);
        await Assert.That(UiaTextCalls.GetWithPointer(native, OverrideMethod, Window, out nint found)).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsEqualTo(bridge.Wrap(replacement).Acquire(UiaElementVtables.SimpleIid));
        provider.Replacement = null;
        await Assert.That(UiaTextCalls.GetWithPointer(native, OverrideMethod, Window, out nint none)).IsEqualTo(OleConstants.Ok);
        await Assert.That(none).IsEqualTo((nint)0);
        await Assert.That(provider.Windows).IsEquivalentTo([Window, Window]);
    }

    /// <summary>Creates a bridge over fake services with an origin and a scale.</summary>
    /// <returns>The bridge, the services and the thread.</returns>
    private static (UiaBridge Bridge, FakeUiaServices Services, InlineUiaThread Thread) Create()
    {
        FakeUiaServices services = new() { OriginX = OriginX, OriginY = OriginY, Scale = Scale };
        InlineUiaThread thread = new();
        return (new UiaBridge(services, thread), services, thread);
    }

    /// <summary>Reads a property of an element, and frees what the variant holds.</summary>
    /// <param name="services">The fake services.</param>
    /// <param name="element">The element.</param>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The value.</returns>
    private static unsafe object? ReadProperty(FakeUiaServices services, nint element, int propertyId)
    {
        _ = UiaCalls.GetWith(element, PropertyMethod, propertyId, out UiaVariant variant);
        var value = UiaValueConverter.Read(services, variant);
        services.ClearVariant(&variant);
        return value;
    }

    /// <summary>A provider that replaces the provider of a child window.</summary>
    /// <param name="replacement">The provider that the override returns.</param>
    private sealed class OverrideProvider(IRawElementProviderSimple? replacement) : IRawElementProviderHwndOverride
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <summary>Gets or sets the provider that the override returns.</summary>
        internal IRawElementProviderSimple? Replacement { get; set; } = replacement;

        /// <summary>Gets the windows that were asked about.</summary>
        internal List<nint> Windows { get; } = [];

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => GetPatternProvider(propertyId);

        /// <inheritdoc/>
        public IRawElementProviderSimple GetOverrideProviderForHwnd(IntPtr hwnd)
        {
            Windows.Add(hwnd);
            return Replacement!;
        }
    }

    /// <summary>A provider that is only a simple element.</summary>
    private sealed class PlainProvider : IRawElementProviderSimple
    {
        /// <inheritdoc/>
        public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

        /// <inheritdoc/>
        public IRawElementProviderSimple HostRawElementProvider => null!;

        /// <inheritdoc/>
        public object GetPatternProvider(int patternId) => null!;

        /// <inheritdoc/>
        public object GetPropertyValue(int propertyId) => GetPatternProvider(propertyId);
    }
}

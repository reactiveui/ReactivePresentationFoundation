// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks navigation contracts against native WPF net10 and net11 observations.</summary>
public sealed class HyperlinkRoutedNavigationParityTests
{
    /// <summary>The destination used by navigation probes.</summary>
    private const string Destination = "https://example.test/";

    /// <summary>The hyperlink, paragraph and document route length.</summary>
    private const int RouteLength = 3;

    /// <summary>The number of nested clicks.</summary>
    private const int NestedClickCount = 2;

    /// <summary>Checks the registered event identity and oblivious accessor metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredEventMatchesNativeMetadata()
    {
        var routedEvent = Hyperlink.RequestNavigateEvent;
        var eventInfo = typeof(Hyperlink).GetEvent(nameof(Hyperlink.RequestNavigate))!;
        await Assert.That(routedEvent.Name).IsEqualTo("RequestNavigate");
        await Assert.That(routedEvent.OwnerType).IsEqualTo(typeof(Hyperlink));
        await Assert.That(routedEvent.HandlerType).IsEqualTo(typeof(RequestNavigateEventHandler));
        await Assert.That(routedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
        await Assert.That(eventInfo.EventHandlerType).IsEqualTo(typeof(RequestNavigateEventHandler));
        await Assert.That(new NullabilityInfoContext().Create(eventInfo).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var member in new MemberInfo[] { eventInfo, eventInfo.AddMethod!, eventInfo.RemoveMethod!, typeof(Hyperlink).GetField(nameof(Hyperlink.RequestNavigateEvent))! })
        {
            await Assert.That(member.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        await Assert.That(eventInfo.AddMethod!.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(eventInfo.RemoveMethod!.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
    }

    /// <summary>Checks both constructors associate the event while retaining null values.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ConstructorsAssociateNavigationEvent()
    {
        var empty = new NavigationArgsProbe();
        var explicitNull = new RequestNavigateEventArgs(null!, null!);
        foreach (var args in new RequestNavigateEventArgs[] { empty, explicitNull })
        {
            await Assert.That(args.RoutedEvent).IsSameReferenceAs(Hyperlink.RequestNavigateEvent);
            await Assert.That(args.Uri).IsNull();
            await Assert.That(args.Target).IsNull();
            await Assert.That(args.Source).IsNull();
            await Assert.That(args.OriginalSource).IsNull();
            await Assert.That(args.Handled).IsFalse();
        }

        var constructor = typeof(RequestNavigateEventArgs).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null)!;
        var method = typeof(RequestNavigateEventArgs).GetMethod("InvokeEventHandler", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(constructor.IsFamily).IsTrue();
        await Assert.That(method.IsFamily && method.IsVirtual && !method.IsFinal).IsTrue();
        await Assert.That(typeof(RequestNavigateEventArgs).GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        foreach (var parameter in method.GetParameters())
        {
            await Assert.That(parameter.GetCustomAttributesData().Count).IsEqualTo(0);
        }
    }

    /// <summary>Checks the protected dispatch hook uses the native direct delegate cast.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ProtectedDispatchAcceptsNullSenderAndPreservesCastErrors()
    {
        var args = new NavigationArgsProbe();
        object? sender = new();
        RequestNavigateEventArgs? observed = null;
        RequestNavigateEventHandler handler = (source, data) =>
        {
            sender = source;
            observed = data;
        };
        args.Invoke(handler, null!);
        await Assert.That(sender).IsNull();
        await Assert.That(observed).IsSameReferenceAs(args);
        await Assert.That(() => args.Invoke(null!, new())).Throws<NullReferenceException>();
        await Assert.That(() => args.Invoke(new RoutedEventHandler(static (_, _) => { }), new())).Throws<InvalidCastException>();
    }

    /// <summary>Checks bubbling uses each route element as sender and the hyperlink as source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DoClickBubblesWithOriginalSourceAndNullTarget()
    {
        var uri = new Uri(Destination);
        var link = new Hyperlink { NavigateUri = uri, TargetName = null! };
        var paragraph = new Paragraph(link);
        var document = new FlowDocument(paragraph);
        var calls = new List<object>();
        RequestNavigateEventArgs? observed = null;
        link.RequestNavigate += (sender, args) =>
        {
            calls.Add(sender);
            observed = args;
        };
        paragraph.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((sender, _) => calls.Add(sender)));
        document.AddHandler(Hyperlink.RequestNavigateEvent, new RoutedEventHandler((sender, _) => calls.Add(sender)));
        link.DoClick();
        await Assert.That(calls.Count).IsEqualTo(RouteLength);
        await Assert.That(calls[0]).IsSameReferenceAs(link);
        await Assert.That(calls[1]).IsSameReferenceAs(paragraph);
        await Assert.That(calls[2]).IsSameReferenceAs(document);
        await Assert.That(observed!.Uri).IsSameReferenceAs(uri);
        await Assert.That(observed.Target).IsNull();
        await Assert.That(observed.Source).IsSameReferenceAs(link);
        await Assert.That(observed.OriginalSource).IsSameReferenceAs(link);
    }

    /// <summary>Checks missing destinations skip production while explicit null requests still route.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExplicitRaiseRoutesWithoutDestination()
    {
        var link = new Hyperlink();
        var calls = 0;
        link.RequestNavigate += (_, _) => calls++;
        link.DoClick();
        await Assert.That(calls).IsEqualTo(0);
        link.RaiseEvent(new RequestNavigateEventArgs(null!, null!));
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Checks handled eligibility across the navigation route.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HandledNavigationSkipsOrdinaryHandlers()
    {
        var link = new Hyperlink { NavigateUri = new(Destination) };
        var parent = new Paragraph(link);
        var ordinary = 0;
        var handled = 0;
        link.RequestNavigate += static (_, args) => args.Handled = true;
        link.RequestNavigate += (_, _) => ordinary++;
        parent.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, _) => ordinary++));
        parent.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, _) => handled++), true);
        link.DoClick();
        await Assert.That(ordinary).IsEqualTo(0);
        await Assert.That(handled).IsEqualTo(1);
    }

    /// <summary>Checks class handlers precede instance handlers without polluting other link types.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ClassHandlerPrecedesInstanceHandler()
    {
        var calls = new List<string>();
        EventManager.RegisterClassHandler(
            typeof(ClassHandlerHyperlink),
            Hyperlink.RequestNavigateEvent,
            new RequestNavigateEventHandler(static (sender, _) => ((ClassHandlerHyperlink)sender).Calls.Add("class")));
        var link = new ClassHandlerHyperlink(calls) { NavigateUri = new(Destination) };
        link.RequestNavigate += (_, _) => calls.Add("instance");
        link.DoClick();
        await Assert.That(string.Join(",", calls)).IsEqualTo("class,instance");
    }

    /// <summary>Checks duplicate subscriptions and last-match removal use routed registrations.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EventAccessorsShareAddHandlerRegistrations()
    {
        var link = new Hyperlink { NavigateUri = new(Destination) };
        var calls = 0;
        RequestNavigateEventHandler handler = (_, _) => calls++;
        link.RequestNavigate += handler;
        link.AddHandler(Hyperlink.RequestNavigateEvent, handler);
        link.RequestNavigate -= handler;
        link.DoClick();
        await Assert.That(calls).IsEqualTo(1);
        link.RemoveHandler(Hyperlink.RequestNavigateEvent, handler);
        link.DoClick();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Checks exceptions escape unchanged and do not poison the next route.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HandlerExceptionEscapesAndNextClickRecovers()
    {
        var link = new Hyperlink { NavigateUri = new(Destination) };
        RequestNavigateEventHandler throwing = static (_, _) => throw new InvalidOperationException("Navigation probe failure.");
        link.RequestNavigate += throwing;
        await Assert.That(() => link.DoClick()).Throws<InvalidOperationException>();
        link.RequestNavigate -= throwing;
        var calls = 0;
        link.RequestNavigate += (_, _) => calls++;
        link.DoClick();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Checks nested clicks produce independent event arguments.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ReentrantClickCreatesIndependentArguments()
    {
        var link = new Hyperlink { NavigateUri = new(Destination) };
        var observed = new List<RequestNavigateEventArgs>();
        link.RequestNavigate += (_, args) =>
        {
            observed.Add(args);
            if (observed.Count != 1)
            {
                return;
            }

            link.DoClick();
        };
        link.DoClick();
        await Assert.That(observed.Count).IsEqualTo(NestedClickCount);
        await Assert.That(ReferenceEquals(observed[0], observed[1])).IsFalse();
        await Assert.That(observed[1].Source).IsSameReferenceAs(link);
    }

    /// <summary>Exposes the WPF extension points to a caller.</summary>
    private sealed class NavigationArgsProbe : RequestNavigateEventArgs
    {
        /// <summary>Invokes the protected dispatch hook.</summary>
        /// <param name="handler">The handler.</param>
        /// <param name="sender">The sender.</param>
        public void Invoke(Delegate handler, object sender) => InvokeEventHandler(handler, sender);
    }

    /// <summary>Isolates the process-wide class registration to this fixture.</summary>
    /// <param name="calls">The call log.</param>
    private sealed class ClassHandlerHyperlink(List<string> calls) : Hyperlink
    {
        /// <summary>Gets the call log.</summary>
        public List<string> Calls { get; } = calls;
    }
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Verifies XAML member error-state behavior against WPF.</summary>
public sealed class XamlMemberErrorStateParityTests
{
    /// <summary>Provides the name of a member absent from the test root.</summary>
    private const string UnknownMemberName = nameof(XamlMember.IsUnknown);

    /// <summary>Provides the recovery value used by the member error-state cases.</summary>
    private const string RecoveredValue = "recovered";

    /// <summary>Preserves the open-member state after a connector failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConnectorFailureDuringStartMemberRetainsOpenMemberState()
    {
        FailingConnectorRoot.LastCreated = null;
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(FailingConnectorRoot));
        var label = type.GetMember(nameof(FailingConnectorRoot.Label));
        var other = type.GetMember(nameof(FailingConnectorRoot.Other));
        writer.WriteStartObject(type);
        var connectionException = await Assert.That(() => writer.WriteStartMember(label)).Throws<XamlObjectWriterException>();
        var root = FailingConnectorRoot.LastCreated;
        await Assert.That(connectionException!.Message).Contains("Set connectionId threw an exception.");
        await Assert.That(connectionException.InnerException).IsSameReferenceAs(root!.ConnectionFailure);
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        await Assert.That(root.LastConnectionId).IsEqualTo(0);
        var memberException = await Assert.That(() => writer.WriteStartMember(other)).Throws<XamlObjectWriterException>();
        await Assert.That(memberException!.Message).Contains("Missing EndMember");
        await Assert.That(root.ConnectionCount).IsEqualTo(1);
        writer.Clear();
    }

    /// <summary>Rejects a duplicate member on the same object.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateMemberIsRejected()
    {
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(MemberRoot));
        var label = type.GetMember(nameof(MemberRoot.Label));
        writer.WriteStartObject(type);
        writer.WriteStartMember(label);
        writer.WriteValue("first");
        writer.WriteEndMember();
        var exception = await Assert.That(() => writer.WriteStartMember(label)).Throws<XamlDuplicateMemberException>();
        await Assert.That(exception).IsTypeOf<XamlDuplicateMemberException>();
        writer.Clear();
    }

    /// <summary>Rejects unknown content without opening a member and then accepts a valid member.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownContentFailureLeavesWriterReadyForValidMember()
    {
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(MemberRoot));
        writer.WriteStartObject(type);
        var exception = await Assert.That(() => writer.WriteStartMember(XamlLanguage.UnknownContent)).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.Message).Contains("does not have a content property");
        writer.WriteStartMember(type.GetMember(nameof(MemberRoot.Label)));
        writer.WriteValue(RecoveredValue);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(((MemberRoot)writer.Result).Label).IsEqualTo(RecoveredValue);
    }

    /// <summary>Recovers after an unknown member failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownMemberFailureLeavesWriterReadyForValidMember()
    {
        using var writer = new XamlObjectWriter(new());
        var type = writer.SchemaContext.GetXamlType(typeof(MemberRoot));
        writer.WriteStartObject(type);
        var unknown = new XamlMember(UnknownMemberName, type, false);
        var exception = await Assert.That(() => writer.WriteStartMember(unknown)).Throws<XamlObjectWriterException>();
        await Assert.That(exception!.Message).Contains("unknown member");
        writer.WriteStartMember(type.GetMember(nameof(MemberRoot.Label)));
        writer.WriteValue(RecoveredValue);
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(((MemberRoot)writer.Result).Label).IsEqualTo(RecoveredValue);
    }

    /// <summary>Creates a root whose connector throws a unique exception instance.</summary>
    public sealed class FailingConnectorRoot : IComponentConnector
    {
        /// <summary>Gets or sets the latest root seen by the connector callback.</summary>
        public static FailingConnectorRoot? LastCreated { get; set; }

        /// <summary>Gets the exception thrown by this root instance.</summary>
        public Exception ConnectionFailure { get; } = new InvalidOperationException("Connection rejected");

        /// <summary>Gets the number of connector calls received.</summary>
        public int ConnectionCount { get; private set; }

        /// <summary>Gets the last connection identifier received.</summary>
        public int LastConnectionId { get; private set; } = -1;

        /// <summary>Gets or sets the root label.</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets another root member.</summary>
        public string Other { get; set; } = string.Empty;

        /// <summary>Initializes the component.</summary>
        public void InitializeComponent()
        {
        }

        /// <summary>Records the callback and throws the configured exception.</summary>
        /// <param name="connectionId">The connection identifier.</param>
        /// <param name="target">The connected target.</param>
        public void Connect(int connectionId, object target)
        {
            LastCreated = this;
            LastConnectionId = connectionId;
            ConnectionCount++;
            throw ConnectionFailure;
        }
    }

    /// <summary>Provides a simple root with one writable member.</summary>
    public sealed class MemberRoot
    {
        /// <summary>Gets or sets the root label.</summary>
        public string Label { get; set; } = string.Empty;
    }
}

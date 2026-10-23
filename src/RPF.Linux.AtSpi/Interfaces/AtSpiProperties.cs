// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>Answers <c>org.freedesktop.DBus.Properties</c> for the AT-SPI interfaces, writing each value straight into the reply.</summary>
internal static class AtSpiProperties
{
    /// <summary>The version of the application, read once from the entry assembly.</summary>
    private static readonly string AppVersion = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0";

    /// <summary>The properties of the Accessible interface.</summary>
    private static readonly Prop[] AccessibleProps = [Prop.Name, Prop.Description, Prop.Parent, Prop.ChildCount, Prop.Locale, Prop.AccessibleId, Prop.HelpText];

    /// <summary>The properties of the Application interface.</summary>
    private static readonly Prop[] ApplicationProps = [Prop.ToolkitName, Prop.Version, Prop.AtspiVersion, Prop.Id];

    /// <summary>The properties of the Value interface.</summary>
    private static readonly Prop[] ValueProps = [Prop.MinimumValue, Prop.MaximumValue, Prop.MinimumIncrement, Prop.CurrentValue];

    /// <summary>The properties of the Text interface.</summary>
    private static readonly Prop[] TextProps = [Prop.CharacterCount, Prop.CaretOffset];

    /// <summary>The properties of the Action interface.</summary>
    private static readonly Prop[] ActionProps = [Prop.NActions];

    /// <summary>The properties of the Selection interface.</summary>
    private static readonly Prop[] SelectionProps = [Prop.NSelectedChildren];

    /// <summary>The properties this server answers.</summary>
    private enum Prop
    {
        /// <summary>No property.</summary>
        None = 0,

        /// <summary>The accessible name.</summary>
        Name,

        /// <summary>The accessible description.</summary>
        Description,

        /// <summary>The parent reference.</summary>
        Parent,

        /// <summary>The number of children.</summary>
        ChildCount,

        /// <summary>The locale.</summary>
        Locale,

        /// <summary>The accessible identifier.</summary>
        AccessibleId,

        /// <summary>The help text.</summary>
        HelpText,

        /// <summary>The number of actions.</summary>
        NActions,

        /// <summary>The number of characters.</summary>
        CharacterCount,

        /// <summary>The caret offset.</summary>
        CaretOffset,

        /// <summary>The minimum of a range.</summary>
        MinimumValue,

        /// <summary>The maximum of a range.</summary>
        MaximumValue,

        /// <summary>The smallest step of a range.</summary>
        MinimumIncrement,

        /// <summary>The current value of a range.</summary>
        CurrentValue,

        /// <summary>The number of selected children.</summary>
        NSelectedChildren,

        /// <summary>The toolkit name.</summary>
        ToolkitName,

        /// <summary>The application version.</summary>
        Version,

        /// <summary>The AT-SPI protocol version.</summary>
        AtspiVersion,

        /// <summary>The application identifier.</summary>
        Id,
    }

    /// <summary>Answers a method of the properties interface.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        var offered = AtSpiInterfaceTable.Parse(reader.ReadStringAsSpan());
        if (member.SequenceEqual("Get"u8))
        {
            Get(in call, offered, Find(offered, reader.ReadStringAsSpan()));
        }
        else if (member.SequenceEqual("GetAll"u8))
        {
            GetAll(in call, offered);
        }
        else if (member.SequenceEqual("Set"u8))
        {
            Set(in call, Find(offered, reader.ReadStringAsSpan()), ref reader);
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Finds a property by name.</summary>
    /// <param name="offered">The interface.</param>
    /// <param name="name">The property name as UTF-8.</param>
    /// <returns>The property, or none.</returns>
    private static Prop Find(AtSpiInterfaces offered, ReadOnlySpan<byte> name)
    {
        foreach (var prop in PropsOf(offered))
        {
            if (name.SequenceEqual(NameOf(prop)))
            {
                return prop;
            }
        }

        return Prop.None;
    }

    /// <summary>Gets the properties of an interface.</summary>
    /// <param name="offered">The interface.</param>
    /// <returns>The properties.</returns>
    private static Prop[] PropsOf(AtSpiInterfaces offered) => offered switch
    {
        AtSpiInterfaces.Accessible => AccessibleProps,
        AtSpiInterfaces.Application => ApplicationProps,
        AtSpiInterfaces.Value => ValueProps,
        AtSpiInterfaces.Text => TextProps,
        AtSpiInterfaces.Action => ActionProps,
        AtSpiInterfaces.Selection => SelectionProps,
        _ => [],
    };

    /// <summary>Gets the UTF-8 name of a property.</summary>
    /// <param name="prop">The property.</param>
    /// <returns>The name.</returns>
    private static ReadOnlySpan<byte> NameOf(Prop prop) => prop switch
    {
        Prop.Name => "Name"u8,
        Prop.Description => "Description"u8,
        Prop.Parent => "Parent"u8,
        Prop.ChildCount => "ChildCount"u8,
        Prop.Locale => "Locale"u8,
        Prop.AccessibleId => "AccessibleId"u8,
        Prop.HelpText => "HelpText"u8,
        Prop.NActions => "NActions"u8,
        Prop.CharacterCount => "CharacterCount"u8,
        Prop.CaretOffset => "CaretOffset"u8,
        Prop.MinimumValue => "MinimumValue"u8,
        Prop.MaximumValue => "MaximumValue"u8,
        Prop.MinimumIncrement => "MinimumIncrement"u8,
        Prop.CurrentValue => "CurrentValue"u8,
        Prop.NSelectedChildren => "NSelectedChildren"u8,
        Prop.ToolkitName => "ToolkitName"u8,
        Prop.Version => "Version"u8,
        Prop.AtspiVersion => "AtspiVersion"u8,
        Prop.Id => "Id"u8,
        _ => default,
    };

    /// <summary>Replies with one property.</summary>
    /// <param name="call">The request.</param>
    /// <param name="offered">The interface.</param>
    /// <param name="prop">The property.</param>
    private static void Get(in AtSpiCall call, AtSpiInterfaces offered, Prop prop)
    {
        if (prop == Prop.None || !call.Offers(offered))
        {
            call.ReplyInvalidArgs("There is no such property.");
            return;
        }

        var writer = call.Context.CreateReplyWriter("v");
        try
        {
            WriteValue(in call, prop, ref writer);
            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Replies with every property of an interface.</summary>
    /// <param name="call">The request.</param>
    /// <param name="offered">The interface.</param>
    private static void GetAll(in AtSpiCall call, AtSpiInterfaces offered)
    {
        var writer = call.Context.CreateReplyWriter("a{sv}");
        try
        {
            var start = writer.WriteDictionaryStart();
            if (call.Offers(offered))
            {
                foreach (var prop in PropsOf(offered))
                {
                    writer.WriteDictionaryEntryStart();
                    writer.WriteString(NameOf(prop));
                    WriteValue(in call, prop, ref writer);
                }
            }

            writer.WriteDictionaryEnd(start);
            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sets a property; the value of a range and the application identifier are the ones that can change.</summary>
    /// <param name="call">The request.</param>
    /// <param name="prop">The property.</param>
    /// <param name="reader">The arguments, positioned at the new value.</param>
    private static void Set(in AtSpiCall call, Prop prop, ref Reader reader)
    {
        if (prop == Prop.CurrentValue)
        {
            _ = call.Mirror.Requests.SetValue(call.Slot, reader.ReadVariantValue().GetDouble());
            ReplyEmpty(in call);
            return;
        }

        if (prop == Prop.Id)
        {
            call.Backend.ApplicationId = reader.ReadVariantValue().GetInt32();
            ReplyEmpty(in call);
            return;
        }

        call.Context.ReplyError("org.freedesktop.DBus.Error.PropertyReadOnly", "The property cannot be set.");
    }

    /// <summary>Replies to a call that returns nothing.</summary>
    /// <param name="call">The request.</param>
    private static void ReplyEmpty(in AtSpiCall call)
    {
        using var writer = call.Context.CreateReplyWriter(string.Empty);
        call.Context.Reply(writer.CreateMessage());
    }

    /// <summary>Writes the value of a property as the content of a variant.</summary>
    /// <param name="call">The request.</param>
    /// <param name="prop">The property.</param>
    /// <param name="writer">The writer, positioned where a variant starts.</param>
    private static void WriteValue(in AtSpiCall call, Prop prop, ref MessageWriter writer)
    {
        lock (call.Store.Gate)
        {
            ref var node = ref call.Store.At(call.Slot);
            if (prop == Prop.Parent)
            {
                writer.WriteSignature("(so)");
                call.WriteReference(ref writer, node.Parent);
            }
            else if (prop is Prop.Name or Prop.Description or Prop.AccessibleId or Prop.ChildCount)
            {
                WriteAccessibleValue(prop, ref node, ref writer);
            }
            else
            {
                WriteInterfaceValue(in call, prop, ref node, ref writer);
            }
        }
    }

    /// <summary>Writes a property of the Accessible interface that is a plain value. The caller holds the store lock.</summary>
    /// <param name="prop">The property.</param>
    /// <param name="node">The node.</param>
    /// <param name="writer">The writer.</param>
    private static void WriteAccessibleValue(Prop prop, ref NodeData node, ref MessageWriter writer)
    {
        if (prop == Prop.ChildCount)
        {
            writer.WriteVariantInt32(node.Children.Length);
            return;
        }

        writer.WriteVariantString(AccessibleText(prop, ref node));
    }

    /// <summary>Gets a text property of the Accessible interface.</summary>
    /// <param name="prop">The property.</param>
    /// <param name="node">The node.</param>
    /// <returns>The text.</returns>
    private static string AccessibleText(Prop prop, ref NodeData node) => prop switch
    {
        Prop.Name => node.Name,
        Prop.Description => node.Description,
        _ => node.AutomationId,
    };

    /// <summary>Writes a property that belongs to an interface other than Accessible. The caller holds the store lock.</summary>
    /// <param name="call">The request.</param>
    /// <param name="prop">The property.</param>
    /// <param name="node">The node.</param>
    /// <param name="writer">The writer.</param>
    private static void WriteInterfaceValue(in AtSpiCall call, Prop prop, ref NodeData node, ref MessageWriter writer)
    {
        if (prop is Prop.MinimumValue or Prop.MaximumValue or Prop.MinimumIncrement or Prop.CurrentValue)
        {
            writer.WriteVariantDouble(RangeValue(prop, ref node));
        }
        else if (prop is Prop.NActions or Prop.CharacterCount or Prop.CaretOffset)
        {
            writer.WriteVariantInt32(CountValue(prop, ref node));
        }
        else
        {
            WriteSelectionOrApplicationValue(in call, prop, ref writer);
        }
    }

    /// <summary>Gets a number from a range node.</summary>
    /// <param name="prop">The property.</param>
    /// <param name="node">The node.</param>
    /// <returns>The number.</returns>
    private static double RangeValue(Prop prop, ref NodeData node) => prop switch
    {
        Prop.MinimumValue => node.Minimum,
        Prop.MaximumValue => node.Maximum,
        Prop.MinimumIncrement => node.Step,
        _ => node.Current,
    };

    /// <summary>Gets a count from a node.</summary>
    /// <param name="prop">The property.</param>
    /// <param name="node">The node.</param>
    /// <returns>The count.</returns>
    private static int CountValue(Prop prop, ref NodeData node) => prop switch
    {
        Prop.NActions => AccessibleActionTable.Count(node.Actions),
        Prop.CharacterCount => node.Text?.Length ?? 0,
        _ => node.Caret,
    };

    /// <summary>Writes a property of the Selection or Application interface, or an empty string for the rest.</summary>
    /// <param name="call">The request.</param>
    /// <param name="prop">The property.</param>
    /// <param name="writer">The writer.</param>
    private static void WriteSelectionOrApplicationValue(in AtSpiCall call, Prop prop, ref MessageWriter writer)
    {
        if (prop == Prop.NSelectedChildren)
        {
            var count = 0;
            foreach (var child in call.Store.At(call.Slot).Children)
            {
                count += (call.Store.At(child).States & AccessibleStates.Selected) != 0 ? 1 : 0;
            }

            writer.WriteVariantInt32(count);
        }
        else if (prop == Prop.Id)
        {
            writer.WriteVariantInt32(call.Backend.ApplicationId);
        }
        else
        {
            writer.WriteVariantString(ApplicationText(prop));
        }
    }

    /// <summary>Gets a text property of the Application interface.</summary>
    /// <param name="prop">The property.</param>
    /// <returns>The text, or an empty string for a property the application interface does not have.</returns>
    private static string ApplicationText(Prop prop) => prop switch
    {
        Prop.ToolkitName => AtSpiNames.ToolkitName,
        Prop.Version => AppVersion,
        Prop.AtspiVersion => AtSpiNames.ProtocolVersion,
        _ => string.Empty,
    };
}

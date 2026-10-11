// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>
/// Describes each AT-SPI interface the server offers, with the signature of every method and property. Screen readers do not ask for this,
/// but D-Bus tools such as <c>busctl</c> and <c>d-feet</c> do, and they cannot call a method they cannot find in it. The XML is built once.
/// </summary>
internal static class AtSpiIntrospection
{
    /// <summary>The signature of a reference to a node.</summary>
    private const string Reference = "(so)";

    /// <summary>The signature of a text stretch result.</summary>
    private const string Stretch = "sii";

    /// <summary>The signature of a box result.</summary>
    private const string Box = "(iiii)";

    /// <summary>The signature of a map of strings to strings.</summary>
    private const string StringMap = "a{ss}";

    /// <summary>The signature of an attribute run result.</summary>
    private const string AttributeRun = "a{ss}ii";

    /// <summary>The XML of the standard properties interface, built on first use.</summary>
    private static readonly Lazy<ReadOnlyMemory<byte>> PropertiesXml = new(static () => Build(AtSpiNames.PropertiesInterface, PropertiesMembers()));

    /// <summary>The XML of each interface, in the order of <see cref="AtSpiInterfaceTable.All"/>.</summary>
    private static readonly ReadOnlyMemory<byte>[] Described = BuildAll();

    /// <summary>Gets the XML of the standard properties interface.</summary>
    internal static ReadOnlyMemory<byte> Properties => PropertiesXml.Value;

    /// <summary>Gets the XML of one AT-SPI interface.</summary>
    /// <param name="index">The index in <see cref="AtSpiInterfaceTable.All"/>.</param>
    /// <returns>The XML as UTF-8.</returns>
    internal static ReadOnlyMemory<byte> Of(int index) => Described[index];

    /// <summary>Gets the members of the standard properties interface.</summary>
    /// <returns>The members.</returns>
    private static Member[] PropertiesMembers() =>
    [
        Method("Get", "ss", "v"),
        Method("GetAll", "s", "a{sv}"),
        Method("Set", "ssv", string.Empty),
    ];

    /// <summary>Describes a method.</summary>
    /// <param name="name">The method's name.</param>
    /// <param name="input">The signature of the arguments.</param>
    /// <param name="output">The signature of the result.</param>
    /// <returns>The member.</returns>
    private static Member Method(string name, string input, string output) => new(name, input, output, false, false);

    /// <summary>Describes a read only property.</summary>
    /// <param name="name">The property's name.</param>
    /// <param name="type">The signature of the value.</param>
    /// <returns>The member.</returns>
    private static Member Property(string name, string type) => new(name, string.Empty, type, true, false);

    /// <summary>Describes a property clients may also set.</summary>
    /// <param name="name">The property's name.</param>
    /// <param name="type">The signature of the value.</param>
    /// <returns>The member.</returns>
    private static Member WritableProperty(string name, string type) => new(name, string.Empty, type, true, true);

    /// <summary>Builds the XML of every AT-SPI interface.</summary>
    /// <returns>The XML, in listing order.</returns>
    private static ReadOnlyMemory<byte>[] BuildAll()
    {
        var result = new ReadOnlyMemory<byte>[AtSpiInterfaceTable.All.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = Build(AtSpiInterfaceTable.All[index].Name, MembersOf(AtSpiInterfaceTable.All[index].Flag));
        }

        return result;
    }

    /// <summary>Gets the members of an interface.</summary>
    /// <param name="flag">The interface.</param>
    /// <returns>The members.</returns>
    private static Member[] MembersOf(AtSpiInterfaces flag) => flag switch
    {
        AtSpiInterfaces.Accessible => AccessibleMembers(),
        AtSpiInterfaces.Component => ComponentMembers(),
        AtSpiInterfaces.Action => ActionMembers(),
        AtSpiInterfaces.Text => TextMembers(),
        _ => OtherMembers(flag),
    };

    /// <summary>Gets the members of the Accessible interface.</summary>
    /// <returns>The members.</returns>
    private static Member[] AccessibleMembers() =>
    [
        Property("Name", "s"),
        Property("Description", "s"),
        Property("Parent", Reference),
        Property("ChildCount", "i"),
        Property("Locale", "s"),
        Property("AccessibleId", "s"),
        Property("HelpText", "s"),
        Method("GetChildAtIndex", "i", Reference),
        Method("GetChildren", string.Empty, "a(so)"),
        Method("GetIndexInParent", string.Empty, "i"),
        Method("GetRelationSet", string.Empty, "a(ua(so))"),
        Method("GetRole", string.Empty, "u"),
        Method("GetRoleName", string.Empty, "s"),
        Method("GetLocalizedRoleName", string.Empty, "s"),
        Method("GetState", string.Empty, "au"),
        Method("GetAttributes", string.Empty, StringMap),
        Method("GetAttributeValue", "s", "s"),
        Method("GetApplication", string.Empty, Reference),
        Method("GetInterfaces", string.Empty, "as"),
    ];

    /// <summary>Gets the members of the Component interface.</summary>
    /// <returns>The members.</returns>
    private static Member[] ComponentMembers() =>
    [
        Method("Contains", "iiu", "b"),
        Method("GetAccessibleAtPoint", "iiu", Reference),
        Method("GetExtents", "u", Box),
        Method("GetPosition", "u", "ii"),
        Method("GetSize", string.Empty, "ii"),
        Method("GetLayer", string.Empty, "u"),
        Method("GetMDIZOrder", string.Empty, "n"),
        Method("GrabFocus", string.Empty, "b"),
        Method("GetAlpha", string.Empty, "d"),
        Method("SetExtents", "iiiiu", "b"),
        Method("SetPosition", "iiu", "b"),
        Method("SetSize", "ii", "b"),
        Method("ScrollTo", "u", "b"),
        Method("ScrollToPoint", "uii", "b"),
    ];

    /// <summary>Gets the members of the Action interface.</summary>
    /// <returns>The members.</returns>
    private static Member[] ActionMembers() =>
    [
        Property("NActions", "i"),
        Method("GetActions", string.Empty, "a(sss)"),
        Method("DoAction", "i", "b"),
        Method("GetName", "i", "s"),
        Method("GetDescription", "i", "s"),
        Method("GetLocalizedName", "i", "s"),
        Method("GetKeyBinding", "i", "s"),
    ];

    /// <summary>Gets the members of the Text interface.</summary>
    /// <returns>The members.</returns>
    private static Member[] TextMembers() =>
    [
        Property("CharacterCount", "i"),
        Property("CaretOffset", "i"),
        Method("GetText", "ii", "s"),
        Method("SetCaretOffset", "i", "b"),
        Method("GetTextAtOffset", "iu", Stretch),
        Method("GetTextBeforeOffset", "iu", Stretch),
        Method("GetTextAfterOffset", "iu", Stretch),
        Method("GetStringAtOffset", "iu", Stretch),
        Method("GetCharacterAtOffset", "i", "i"),
        Method("GetCharacterExtents", "iu", Box),
        Method("GetRangeExtents", "iiu", Box),
        Method("GetOffsetAtPoint", "iiu", "i"),
        Method("GetNSelections", string.Empty, "i"),
        Method("GetSelection", "i", "ii"),
        Method("AddSelection", "ii", "b"),
        Method("RemoveSelection", "i", "b"),
        Method("SetSelection", "iii", "b"),
        Method("GetAttributes", "i", AttributeRun),
        Method("GetAttributeRun", "ib", AttributeRun),
        Method("GetAttributeValue", "is", "s"),
        Method("GetDefaultAttributes", string.Empty, StringMap),
        Method("GetDefaultAttributeSet", string.Empty, StringMap),
    ];

    /// <summary>Gets the members of the interfaces that are small.</summary>
    /// <param name="flag">The interface.</param>
    /// <returns>The members.</returns>
    private static Member[] OtherMembers(AtSpiInterfaces flag) => flag switch
    {
        AtSpiInterfaces.EditableText =>
        [
            Method("SetTextContents", "s", "b"),
            Method("InsertText", "isi", "b"),
            Method("CopyText", "ii", string.Empty),
            Method("CutText", "ii", "b"),
            Method("DeleteText", "ii", "b"),
            Method("PasteText", "i", "b"),
        ],
        AtSpiInterfaces.Value =>
        [
            Property("MinimumValue", "d"),
            Property("MaximumValue", "d"),
            Property("MinimumIncrement", "d"),
            WritableProperty("CurrentValue", "d"),
        ],
        AtSpiInterfaces.Selection =>
        [
            Property("NSelectedChildren", "i"),
            Method("GetSelectedChild", "i", Reference),
            Method("SelectChild", "i", "b"),
            Method("DeselectSelectedChild", "i", "b"),
            Method("IsChildSelected", "i", "b"),
            Method("SelectAll", string.Empty, "b"),
            Method("ClearSelection", string.Empty, "b"),
            Method("DeselectChild", "i", "b"),
        ],
        _ =>
        [
            Property("ToolkitName", "s"),
            Property(nameof(Version), "s"),
            Property("AtspiVersion", "s"),
            WritableProperty("Id", "i"),
            Method("GetLocale", "u", "s"),
            Method("GetApplicationBusAddress", string.Empty, "s"),
        ],
    };

    /// <summary>Writes the XML of one interface as UTF-8.</summary>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="members">The members.</param>
    /// <returns>The XML.</returns>
    private static ReadOnlyMemory<byte> Build(string interfaceName, Member[] members)
    {
        var xml = new StringBuilder();
        _ = xml.Append("<interface name=\"").Append(interfaceName).Append("\">");
        foreach (var member in members)
        {
            AppendMember(xml, member);
        }

        _ = xml.Append("</interface>");
        return Encoding.UTF8.GetBytes(xml.ToString());
    }

    /// <summary>Writes one member into the XML.</summary>
    /// <param name="xml">The XML being built.</param>
    /// <param name="member">The member.</param>
    private static void AppendMember(StringBuilder xml, in Member member)
    {
        if (member.IsProperty)
        {
            var access = member.IsWritable ? "readwrite" : "read";
            _ = xml.Append("<property name=\"").Append(member.Name).Append("\" type=\"").Append(member.Output).Append("\" access=\"").Append(access).Append("\"/>");
            return;
        }

        _ = xml.Append("<method name=\"").Append(member.Name).Append("\">");
        AppendArguments(xml, member.Input, "in");
        AppendArguments(xml, member.Output, "out");
        _ = xml.Append("</method>");
    }

    /// <summary>Writes one argument for each complete type in a signature.</summary>
    /// <param name="xml">The XML being built.</param>
    /// <param name="signature">The signature, which may hold several complete types.</param>
    /// <param name="direction">Whether the arguments go "in" or "out".</param>
    private static void AppendArguments(StringBuilder xml, string signature, string direction)
    {
        var index = 0;
        while (index < signature.Length)
        {
            var end = EndOfType(signature, index);
            _ = xml.Append("<arg direction=\"").Append(direction).Append("\" type=\"").Append(signature, index, end - index).Append("\"/>");
            index = end;
        }
    }

    /// <summary>Finds the end of the complete type that starts at an index.</summary>
    /// <param name="signature">The signature.</param>
    /// <param name="start">The index the type starts at.</param>
    /// <returns>The index just after the type.</returns>
    private static int EndOfType(string signature, int start)
    {
        var index = start;
        while (signature[index] == 'a')
        {
            index++;
        }

        if (signature[index] is not ('(' or '{'))
        {
            return index + 1;
        }

        var depth = 0;
        do
        {
            depth += NestingChange(signature[index]);
            index++;
        }
        while (depth > 0);
        return index;
    }

    /// <summary>Tells how a signature character changes the nesting of containers.</summary>
    /// <param name="c">The character.</param>
    /// <returns>1 for an opening bracket, -1 for a closing one and 0 otherwise.</returns>
    private static int NestingChange(char c)
    {
        if (c is '(' or '{')
        {
            return 1;
        }

        return c is ')' or '}' ? -1 : 0;
    }

    /// <summary>One method or property of an interface, as the introspection data describes it.</summary>
    /// <param name="Name">The member's name.</param>
    /// <param name="Input">The signature of the arguments, or empty for none.</param>
    /// <param name="Output">The signature of the result; for a property it is the type of the value.</param>
    /// <param name="IsProperty">Whether the member is a property rather than a method.</param>
    /// <param name="IsWritable">Whether a client may set the property.</param>
    private readonly record struct Member(string Name, string Input, string Output, bool IsProperty, bool IsWritable);
}

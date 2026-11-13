// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Xml;

namespace System.Printing.Spooling.Schema;

/// <summary>Merges print tickets and fits the result to what a device can do, as a printer driver does for WPF.</summary>
internal static class PrintTicketValidator
{
    /// <summary>The prefix of the keywords that apply to a whole job.</summary>
    private const string JobPrefix = "Job";

    /// <summary>The prefix of the keywords that apply to a document.</summary>
    private const string DocumentPrefix = "Document";

    /// <summary>Merges a print ticket with changes and fits the result to a device.</summary>
    /// <param name="device">The device.</param>
    /// <param name="basePrintTicket">The markup of the print ticket to start from.</param>
    /// <param name="deltaPrintTicket">The markup of the print ticket whose settings win; may be null.</param>
    /// <param name="scope">The level the result is for: settings of a wider level are left out.</param>
    /// <param name="conflictStatus">Whether a setting the device cannot do was replaced.</param>
    /// <returns>The markup of the resulting print ticket, which selects an option for every feature of the device at the level.</returns>
    /// <exception cref="XmlException">A print ticket is not well formed.</exception>
    internal static MemoryStream MergeAndValidate(
        PrintDeviceDescription device,
        Stream basePrintTicket,
        Stream? deltaPrintTicket,
        PrintTicketScope scope,
        out ConflictStatus conflictStatus)
    {
        var result = PrintTicketMarkup.Load(basePrintTicket);
        var root = result.DocumentElement ?? throw new XmlException("The print ticket has no root element.");
        if (deltaPrintTicket is not null && PrintTicketMarkup.Load(deltaPrintTicket).DocumentElement is { } delta)
        {
            Merge(root, delta);
        }

        RemoveOutOfScope(root, scope);
        var replaced = false;
        foreach (var feature in device.Features)
        {
            replaced |= IsInScope(feature.Name, scope) && FitFeature(root, feature);
        }

        replaced |= IsInScope(PrintSchemaNames.JobCopiesAllDocuments, scope) && FitCopies(root, device.MaxCopies);
        conflictStatus = replaced ? ConflictStatus.ConflictResolved : ConflictStatus.NoConflict;
        return PrintTicketMarkup.Save(result);
    }

    /// <summary>Tells whether a keyword applies at a level.</summary>
    /// <param name="keyword">The keyword of a feature or a parameter.</param>
    /// <param name="scope">The level.</param>
    /// <returns>False for a job keyword below the job level and for a document keyword at the page level.</returns>
    private static bool IsInScope(string keyword, PrintTicketScope scope)
    {
        return keyword.StartsWith(JobPrefix, StringComparison.Ordinal)
            ? scope == PrintTicketScope.JobScope
            : !keyword.StartsWith(DocumentPrefix, StringComparison.Ordinal) || scope != PrintTicketScope.PageScope;
    }

    /// <summary>Copies the settings of one print ticket over the settings of another.</summary>
    /// <param name="root">The root element of the print ticket that is changed.</param>
    /// <param name="delta">The root element of the print ticket whose settings win.</param>
    private static void Merge(XmlElement root, XmlElement delta)
    {
        foreach (var node in delta.ChildNodes)
        {
            if (node is not XmlElement setting)
            {
                continue;
            }

            var imported = PrintTicketMarkup.Import(root, setting);
            var name = setting.GetAttribute(PrintSchemaNames.NameAttribute);
            var existing = FindSetting(root, setting.LocalName, setting.NamespaceURI, name, setting);
            _ = existing is null ? root.AppendChild(imported) : root.ReplaceChild(imported, existing);
        }
    }

    /// <summary>Finds the setting of a print ticket that has the same element name and the same qualified name as a setting of another ticket.</summary>
    /// <param name="root">The root element to search.</param>
    /// <param name="elementName">The local name of the element.</param>
    /// <param name="elementNamespace">The namespace of the element.</param>
    /// <param name="name">The name attribute of the setting to match, with its prefix.</param>
    /// <param name="source">The setting to match, which resolves the prefix.</param>
    /// <returns>The setting; null when the print ticket has none.</returns>
    private static XmlElement? FindSetting(XmlElement root, string elementName, string elementNamespace, string name, XmlElement source)
    {
        var wanted = Resolve(source, name);
        foreach (var node in root.ChildNodes)
        {
            if (node is XmlElement child
                && string.Equals(child.LocalName, elementName, StringComparison.Ordinal)
                && string.Equals(child.NamespaceURI, elementNamespace, StringComparison.Ordinal)
                && Resolve(child, child.GetAttribute(PrintSchemaNames.NameAttribute)) == wanted)
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Resolves a qualified name to its namespace and its local part.</summary>
    /// <param name="scope">The element whose namespace declarations apply.</param>
    /// <param name="name">The qualified name.</param>
    /// <returns>The namespace and the local part.</returns>
    private static (string Namespace, string Local) Resolve(XmlElement scope, string name)
    {
        var separator = name.IndexOf(':', StringComparison.Ordinal);
        return separator <= 0 ? (string.Empty, name) : (scope.GetNamespaceOfPrefix(name[..separator]), name[(separator + 1)..]);
    }

    /// <summary>Removes the settings that apply to a wider level than the result is for.</summary>
    /// <param name="root">The root element of the print ticket.</param>
    /// <param name="scope">The level.</param>
    private static void RemoveOutOfScope(XmlElement root, PrintTicketScope scope)
    {
        List<XmlElement> removed = [];
        foreach (var node in root.ChildNodes)
        {
            if (node is XmlElement setting && PrintTicketMarkup.Keyword(setting) is { } keyword && !IsInScope(keyword, scope))
            {
                removed.Add(setting);
            }
        }

        foreach (var setting in removed)
        {
            _ = root.RemoveChild(setting);
        }
    }

    /// <summary>Makes a print ticket select an option the device has for a feature.</summary>
    /// <param name="root">The root element of the print ticket.</param>
    /// <param name="feature">The device feature.</param>
    /// <returns>True when the print ticket selected an option the device does not have, which the default option replaced.</returns>
    private static bool FitFeature(XmlElement root, PrintDeviceFeature feature)
    {
        var existing = PrintTicketMarkup.FindChild(root, PrintSchemaNames.Feature, feature.Name);
        if (existing is not null && PrintTicketMarkup.SelectedOption(root, feature) is not null)
        {
            return false;
        }

        var replacement = PrintTicketMarkup.Create(root, PrintSchemaNames.Feature, feature.Name);
        _ = replacement.AppendChild(PrintTicketMarkup.CreateOption(root, feature.Options[0]));
        if (existing is null)
        {
            // A feature the print ticket does not mention gets the default of the device; that is no conflict.
            _ = root.AppendChild(replacement);
            return false;
        }

        _ = root.ReplaceChild(replacement, existing);
        return true;
    }

    /// <summary>Makes a print ticket ask for a number of copies the device can print.</summary>
    /// <param name="root">The root element of the print ticket.</param>
    /// <param name="maxCopies">The largest number of copies.</param>
    /// <returns>True when the print ticket asked for a number the device cannot print, which the nearest number replaced.</returns>
    private static bool FitCopies(XmlElement root, int maxCopies)
    {
        var existing = PrintTicketMarkup.FindChild(root, PrintSchemaNames.ParameterInit, PrintSchemaNames.JobCopiesAllDocuments);
        var text = existing is null ? null : PrintTicketMarkup.FindChild(existing, PrintSchemaNames.Value, null)?.InnerText;
        var isNumber = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var copies);
        if (isNumber && copies >= 1 && copies <= maxCopies)
        {
            return false;
        }

        var fitted = isNumber ? Math.Clamp(copies, 1, maxCopies) : 1;
        var replacement = PrintTicketMarkup.Create(root, PrintSchemaNames.ParameterInit, PrintSchemaNames.JobCopiesAllDocuments);
        _ = replacement.AppendChild(PrintTicketMarkup.CreateValue(root, PrintSchemaNames.IntegerType, fitted.ToString(CultureInfo.InvariantCulture)));
        if (existing is null)
        {
            _ = root.AppendChild(replacement);
            return false;
        }

        _ = root.ReplaceChild(replacement, existing);
        return true;
    }
}

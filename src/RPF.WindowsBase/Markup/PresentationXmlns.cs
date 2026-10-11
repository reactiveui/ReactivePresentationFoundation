// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

[assembly: XmlnsDefinition(RPF.WindowsBase.Markup.PresentationXmlns.Namespace, "System.Windows")]
[assembly: XmlnsDefinition(RPF.WindowsBase.Markup.PresentationXmlns.Namespace, "System.Windows.Input")]
[assembly: XmlnsDefinition(RPF.WindowsBase.Markup.PresentationXmlns.Namespace, "System.Windows.Media")]
[assembly: XmlnsDefinition(RPF.WindowsBase.Markup.PresentationXmlns.Namespace, "System.Diagnostics")]
[assembly: XmlnsPrefix(RPF.WindowsBase.Markup.PresentationXmlns.Namespace, "av")]

namespace RPF.WindowsBase.Markup;

/// <summary>Defines the canonical WPF presentation XML namespace for assembly metadata.</summary>
internal static class PresentationXmlns
{
    /// <summary>The canonical WPF presentation XML namespace.</summary>
    internal const string Namespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Controls")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Documents")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Shapes")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Shell")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Navigation")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Data")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Controls.Primitives")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Input")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "System.Windows.Media")]
[assembly: XmlnsPrefix(RPF.PresentationFramework.Markup.PresentationXmlns.Namespace, "av")]

namespace RPF.PresentationFramework.Markup;

/// <summary>Defines the canonical WPF presentation XML namespace for assembly metadata.</summary>
internal static class PresentationXmlns
{
    /// <summary>The canonical WPF presentation XML namespace.</summary>
    internal const string Namespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
}

// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PresentationFramework/OtherAssemblyAttrs.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Windows.Markup;

[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Controls")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Documents")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Shapes")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Navigation")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Data")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Controls.Primitives")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "System.Windows.Input")]
[assembly: XmlnsPrefix(RPF.PresentationFramework.Markup.XpsXmlns.Namespace, "metro")]
[assembly: XmlnsCompatibleWith("http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key", "http://schemas.microsoft.com/winfx/2006/xaml")]

namespace RPF.PresentationFramework.Markup;

/// <summary>Defines WPF's XPS XML namespace for assembly metadata.</summary>
internal static class XpsXmlns
{
    /// <summary>The canonical fixed XPS XML namespace.</summary>
    internal const string Namespace = "http://schemas.microsoft.com/xps/2005/06";
}

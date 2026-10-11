// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PresentationCore/OtherAssemblyAttrs.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Windows.Markup;

[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media.Animation")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media.Media3D")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media.Imaging")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media.Effects")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Input")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Media.TextFormatting")]
[assembly: XmlnsDefinition(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "System.Windows.Automation")]
[assembly: XmlnsPrefix(RPF.PresentationCore.Markup.XpsXmlns.Namespace, "xps")]

namespace RPF.PresentationCore.Markup;

/// <summary>Defines WPF's XPS XML namespace for assembly metadata.</summary>
internal static class XpsXmlns
{
    /// <summary>The canonical fixed XPS XML namespace.</summary>
    internal const string Namespace = "http://schemas.microsoft.com/xps/2005/06";
}

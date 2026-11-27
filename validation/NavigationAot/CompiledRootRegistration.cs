// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using RPF.Presentation;

namespace NavigationAot;

/// <summary>Registers the compiled roots of the fixture, as the initialization of the application that the RPF XAML compiler generates does.</summary>
internal static class CompiledRootRegistration
{
    /// <summary>The name of the fixture assembly.</summary>
    internal const string AssemblyName = "NavigationAot";

    /// <summary>The resource path of the start page.</summary>
    internal const string StartPath = "Pages/Start.xaml";

    /// <summary>The resource path of the detail page.</summary>
    internal const string DetailPath = "Pages/Detail.xaml";

    /// <summary>Registers the factory and the initializer of each root.</summary>
    internal static void Register()
    {
        CompiledRoots.Register(AssemblyName, StartPath, static () => new StartPage { Applied = true }, static root => ((StartPage)root).Applied = true);
        CompiledRoots.Register(AssemblyName, DetailPath, static () => new DetailPage(), static _ => { });
    }

    /// <summary>The start page, which records that its markup was applied.</summary>
    internal sealed class StartPage : Page
    {
        /// <summary>Gets or sets whether the compiled markup was applied.</summary>
        internal bool Applied { get; set; }
    }

    /// <summary>The detail page.</summary>
    internal sealed class DetailPage : Page;
}

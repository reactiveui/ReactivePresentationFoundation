// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

// As in WPF, the ribbon is built on internals of the framework, such as the shared size scope of a grid.
[assembly: InternalsVisibleTo("System.Windows.Controls.Ribbon, PublicKey=00000000000000000400000000000000")]

// The theme assemblies register their theme dictionaries with the framework, which WPF loads from their BAML resources instead.
[assembly: InternalsVisibleTo($"PresentationFramework.Aero2, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.Aero, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.AeroLite, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.Classic, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.Luna, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.Royale, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]
[assembly: InternalsVisibleTo($"PresentationFramework.Fluent, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]

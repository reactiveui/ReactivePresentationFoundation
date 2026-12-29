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

// Exercise the shipped desktop readers and mapping tables on every test host.
[assembly: InternalsVisibleTo($"RPF.DesktopSettings.Tests, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]

// The print tests check the print dialog backends, which are internal.
[assembly: InternalsVisibleTo(
    "RPF.Printing.Tests, PublicKey=" +
    "0024000004800000940000000602000000240000525341310004000001000100b5fc90e7027f67871e773a8fde8938c81dd402ba65b9201d60593e96c492651e889cc13f1415ebb53fac1131ae0bd333" +
    "c5ee6021672d9718ea31a8aebd0da0072f25d87dba6fc90ffd598ed4da35e44c398c454307e8e33b8426143daec9f596836f97c8f74750e5975c64e2189f45def46b2a2b1247adc3652bf5c308055da9")]

// The tests of the framework drive internal hosts, such as the ActiveX host whose only public derived class is the browser.
[assembly: InternalsVisibleTo($"RPF.WindowsBase.Tests, {System.Windows.ThemeAssemblyIdentity.PublicKey}")]

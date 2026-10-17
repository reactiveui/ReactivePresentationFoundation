// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

// Forward the original Windows-annotated type without copying its declaration.
// This metadata-only use does not execute the unsupported Windows UI APIs.
#pragma warning disable CA1416 // An assembly forwarder has no member on which to scope SuppressMessage.
[assembly: TypeForwardedTo(typeof(System.Xaml.Permissions.XamlAccessLevel))]
#pragma warning restore CA1416

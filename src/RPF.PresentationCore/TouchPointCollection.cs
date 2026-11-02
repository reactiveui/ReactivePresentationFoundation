// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Input;

/// <summary>Stores touch contact points in the order they were reported.</summary>
public class TouchPointCollection : Collection<TouchPoint>;

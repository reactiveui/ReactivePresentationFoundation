// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

    [System.FlagsAttribute]
    public enum TabletHardwareCapabilities
    {
        None = 0,
        Integrated = 1,
        StylusMustTouch = 2,
        HardProximity = 4,
        StylusHasPhysicalIds = 8,
        SupportsPressure = 1073741824,
    }

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Windows.Themes
{

    /// <summary>
    /// Specifies the type of Border to draw
    /// </summary>
    public enum ClassicBorderStyle
    {
        /// <summary>
        /// No Classic Border
        /// </summary>
        None,

        /// <summary>
        /// Normal Button Style 
        /// </summary>
        Raised,

        /// <summary>
        /// Pressed Button Style 
        /// </summary>
        RaisedPressed,

        /// <summary>
        /// Focused or Defaulted Button Style 
        /// </summary>
        RaisedFocused,

        /// <summary>
        /// ListBox, TextBox, CheckBox, etc... Style
        /// </summary>
        Sunken,

        /// <summary>
        /// GroupBox Style
        /// </summary>
        Etched,   

        /// <summary>
        /// Separator Style (Horizontal)
        /// </summary>
        HorizontalLine,

        /// <summary>
        /// Separator Style (Vertical)
        /// </summary>
        VerticalLine,

        /// <summary>
        /// Right Tab Style
        /// </summary>
        TabRight,

        /// <summary>
        /// Top Tab Style
        /// </summary>
        TabTop,

        /// <summary>
        /// Left Tab Style
        /// </summary>
        TabLeft,

        /// <summary>
        /// Bottom Tab Style
        /// </summary>
        TabBottom,

        /// <summary>
        /// Top-level MenuItems or ToolBar buttons in a hover state
        /// </summary>
        ThinRaised,

        /// <summary>
        /// Top-level MenuItems or ToolBars buttons in a pressed state
        /// </summary>
        ThinPressed,

        /// <summary>
        /// ScrollBar Button Style
        /// </summary>
        AltRaised,

        /// <summary>
        /// Pressed ScrollBar Button Style
        /// </summary>
        AltPressed,

        /// <summary>
        /// RadioButton Style
        /// </summary>
        RadioButton,

        //If you add any new Styles, update ClassicBorderDecorator.IsValidBorderStyle
    }
}

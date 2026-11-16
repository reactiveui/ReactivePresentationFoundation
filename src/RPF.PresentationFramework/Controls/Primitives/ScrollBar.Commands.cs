// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/ScrollBar.cs.
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <content>The scroll commands, which a standalone scroll bar answers itself and a scroll viewer answers for the scroll bars of its template.</content>
public partial class ScrollBar
{
    /// <summary>Identifies the command that scrolls one line up.</summary>
    public static readonly RoutedCommand LineUpCommand = new("LineUp", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line down.</summary>
    public static readonly RoutedCommand LineDownCommand = new("LineDown", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line left.</summary>
    public static readonly RoutedCommand LineLeftCommand = new("LineLeft", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one line right.</summary>
    public static readonly RoutedCommand LineRightCommand = new("LineRight", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page up.</summary>
    public static readonly RoutedCommand PageUpCommand = new("PageUp", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page down.</summary>
    public static readonly RoutedCommand PageDownCommand = new("PageDown", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page left.</summary>
    public static readonly RoutedCommand PageLeftCommand = new("PageLeft", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls one page right.</summary>
    public static readonly RoutedCommand PageRightCommand = new("PageRight", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the end of the content.</summary>
    public static readonly RoutedCommand ScrollToEndCommand = new("ScrollToEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the start of the content.</summary>
    public static readonly RoutedCommand ScrollToHomeCommand = new("ScrollToHome", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the right end.</summary>
    public static readonly RoutedCommand ScrollToRightEndCommand = new("ScrollToRightEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the left end.</summary>
    public static readonly RoutedCommand ScrollToLeftEndCommand = new("ScrollToLeftEnd", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the top.</summary>
    public static readonly RoutedCommand ScrollToTopCommand = new("ScrollToTop", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the bottom.</summary>
    public static readonly RoutedCommand ScrollToBottomCommand = new("ScrollToBottom", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the horizontal offset in its parameter.</summary>
    public static readonly RoutedCommand ScrollToHorizontalOffsetCommand = new("ScrollToHorizontalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the vertical offset in its parameter.</summary>
    public static readonly RoutedCommand ScrollToVerticalOffsetCommand = new("ScrollToVerticalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that moves the horizontal offset of a deferred scroll to its parameter; WPF names it DeferScrollToToHorizontalOffset.</summary>
    public static readonly RoutedCommand DeferScrollToHorizontalOffsetCommand = new("DeferScrollToToHorizontalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that moves the vertical offset of a deferred scroll to its parameter.</summary>
    public static readonly RoutedCommand DeferScrollToVerticalOffsetCommand = new("DeferScrollToVerticalOffset", typeof(ScrollBar));

    /// <summary>Identifies the command that scrolls to the point of the last right click on the track.</summary>
    public static readonly RoutedCommand ScrollHereCommand = new("ScrollHere", typeof(ScrollBar));

    /// <summary>Registers the class handlers and key gestures of the scroll commands a scroll bar answers.</summary>
    private static void RegisterCommands()
    {
        CommandManager.RegisterClassCommandBinding(typeof(ScrollBar), new(ScrollHereCommand, OnScrollCommand, OnQueryScrollHereCommand));
        RegisterCommand(LineUpCommand, Key.Up, ModifierKeys.None);
        RegisterCommand(LineDownCommand, Key.Down, ModifierKeys.None);
        RegisterCommand(PageUpCommand, Key.PageUp, ModifierKeys.None);
        RegisterCommand(PageDownCommand, Key.PageDown, ModifierKeys.None);
        RegisterCommand(ScrollToTopCommand, Key.Home, ModifierKeys.Control);
        RegisterCommand(ScrollToBottomCommand, Key.End, ModifierKeys.Control);
        RegisterCommand(LineLeftCommand, Key.Left, ModifierKeys.None);
        RegisterCommand(LineRightCommand, Key.Right, ModifierKeys.None);
        RegisterCommand(PageLeftCommand, Key.None, ModifierKeys.None);
        RegisterCommand(PageRightCommand, Key.None, ModifierKeys.None);
        RegisterCommand(ScrollToLeftEndCommand, Key.Home, ModifierKeys.None);
        RegisterCommand(ScrollToRightEndCommand, Key.End, ModifierKeys.None);
    }

    /// <summary>Registers the class handler of a scroll command and its key gesture.</summary>
    /// <param name="command">The command.</param>
    /// <param name="key">The key of the gesture, or none.</param>
    /// <param name="modifiers">The modifiers of the gesture.</param>
    private static void RegisterCommand(RoutedCommand command, Key key, ModifierKeys modifiers)
    {
        CommandManager.RegisterClassCommandBinding(typeof(ScrollBar), new(command, OnScrollCommand, OnQueryScrollCommand));
        if (key == Key.None)
        {
            return;
        }

        CommandManager.RegisterClassInputBinding(typeof(ScrollBar), new KeyBinding(command, key, modifiers));
    }

    /// <summary>Lets the scroll here command run on every scroll bar.</summary>
    /// <param name="target">The scroll bar.</param>
    /// <param name="args">The event data.</param>
    private static void OnQueryScrollHereCommand(object target, CanExecuteRoutedEventArgs args) => args.CanExecute = args.Command == ScrollHereCommand;

    /// <summary>Lets the other scroll commands run only on a standalone scroll bar; a scroll viewer answers them for its own.</summary>
    /// <param name="target">The scroll bar.</param>
    /// <param name="args">The event data.</param>
    private static void OnQueryScrollCommand(object target, CanExecuteRoutedEventArgs args) => args.CanExecute = ((ScrollBar)target).IsStandalone;

    /// <summary>Runs a scroll command: scroll here on any scroll bar, and the line, page and end commands of its orientation when standalone.</summary>
    /// <param name="target">The scroll bar.</param>
    /// <param name="args">The event data.</param>
    private static void OnScrollCommand(object target, ExecutedRoutedEventArgs args)
    {
        var scrollBar = (ScrollBar)target;
        if (args.Command == ScrollHereCommand)
        {
            scrollBar.ScrollToLastMousePoint();
        }

        if (!scrollBar.IsStandalone)
        {
            return;
        }

        if (scrollBar.Orientation == Orientation.Vertical)
        {
            scrollBar.RunVerticalCommand(args.Command);
        }
        else
        {
            scrollBar.RunHorizontalCommand(args.Command);
        }
    }

    /// <summary>Runs a command of a vertical standalone scroll bar.</summary>
    /// <param name="command">The command.</param>
    private void RunVerticalCommand(ICommand command)
    {
        if (command == LineUpCommand)
        {
            SmallDecrement();
        }
        else if (command == LineDownCommand)
        {
            SmallIncrement();
        }
        else if (command == PageUpCommand)
        {
            LargeDecrement();
        }
        else if (command == PageDownCommand)
        {
            LargeIncrement();
        }
        else if (command == ScrollToTopCommand)
        {
            ToMinimum();
        }
        else if (command == ScrollToBottomCommand)
        {
            ToMaximum();
        }
    }

    /// <summary>Runs a command of a horizontal standalone scroll bar.</summary>
    /// <param name="command">The command.</param>
    private void RunHorizontalCommand(ICommand command)
    {
        if (command == LineLeftCommand)
        {
            SmallDecrement();
        }
        else if (command == LineRightCommand)
        {
            SmallIncrement();
        }
        else if (command == PageLeftCommand)
        {
            LargeDecrement();
        }
        else if (command == PageRightCommand)
        {
            LargeIncrement();
        }
        else if (command == ScrollToLeftEndCommand)
        {
            ToMinimum();
        }
        else if (command == ScrollToRightEndCommand)
        {
            ToMaximum();
        }
    }

    /// <summary>Moves the value down by the small change, not below the minimum.</summary>
    private void SmallDecrement() => MoveTo(Math.Max(Value - SmallChange, Minimum), ScrollEventType.SmallDecrement);

    /// <summary>Moves the value up by the small change, not above the maximum.</summary>
    private void SmallIncrement() => MoveTo(Math.Min(Value + SmallChange, Maximum), ScrollEventType.SmallIncrement);

    /// <summary>Moves the value down by the large change, not below the minimum.</summary>
    private void LargeDecrement() => MoveTo(Math.Max(Value - LargeChange, Minimum), ScrollEventType.LargeDecrement);

    /// <summary>Moves the value up by the large change, not above the maximum.</summary>
    private void LargeIncrement() => MoveTo(Math.Min(Value + LargeChange, Maximum), ScrollEventType.LargeIncrement);

    /// <summary>Moves the value to the minimum.</summary>
    private void ToMinimum() => MoveTo(Minimum, ScrollEventType.First);

    /// <summary>Moves the value to the maximum.</summary>
    private void ToMaximum() => MoveTo(Maximum, ScrollEventType.Last);

    /// <summary>Sets a new value and raises the scroll event, when the value changes.</summary>
    /// <param name="newValue">The new value.</param>
    /// <param name="scrollEventType">The kind of scroll.</param>
    private void MoveTo(double newValue, ScrollEventType scrollEventType)
    {
        if (Value.CompareTo(newValue) == 0)
        {
            return;
        }

        Value = newValue;
        RaiseScrollEvent(scrollEventType);
    }
}

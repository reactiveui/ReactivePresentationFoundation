using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;

public class CommandConverterTests
{
    private readonly CommandConverter _converter = new();

    [Test]
    public async Task PublicSurfaceMatchesWpf()
    {
        Type type = typeof(CommandConverter);
        await Assert.That(type.IsPublic).IsTrue();
        await Assert.That(type.IsSealed).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(TypeConverter));
        await Assert.That(type.GetConstructor(Type.EmptyTypes)).IsNotNull();
        string[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => m.Name).Order().ToArray();
        await Assert.That(string.Join(",", methods)).IsEqualTo("CanConvertFrom,CanConvertTo,ConvertFrom,ConvertTo");
        await Assert.That(type.Assembly.GetName().Version!.ToString()).IsEqualTo("10.0.0.0");
        await Assert.That(FileVersionInfo()).StartsWith("10.0.13");
    }

    private static string FileVersionInfo() => System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(CommandConverter).Assembly.Location).ProductVersion!;

    [Test]
    [Arguments(typeof(string), true)]
    [Arguments(typeof(object), false)]
    [Arguments(typeof(ICommand), false)]
    [Arguments(typeof(int), false)]
    public async Task CanConvertFromChecksSourceType(Type sourceType, bool expected)
    {
        await Assert.That(_converter.CanConvertFrom(null, sourceType)).IsEqualTo(expected);
        await Assert.That(_converter.CanConvertFrom(new TestContext(), sourceType)).IsEqualTo(expected);
    }

    [Test]
    public async Task CanConvertToRequiresKnownOwnerInContext()
    {
        foreach (RoutedCommand command in new[] { ApplicationCommands.Copy, NavigationCommands.BrowseBack, ComponentCommands.MoveDown, EditingCommands.ToggleBold, MediaCommands.Play })
        {
            await Assert.That(_converter.CanConvertTo(new TestContext(command), typeof(string))).IsTrue();
            await Assert.That(_converter.CanConvertTo(new TestContext(command), typeof(object))).IsFalse();
        }
        await Assert.That(_converter.CanConvertTo(null, typeof(string))).IsFalse();
        await Assert.That(_converter.CanConvertTo(new TestContext(), typeof(string))).IsFalse();
        await Assert.That(_converter.CanConvertTo(new TestContext(new RoutedCommand("Copy", typeof(CustomCommands))), typeof(string))).IsFalse();
        await Assert.That(_converter.CanConvertTo(new TestContext(new RoutedCommand()), typeof(string))).IsFalse();
    }

    [Test]
    public async Task ConvertFromResolvesUnqualifiedCommandsAndWhitespace()
    {
        await Assert.That(_converter.ConvertFrom(null, CultureInfo.InvariantCulture, "Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(_converter.ConvertFrom(null, CultureInfo.GetCultureInfo("tr-TR"), "  BrowseBack  ")).IsSameReferenceAs(NavigationCommands.BrowseBack);
        await Assert.That(_converter.ConvertFrom(null, null, "MoveDown")).IsSameReferenceAs(ComponentCommands.MoveDown);
        await Assert.That(_converter.ConvertFrom(null, null, "ToggleBold")).IsSameReferenceAs(EditingCommands.ToggleBold);
        await Assert.That(_converter.ConvertFrom(null, null, "Play")).IsSameReferenceAs(MediaCommands.Play);
        await Assert.That(_converter.ConvertFrom(null, null, "")).IsNull();
        await Assert.That(() => _converter.ConvertFrom(null, null, " ")).Throws<NotSupportedException>();
        await Assert.That(() => _converter.ConvertFrom(null, null, "copy")).Throws<NotSupportedException>();
        await Assert.That(() => _converter.ConvertFrom(null, null, null!)).Throws<NotSupportedException>();
        await Assert.That(() => _converter.ConvertFrom(null, null, 1)).Throws<NotSupportedException>();
        await Assert.That(_converter.ConvertFrom(null, null, "ApplicationCommands.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
    }

    [Test]
    public async Task ConvertFromResolvesOwnerThroughXamlTypeResolver()
    {
        var context = new TestContext(resolver: new Resolver());
        await Assert.That(_converter.ConvertFrom(context, null, "ApplicationCommands.Copy")).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(_converter.ConvertFrom(context, null, "CustomCommands.Property")).IsSameReferenceAs(CustomCommands.Property);
        await Assert.That(_converter.ConvertFrom(context, null, "CustomCommands.Field")).IsSameReferenceAs(CustomCommands.Field);
        await Assert.That(() => _converter.ConvertFrom(context, null, "CustomCommands.Missing")).Throws<NotSupportedException>();
        await Assert.That(() => _converter.ConvertFrom(context, null, "CustomCommands. Property")).Throws<NotSupportedException>();
    }

    [Test]
    public async Task BuiltInControlCommandsUsePublicMemberNames()
    {
        var context = new TestContext(resolver: new Resolver());
        await Assert.That(_converter.ConvertFrom(context, null, "Slider.IncreaseLarge")).IsSameReferenceAs(Slider.IncreaseLarge);
        await Assert.That(_converter.ConvertFrom(context, null, "Slider.MinimizeValue")).IsSameReferenceAs(Slider.MinimizeValue);
        await Assert.That(_converter.ConvertFrom(context, null, "ScrollBar.PageDownCommand")).IsSameReferenceAs(ScrollBar.PageDownCommand);
        await Assert.That(_converter.ConvertFrom(context, null, "ScrollBar.ScrollHereCommand")).IsSameReferenceAs(ScrollBar.ScrollHereCommand);
        await Assert.That(() => _converter.ConvertFrom(context, null, "Slider.PageDownCommand")).Throws<NotSupportedException>();
        foreach (var field in typeof(ScrollBar).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.FieldType == typeof(RoutedCommand)))
        {
            await Assert.That(_converter.ConvertFrom(context, null, $"ScrollBar.{field.Name}")).IsSameReferenceAs(field.GetValue(null));
        }

        foreach (var property in typeof(Slider).GetProperties(BindingFlags.Public | BindingFlags.Static).Where(property => property.PropertyType == typeof(RoutedCommand)))
        {
            await Assert.That(_converter.ConvertFrom(context, null, $"Slider.{property.Name}")).IsSameReferenceAs(property.GetValue(null));
        }
    }

    [Test]
    public async Task KeyBindingXamlAllowsEmptyCommandsAndIncompleteGestures()
    {
        object? emptyCommand = new();
        object? omittedCommand = new();
        object? knownCommand = null;
        object? clearedCommand = new();
        KeyGesture? unmodified = null;
        KeyGesture? modifiersOnly = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                const string xaml = "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><Grid.InputBindings>" +
                    "<KeyBinding Command='' Key='A'/><KeyBinding Key='F9'/><KeyBinding Command='Copy'/><KeyBinding Modifiers='Control'/>" +
                    "</Grid.InputBindings></Grid>";
                var grid = (Grid)XamlReader.Parse(xaml);
                var first = (KeyBinding)grid.InputBindings[0];
                var second = (KeyBinding)grid.InputBindings[1];
                var third = (KeyBinding)grid.InputBindings[2];
                var fourth = (KeyBinding)grid.InputBindings[3];
                emptyCommand = first.Command;
                omittedCommand = second.Command;
                knownCommand = third.Command;
                first.Command = ApplicationCommands.Copy;
                first.Command = null!;
                clearedCommand = first.Command;
                unmodified = (KeyGesture)first.Gesture;
                modifiersOnly = (KeyGesture)fourth.Gesture;
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(emptyCommand).IsNull();
        await Assert.That(omittedCommand).IsNull();
        await Assert.That(knownCommand).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(clearedCommand).IsNull();
        await Assert.That(unmodified!.Key).IsEqualTo(Key.A);
        await Assert.That(unmodified.Modifiers).IsEqualTo(ModifierKeys.None);
        await Assert.That(modifiersOnly!.Key).IsEqualTo(Key.None);
        await Assert.That(modifiersOnly.Modifiers).IsEqualTo(ModifierKeys.Control);
    }

    [Test]
    public async Task NotACommandSuppressesLocalShortcutButAllowsAncestor()
    {
        int localCalls = 0;
        int ancestorCalls = 0;
        int sentinelQueries = 0;
        bool localHandled = true;
        bool finalHandled = false;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var parent = new StackPanel();
                var target = new TextBox();
                parent.Children.Add(target);
                using var source = new HwndSource(new HwndSourceParameters("RPF command oracle") { Width = 1, Height = 1 });
                source.RootVisual = parent;
                var local = new RoutedCommand("Local", typeof(CommandConverterTests));
                var ancestor = new RoutedCommand("Ancestor", typeof(CommandConverterTests));
                target.InputBindings.Add(new KeyBinding(local, Key.F10, ModifierKeys.None));
                target.InputBindings.Add(new KeyBinding(ApplicationCommands.NotACommand, Key.F10, ModifierKeys.None));
                target.CommandBindings.Add(new CommandBinding(local, (_, _) => localCalls++));
                target.CommandBindings.Add(new CommandBinding(ApplicationCommands.NotACommand, (_, _) => { }, (_, args) => { sentinelQueries++; args.CanExecute = true; }));
                parent.InputBindings.Add(new KeyBinding(ancestor, Key.F10, ModifierKeys.None));
                parent.CommandBindings.Add(new CommandBinding(ancestor, (_, _) => ancestorCalls++));
                var key = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.F10) { RoutedEvent = Keyboard.KeyDownEvent };
                var translate = typeof(CommandManager).GetMethod("TranslateInput", BindingFlags.NonPublic | BindingFlags.Static)!;
                translate.Invoke(null, [target, key]);
                localHandled = key.Handled;
                if (!key.Handled)
                {
                    translate.Invoke(null, [parent, key]);
                }

                finalHandled = key.Handled;
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(localCalls).IsEqualTo(0);
        await Assert.That(sentinelQueries).IsEqualTo(0);
        await Assert.That(localHandled).IsFalse();
        await Assert.That(ancestorCalls).IsEqualTo(1);
        await Assert.That(finalHandled).IsTrue();
    }

    [Test]
    public async Task ConvertToUsesCommandOwnerNotContext()
    {
        await Assert.That(_converter.ConvertTo(null, CultureInfo.GetCultureInfo("tr-TR"), ApplicationCommands.Copy, typeof(string))).IsEqualTo("Copy");
        await Assert.That(_converter.ConvertTo(new TestContext(), null, NavigationCommands.BrowseBack, typeof(string))).IsEqualTo("BrowseBack");
        await Assert.That(_converter.ConvertTo(null, null, new RoutedCommand("Copy", typeof(CustomCommands)), typeof(string))).IsEqualTo("");
        await Assert.That(_converter.ConvertTo(null, null, new RoutedCommand(), typeof(string))).IsEqualTo("");
        await Assert.That(_converter.ConvertTo(null, null, null, typeof(string))).IsEqualTo("");
        await Assert.That(_converter.ConvertTo(null, null, 5, typeof(string))).IsEqualTo("");
        await Assert.That(() => _converter.ConvertTo(null, null, ApplicationCommands.Copy, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => _converter.ConvertTo(null, null, ApplicationCommands.Copy, typeof(int))).Throws<NotSupportedException>();
    }

    [Test]
    public async Task TypeConverterRoundTripKnownCommand()
    {
        TypeConverter converter = _converter;
        object? text = converter.ConvertTo(null, CultureInfo.InvariantCulture, ApplicationCommands.Copy, typeof(string));
        await Assert.That(text).IsEqualTo("Copy");
        await Assert.That(converter.ConvertFrom(null, CultureInfo.InvariantCulture, text!)).IsSameReferenceAs(ApplicationCommands.Copy);
    }

    [Test]
    public async Task EditingCommandInternalTokens()
    {
        var context = new TestContext(resolver: new Resolver());
        foreach (string token in new[] { "ApplyFontSize", "ApplyFontFamily", "ApplyForeground", "ApplyBackground" })
        {
            object? first = _converter.ConvertFrom(null, null, token);
            object? second = _converter.ConvertFrom(null, null, token);
            object? qualified = _converter.ConvertFrom(context, null, "EditingCommands." + token);
            var command = (RoutedUICommand)first!;
            Console.WriteLine($"{token}: Name={command.Name}; OwnerType={command.OwnerType}; Text={command.Text}; Gestures={command.InputGestures.Count}; RepeatSame={ReferenceEquals(first, second)}; QualifiedSame={ReferenceEquals(first, qualified)}");
            await Assert.That(command.Name).IsEqualTo(token);
            await Assert.That(command.OwnerType).IsEqualTo(typeof(EditingCommands));
            await Assert.That(command.Text).IsEqualTo(token);
            await Assert.That(command.InputGestures.Count).IsEqualTo(0);
            await Assert.That(ReferenceEquals(first, second)).IsTrue();
            await Assert.That(ReferenceEquals(first, qualified)).IsTrue();
        }
    }

    [Test]
    public async Task XamlReaderResolvesCommands()
    {
        object? value = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { value = ((KeyBinding)XamlReader.Parse("<KeyBinding xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Command='ApplicationCommands.Copy' />")).Command; }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(value).IsSameReferenceAs(ApplicationCommands.Copy);
    }

    [Test]
    public async Task TypeDescriptorConverterMetadata()
    {
        const string converterName = "System.Windows.Input.CommandConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null";
        foreach (Type type in new[] { typeof(RoutedCommand), typeof(RoutedUICommand), typeof(ICommand) })
        {
            Type converterType = TypeDescriptor.GetConverter(type).GetType();
            TypeConverterAttribute[] attributes = type.GetCustomAttributes<TypeConverterAttribute>(false).ToArray();
            await Assert.That(converterType).IsEqualTo(typeof(CommandConverter));
            await Assert.That(attributes.Length).IsEqualTo(1);
            await Assert.That(attributes[0].ConverterTypeName).IsEqualTo(converterName);
        }
        await Assert.That(TypeDescriptor.GetConverter(typeof(CommandConverter)).GetType()).IsEqualTo(typeof(TypeConverter));
        await Assert.That(TypeDescriptor.GetConverter(typeof(KeyBinding)).GetType()).IsEqualTo(typeof(TypeConverter));
        PropertyDescriptor property = TypeDescriptor.GetProperties(typeof(KeyBinding))["Command"]!;
        await Assert.That(property.Converter.GetType()).IsEqualTo(typeof(CommandConverter));
        await Assert.That(((TypeConverterAttribute)property.Attributes[typeof(TypeConverterAttribute)]!).ConverterTypeName).IsEqualTo(converterName);
    }

    [Test]
    public async Task XamlCommandNameResolutionCases()
    {
        foreach (string commandText in new[] { "Copy", "ApplicationCommands.Copy", "NoSuchOwner.Copy", "EditingCommands.ApplyFontSize", "NoSuchCommand", "copy", "" })
        {
            object? value = null;
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try { value = ((KeyBinding)XamlReader.Parse($"<KeyBinding xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Command='{commandText}' />")).Command; }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            switch (commandText)
            {
                case "Copy":
                case "ApplicationCommands.Copy":
                    await Assert.That(error).IsNull();
                    await Assert.That(value).IsSameReferenceAs(ApplicationCommands.Copy);
                    break;
                case "EditingCommands.ApplyFontSize":
                    await Assert.That(error).IsNull();
                    await Assert.That(value).IsSameReferenceAs(_converter.ConvertFrom(null, null, "ApplyFontSize"));
                    break;
                case "":
                    await Assert.That(error).IsNull();
                    await Assert.That(value).IsNull();
                    break;
                default:
                    await Assert.That(error!.GetType()).IsEqualTo(typeof(XamlParseException));
                    await Assert.That(error.InnerException!.GetType().FullName).IsEqualTo(commandText == "NoSuchOwner.Copy" ? "System.Xaml.XamlParseException" : "System.NotSupportedException");
                    break;
            }
        }
    }

    [Test]
    public async Task ClearingCommandDuringMatchSkipsRemainingLocalBindings()
    {
        int earlierCalls = 0;
        int fallbackCalls = 0;
        bool handled = false;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var target = new StackPanel();
                using var source = new HwndSource(new HwndSourceParameters("RPF gesture oracle") { Width = 1, Height = 1 });
                source.RootVisual = target;
                var earlier = new RoutedCommand();
                var fallback = new RoutedCommand("Fallback", typeof(CommandConverterTests), new InputGestureCollection { new KeyGesture(Key.F9) });
                var gesture = new ClearingGesture();
                var clearing = new InputBinding(earlier, gesture);
                gesture.Binding = clearing;
                target.InputBindings.Add(new KeyBinding(earlier, Key.F9, ModifierKeys.None));
                target.InputBindings.Add(clearing);
                target.CommandBindings.Add(new CommandBinding(earlier, (_, _) => earlierCalls++));
                target.CommandBindings.Add(new CommandBinding(fallback, (_, _) => fallbackCalls++));
                var key = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.F9) { RoutedEvent = Keyboard.KeyDownEvent };
                typeof(CommandManager).GetMethod("TranslateInput", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [target, key]);
                handled = key.Handled;
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(earlierCalls).IsEqualTo(0);
        await Assert.That(fallbackCalls).IsEqualTo(1);
        await Assert.That(handled).IsTrue();
    }

    [Test]
    public async Task GestureMatchObservesReplacedInputBinding()
    {
        int earlierCalls = 0;
        int replacementCalls = 0;
        bool handled = false;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var target = new StackPanel();
                using var source = new HwndSource(new HwndSourceParameters("RPF live binding oracle") { Width = 1, Height = 1 });
                source.RootVisual = target;
                var earlier = new RoutedCommand();
                var replacement = new RoutedCommand();
                target.InputBindings.Add(new KeyBinding(earlier, Key.F9, ModifierKeys.None));
                target.InputBindings.Add(new InputBinding(earlier, new ReplacingGesture(target.InputBindings, new KeyBinding(replacement, Key.F9, ModifierKeys.None))));
                target.CommandBindings.Add(new CommandBinding(earlier, (_, _) => earlierCalls++));
                target.CommandBindings.Add(new CommandBinding(replacement, (_, _) => replacementCalls++));
                var key = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.F9) { RoutedEvent = Keyboard.KeyDownEvent };
                typeof(CommandManager).GetMethod("TranslateInput", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [target, key]);
                handled = key.Handled;
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(earlierCalls).IsEqualTo(0);
        await Assert.That(replacementCalls).IsEqualTo(1);
        await Assert.That(handled).IsTrue();
    }

    [Test]
    public async Task ClearedBindingCarriesTargetAndParameterToCommandGesture()
    {
        object? observedParameter = null;
        object? observedSource = null;
        bool handled = false;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var routeTarget = new StackPanel();
                var commandTarget = new Button();
                routeTarget.Children.Add(commandTarget);
                using var source = new HwndSource(new HwndSourceParameters("RPF command context oracle") { Width = 1, Height = 1 });
                source.RootVisual = routeTarget;
                var fallback = new RoutedCommand("Fallback", typeof(CommandConverterTests), new InputGestureCollection { new KeyGesture(Key.F9) });
                var gesture = new ClearingGesture();
                var clearing = new InputBinding(new RoutedCommand(), gesture) { CommandTarget = commandTarget, CommandParameter = "payload" };
                gesture.Binding = clearing;
                routeTarget.InputBindings.Add(clearing);
                routeTarget.CommandBindings.Add(new CommandBinding(fallback, (_, _) => { }));
                commandTarget.CommandBindings.Add(new CommandBinding(fallback, (_, args) =>
                {
                    observedParameter = args.Parameter;
                    observedSource = args.OriginalSource;
                }));
                var key = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.F9) { RoutedEvent = Keyboard.KeyDownEvent };
                typeof(CommandManager).GetMethod("TranslateInput", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [routeTarget, key]);
                handled = key.Handled && ReferenceEquals(observedSource, commandTarget);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        await Assert.That(error).IsNull();
        await Assert.That(observedParameter).IsEqualTo("payload");
        await Assert.That(handled).IsTrue();
    }

    private sealed class ReplacingGesture(InputBindingCollection bindings, InputBinding replacement) : InputGesture
    {
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            bindings[0] = replacement;
            return false;
        }
    }

    private sealed class ClearingGesture : InputGesture
    {
        public InputBinding Binding { get; set; } = null!;
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            Binding.Command = null!;
            return true;
        }
    }

    private sealed class TestContext(object? instance = null, IXamlTypeResolver? resolver = null) : ITypeDescriptorContext
    {
        public IContainer? Container => null;
        public object? Instance => instance;
        public PropertyDescriptor? PropertyDescriptor => null;
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? resolver : null;
        public bool OnComponentChanging() => true;
        public void OnComponentChanged() { }
    }

    private sealed class Resolver : IXamlTypeResolver
    {
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName switch
        {
            "ApplicationCommands" => typeof(ApplicationCommands),
            "EditingCommands" => typeof(EditingCommands),
            "Slider" => typeof(Slider),
            "ScrollBar" => typeof(ScrollBar),
            "CustomCommands" => typeof(CustomCommands),
            _ => throw new InvalidOperationException(qualifiedTypeName),
        };
    }

    public static class CustomCommands
    {
        public static ICommand Property { get; } = new RoutedCommand("Property", typeof(CustomCommands));
        public static readonly ICommand Field = new RoutedCommand("Field", typeof(CustomCommands));
    }
}

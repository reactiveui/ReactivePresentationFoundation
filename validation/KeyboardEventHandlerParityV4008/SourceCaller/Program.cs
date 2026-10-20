using System.Windows.Input;

var sender = new object();
var value = new KeyboardEventArgs(Keyboard.PrimaryDevice, int.MinValue);
object? observedSender = null;
KeyboardEventArgs? observedValue = null;
KeyboardEventHandler handler = (actualSender, actualValue) =>
{
    observedSender = actualSender;
    observedValue = actualValue;
};
handler(sender, value);
if (!ReferenceEquals(sender, observedSender) || !ReferenceEquals(value, observedValue))
{
    return 1;
}

Console.WriteLine($"PASS source caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

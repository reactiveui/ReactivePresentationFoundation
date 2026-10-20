using System.Windows.Input;

var value = new KeyboardEventArgs(Keyboard.PrimaryDevice, 4008);
var calls = 0;
KeyboardEventHandler handler = (_, actualValue) =>
{
    if (ReferenceEquals(value, actualValue))
    {
        calls++;
    }
};
handler(new object(), value);
if (calls != 1)
{
    return 1;
}

Console.WriteLine($"PASS package caller {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
return 0;

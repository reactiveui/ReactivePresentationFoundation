using System.Windows.Controls;

public static class DatePickerDateValidationErrorReferenceCaller
{
    public static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Verify()
    {
        Construction();
        NullValues();
        FlagTransitions();
        Inheritance();
    }

    public static void Construction()
    {
        var exception = new FormatException("invalid date", new ApplicationException("inner"));
        var text = new string(new[] { 'x', '\0', '\ud800', 'z' });
        var args = new DatePickerDateValidationErrorEventArgs(exception, text);
        Check(ReferenceEquals(exception, args.Exception), "exception identity");
        Check(ReferenceEquals(text, args.Text), "text identity without parsing or normalization");
        Check(!args.ThrowException, "default false");
        Check(ReferenceEquals(args.Exception.InnerException, exception.InnerException), "inner exception identity");
        var empty = new DatePickerDateValidationErrorEventArgs(new Exception(), string.Empty);
        Check(empty.Text == string.Empty && !empty.ThrowException, "empty text accepted");
    }

    public static void NullValues()
    {
        var neither = new DatePickerDateValidationErrorEventArgs(null!, null!);
        Check(neither.Exception is null && neither.Text is null && !neither.ThrowException, "both null accepted");
        neither.ThrowException = true;
        Check(neither.ThrowException && neither.Exception is null, "true does not veto null exception");
        neither.ThrowException = true;
        neither.ThrowException = false;
        Check(!neither.ThrowException && neither.Text is null, "null values preserved across flags");
        var noException = new DatePickerDateValidationErrorEventArgs(null!, "bad");
        noException.ThrowException = true;
        Check(noException.ThrowException && noException.Text == "bad", "null exception alone accepted");
        var exception = new Exception("message");
        var noText = new DatePickerDateValidationErrorEventArgs(exception, null!);
        Check(ReferenceEquals(noText.Exception, exception) && noText.Text is null, "null text alone accepted");
    }

    public static void FlagTransitions()
    {
        var exception = new ArgumentOutOfRangeException("date");
        var args = new DatePickerDateValidationErrorEventArgs(exception, "invalid");
        foreach (var value in new[] { false, true, true, false, false, true })
        {
            args.ThrowException = value;
            Check(args.ThrowException == value, "unconditional flag assignment");
            Check(ReferenceEquals(args.Exception, exception) && args.Text == "invalid", "payload unchanged");
        }
        Check(!new DatePickerDateValidationErrorEventArgs(exception, "invalid").ThrowException, "instances have independent flags");
    }

    public static void Inheritance()
    {
        EventArgs args = new Derived(null!, null!);
        Check(args is DatePickerDateValidationErrorEventArgs, "public unsealed EventArgs subclass");
        var derived = (Derived)args;
        derived.ThrowException = true;
        Check(derived.ThrowException && derived.Exception is null && derived.Text is null, "derived construction and flag");
    }

    private sealed class Derived(Exception exception, string text) : DatePickerDateValidationErrorEventArgs(exception, text);
}

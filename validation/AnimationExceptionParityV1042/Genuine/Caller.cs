using System.Windows;
using System.Windows.Media.Animation;

public static class Caller
{
    public static void Verify(AnimationException exception, AnimationClock clock, DependencyProperty property, IAnimatable target, Exception inner)
    {
        if (!ReferenceEquals(exception.Clock, clock) || !ReferenceEquals(exception.Property, property) || !ReferenceEquals(exception.Target, target) || !ReferenceEquals(exception.InnerException, inner))
            throw new InvalidOperationException("Genuine reference caller lost animation failure context.");
        if (exception is not SystemException || exception.GetType() != typeof(AnimationException))
            throw new InvalidOperationException("Wrong exception identity.");
    }
}

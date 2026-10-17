using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Media.Animation;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public void LiveEvaluationRetainsExactContext(bool second, bool compose) => Probe.VerifyLiveFailure(second, compose);

    [Test]
    public void DirectClockAndInitialAttachmentRemainUnwrapped()
    {
        var state = new Probe.State { Throw = true };
        var clock = new Probe.FaultAnimation(state).CreateClock();
        var direct = Probe.Capture(() => clock.GetCurrentValue(0d, 0d));
        var target = new Probe.Target();
        var attachment = Probe.Capture(() => target.ApplyAnimationClock(Probe.Target.ValueProperty, clock));
        Check(ReferenceEquals(direct, state.Failure) && ReferenceEquals(attachment, state.Failure), "Initial/direct evaluation must preserve original exception.");
    }

    [Test]
    public void UnrelatedClockSubscriberRemainsUnwrapped()
    {
        var clock = new Probe.FaultAnimation(new Probe.State()).CreateClock();
        var target = new Probe.Target();
        target.ApplyAnimationClock(Probe.Target.ValueProperty, clock);
        var sentinel = new ApplicationException("external subscriber");
        clock.CurrentTimeInvalidated += (_, _) => throw sentinel;
        var exception = Probe.Capture(() => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(250), TimeSeekOrigin.BeginTime));
        Check(ReferenceEquals(exception, sentinel), "External subscriber was wrapped.");
    }

    [Test]
    public void NestedExceptionIsPreservedWithoutUnwrapping()
    {
        var sentinel = new TargetInvocationException(new InvalidOperationException("nested"));
        var exception = Probe.VerifyLiveFailure(failure: sentinel);
        Check(ReferenceEquals(exception.InnerException, sentinel), "Inner exception was unwrapped.");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public void PropertyUpdateFailuresInsideTimingBoundaryAreWrapped(bool coercion)
    {
        var owner = new CallbackTarget();
        var clock = new Probe.FaultAnimation(new Probe.State()).CreateClock();
        owner.ApplyAnimationClock(CallbackTarget.ValueProperty, clock);
        var sentinel = new InvalidOperationException("property update sentinel");
        if (coercion) owner.Coercion = () => throw sentinel;
        else owner.ChangedCallback = () => throw sentinel;
        var result = Probe.Capture(() => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(250), TimeSeekOrigin.BeginTime));
        Check(result is AnimationException, "Property update escaped timing boundary.");
        Caller.Verify((AnimationException)result, clock, CallbackTarget.ValueProperty, owner, sentinel);
    }

    [Test]
    [Arguments("", "en-US")]
    [Arguments("", "fr-FR")]
    [Arguments("cs", "en-US")]
    [Arguments("cs", "fr-FR")]
    [Arguments("de", "en-US")]
    [Arguments("de", "fr-FR")]
    [Arguments("es", "en-US")]
    [Arguments("es", "fr-FR")]
    [Arguments("fr", "en-US")]
    [Arguments("fr", "fr-FR")]
    [Arguments("it", "en-US")]
    [Arguments("it", "fr-FR")]
    [Arguments("ja", "en-US")]
    [Arguments("ja", "fr-FR")]
    [Arguments("ko", "en-US")]
    [Arguments("ko", "fr-FR")]
    [Arguments("pl", "en-US")]
    [Arguments("pl", "fr-FR")]
    [Arguments("pt-BR", "en-US")]
    [Arguments("pt-BR", "fr-FR")]
    [Arguments("ru", "en-US")]
    [Arguments("ru", "fr-FR")]
    [Arguments("tr", "en-US")]
    [Arguments("tr", "fr-FR")]
    [Arguments("zh-Hans", "en-US")]
    [Arguments("zh-Hans", "fr-FR")]
    [Arguments("zh-Hant", "en-US")]
    [Arguments("zh-Hant", "fr-FR")]
    [Arguments("en-US", "en-US")]
    [Arguments("en-US", "fr-FR")]
    [Arguments("fr-CA", "en-US")]
    [Arguments("fr-CA", "fr-FR")]
    public void LocalizedDiagnosticMatchesOfficialSource(string uiCulture, string formattingCulture)
    {
        var previousUi = CultureInfo.CurrentUICulture;
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(uiCulture);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(formattingCulture);
            // These embedded excerpts come from pinned official WPF XML, never product resources.
            string sourceCulture = uiCulture switch { "en-US" => "", "fr-CA" => "fr", _ => uiCulture };
            string resource = sourceCulture.Length == 0 ? "Official.Animation_Exception.resx.txt" : $"Official.Animation_Exception.{sourceCulture}.xlf";
            using var stream = typeof(Contracts).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing independent source: {resource}");
            var source = XDocument.Load(stream);
            var template = source.Descendants(sourceCulture.Length == 0 ? "value" : "target").Single().Value;
            var expected = string.Format(CultureInfo.CurrentCulture, template, "Value", typeof(Probe.Target).FullName, typeof(Probe.FaultAnimation).FullName);
            var exception = Probe.VerifyLiveFailure();
            Check(exception.Message == expected, $"Official Animation_Exception differs for UI={uiCulture}, formatting={formattingCulture}. Expected: {expected}; actual: {exception.Message}");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUi;
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Test]
    public void LegacyDeserializationRestoresBaseStateAndLeavesContextNull()
    {
        var original = Probe.VerifyLiveFailure();
#pragma warning disable SYSLIB0050, SYSLIB0051
        var info = new SerializationInfo(typeof(AnimationException), new FormatterConverter());
        original.GetObjectData(info, default);
        var constructor = typeof(AnimationException).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(SerializationInfo), typeof(StreamingContext)], null)!;
        var restored = (AnimationException)constructor.Invoke([info, default(StreamingContext)]);
#pragma warning restore SYSLIB0050, SYSLIB0051
        Check(restored.Clock is null && restored.Property is null && restored.Target is null, "Transient animation state was serialized.");
        Check(restored.Message == original.Message && ReferenceEquals(restored.InnerException, original.InnerException) && restored.HResult == original.HResult, "Base serialization state differs.");
    }

    private static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    private sealed class CallbackTarget : Animatable
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("CallbackValue", typeof(double), typeof(CallbackTarget), new global::System.Windows.PropertyMetadata(0d, OnChanged, Coerce));
        internal Action? Coercion;
        internal Action? ChangedCallback;
        protected override Freezable CreateInstanceCore() => new CallbackTarget();
        private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) => ((CallbackTarget)target).ChangedCallback?.Invoke();
        private static object Coerce(DependencyObject target, object value)
        {
            ((CallbackTarget)target).Coercion?.Invoke();
            return value;
        }
    }
}

using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

// Build once against the genuine reference, retain that DLL unchanged for candidate execution.
public sealed class EnumSignatures
{
    public AsyncContentLoadedState AsyncContentLoadedState;
    public AutomationNotificationKind AutomationNotificationKind;
    public AutomationNotificationProcessing AutomationNotificationProcessing;
    public DockPosition DockPosition;
    public ExpandCollapseState ExpandCollapseState;
    public OrientationType OrientationType;
    public RowOrColumnMajor RowOrColumnMajor;
    public ScrollAmount ScrollAmount;
    public StructureChangeType StructureChangeType;
    public SupportedTextSelection SupportedTextSelection;
    public SynchronizedInputType SynchronizedInputType;
    public ToggleState ToggleState;
    public TreeScope TreeScope;
    public WindowInteractionState WindowInteractionState;
    public WindowVisualState WindowVisualState;
    public TextPatternRangeEndpoint TextPatternRangeEndpoint;
    public TextUnit TextUnit;
    public AnimationStyle AnimationStyle;
    public BulletStyle BulletStyle;
    public CapStyle CapStyle;
    public FlowDirections FlowDirections;
    public HorizontalTextAlignment HorizontalTextAlignment;
    public OutlineStyles OutlineStyles;
    public TextDecorationLineStyle TextDecorationLineStyle;
    public ProviderOptions ProviderOptions;

    public static AsyncContentLoadedState Identity(AsyncContentLoadedState value) => value;
    public static AutomationNotificationKind Identity(AutomationNotificationKind value) => value;
    public static AutomationNotificationProcessing Identity(AutomationNotificationProcessing value) => value;
    public static DockPosition Identity(DockPosition value) => value;
    public static ExpandCollapseState Identity(ExpandCollapseState value) => value;
    public static OrientationType Identity(OrientationType value) => value;
    public static RowOrColumnMajor Identity(RowOrColumnMajor value) => value;
    public static ScrollAmount Identity(ScrollAmount value) => value;
    public static StructureChangeType Identity(StructureChangeType value) => value;
    public static SupportedTextSelection Identity(SupportedTextSelection value) => value;
    public static SynchronizedInputType Identity(SynchronizedInputType value) => value;
    public static ToggleState Identity(ToggleState value) => value;
    public static TreeScope Identity(TreeScope value) => value;
    public static WindowInteractionState Identity(WindowInteractionState value) => value;
    public static WindowVisualState Identity(WindowVisualState value) => value;
    public static TextPatternRangeEndpoint Identity(TextPatternRangeEndpoint value) => value;
    public static TextUnit Identity(TextUnit value) => value;
    public static AnimationStyle Identity(AnimationStyle value) => value;
    public static BulletStyle Identity(BulletStyle value) => value;
    public static CapStyle Identity(CapStyle value) => value;
    public static FlowDirections Identity(FlowDirections value) => value;
    public static HorizontalTextAlignment Identity(HorizontalTextAlignment value) => value;
    public static OutlineStyles Identity(OutlineStyles value) => value;
    public static TextDecorationLineStyle Identity(TextDecorationLineStyle value) => value;
    public static ProviderOptions Identity(ProviderOptions value) => value;
}

public static class EnumExercise
{
    public static string Run()
    {
        Type[] types = [typeof(AsyncContentLoadedState), typeof(AutomationNotificationKind),
            typeof(AutomationNotificationProcessing), typeof(DockPosition), typeof(ExpandCollapseState),
            typeof(OrientationType), typeof(RowOrColumnMajor), typeof(ScrollAmount), typeof(StructureChangeType),
            typeof(SupportedTextSelection), typeof(SynchronizedInputType), typeof(ToggleState), typeof(TreeScope),
            typeof(WindowInteractionState), typeof(WindowVisualState), typeof(TextPatternRangeEndpoint), typeof(TextUnit),
            typeof(AnimationStyle), typeof(BulletStyle), typeof(CapStyle), typeof(FlowDirections),
            typeof(HorizontalTextAlignment), typeof(OutlineStyles), typeof(TextDecorationLineStyle), typeof(ProviderOptions)];
        var owner = types[0].Assembly;
        if (types.Any(t => t.Assembly != owner || !t.IsEnum || Enum.GetUnderlyingType(t) != typeof(int)))
            throw new InvalidDataException("Enums must resolve to the same Int32 enum owner.");
        if (!typeof(SupportedTextSelection).IsDefined(typeof(FlagsAttribute), false) ||
            typeof(SynchronizedInputType).IsDefined(typeof(FlagsAttribute), false))
            throw new InvalidDataException("SupportedTextSelection / SynchronizedInputType Flags mismatch.");
        var observations = types.Select(t =>
        {
            var names = Enum.GetNames(t);
            var values = Enum.GetValues(t);
            if (names.Length != values.Length) throw new InvalidDataException("Enum names/value count mismatch.");
            var identity = typeof(EnumSignatures).GetMethod("Identity", [t])!;
            var slot = typeof(EnumSignatures).GetField(t.Name)!;
            if (slot.FieldType != t || identity.ReturnType != t || identity.GetParameters()[0].ParameterType != t)
                throw new InvalidDataException("Genuine-compiled signature did not bind.");
            var holder = new EnumSignatures();
            var members = names.Select((name, i) =>
            {
                var value = values.GetValue(i)!;
                var field = t.GetField(name)!;
                if (Convert.ToInt32(value, CultureInfo.InvariantCulture) != (int)field.GetRawConstantValue()! ||
                    !Enum.Parse(t, name).Equals(value) || !identity.Invoke(null, [value])!.Equals(value))
                    throw new InvalidDataException("Enum value, literal, parse or typed identity mismatch.");
                slot.SetValue(holder, value);
                if (!slot.GetValue(holder)!.Equals(value)) throw new InvalidDataException("Typed field roundtrip failed.");
                return new { name, value = Convert.ToInt32(value, CultureInfo.InvariantCulture),
                    flags = field.Attributes.ToString(), attributes = Attributes(field) };
            }).ToArray();
            return new { name = t.FullName, flags = t.Attributes.ToString(), attributes = Attributes(t), members,
                valueField = new { flags = t.GetField("value__")!.Attributes.ToString(),
                    attributes = Attributes(t.GetField("value__")!) } };
        }).ToArray();
        return JsonSerializer.Serialize(new { owner = owner.FullName, path = owner.Location,
            mvid = owner.ManifestModule.ModuleVersionId, observations });
    }

    private static object[] Attributes(MemberInfo member) => member.GetCustomAttributesData().Select(a => (object)new
    {
        type = a.AttributeType.FullName,
        arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName,
            value = Convert.ToString(v.Value, CultureInfo.InvariantCulture) }).ToArray(),
        named = a.NamedArguments.Select(v => new { v.MemberName, v.IsField, type = v.TypedValue.ArgumentType.FullName,
            value = Convert.ToString(v.TypedValue.Value, CultureInfo.InvariantCulture) }).ToArray()
    }).ToArray();
}

// SPDX-License-Identifier: MIT
using System.Globalization;
using System.Reflection;
using System.Text.Json;

// Compile once against the four genuine reference DLLs. Retain that caller unchanged.
public sealed class EnumSignatures
{
    public global::System.Windows.Xps.Serialization.FontSubsetterCommitPolicies FontSubsetterCommitPolicies;
    public global::System.Windows.Xps.Serialization.PrintTicketLevel PrintTicketLevel;
    public global::System.Windows.Xps.Serialization.SerializationState SerializationState;
    public global::System.Windows.Xps.Serialization.XpsWritingProgressChangeLevel XpsWritingProgressChangeLevel;
    public global::System.Windows.Xps.Packaging.PackageInterleavingOrder PackageInterleavingOrder;
    public global::System.Windows.Xps.Packaging.PackagingAction PackagingAction;
    public global::System.Windows.Xps.Packaging.XpsDigSigPartAlteringRestrictions XpsDigSigPartAlteringRestrictions;
    public global::System.Windows.Xps.Packaging.XpsImageType XpsImageType;
    public global::System.Windows.Xps.Packaging.XpsResourceSharing XpsResourceSharing;
    public global::System.Printing.Collation Collation;
    public global::System.Printing.ConflictStatus ConflictStatus;
    public global::System.Printing.DeviceFontSubstitution DeviceFontSubstitution;
    public global::System.Printing.Duplexing Duplexing;
    public global::System.Printing.InputBin InputBin;
    public global::System.Printing.OutputColor OutputColor;
    public global::System.Printing.OutputQuality OutputQuality;
    public global::System.Printing.PageBorderless PageBorderless;
    public global::System.Printing.PageMediaSizeName PageMediaSizeName;
    public global::System.Printing.PageMediaType PageMediaType;
    public global::System.Printing.PageOrder PageOrder;
    public global::System.Printing.PageOrientation PageOrientation;
    public global::System.Printing.PageQualitativeResolution PageQualitativeResolution;
    public global::System.Printing.PagesPerSheetDirection PagesPerSheetDirection;
    public global::System.Printing.PhotoPrintingIntent PhotoPrintingIntent;
    public global::System.Printing.PrintTicketScope PrintTicketScope;
    public global::System.Printing.Stapling Stapling;
    public global::System.Printing.TrueTypeFontMode TrueTypeFontMode;
    public global::System.Printing.Interop.BaseDevModeType BaseDevModeType;
    public global::System.Windows.Xps.XpsDocumentNotificationLevel XpsDocumentNotificationLevel;
    public global::System.Printing.EnumeratedPrintQueueTypes EnumeratedPrintQueueTypes;
    public global::System.Printing.LocalPrintServerIndexedProperty LocalPrintServerIndexedProperty;
    public global::System.Printing.PrintJobPriority PrintJobPriority;
    public global::System.Printing.PrintJobStatus PrintJobStatus;
    public global::System.Printing.PrintJobType PrintJobType;
    public global::System.Printing.PrintQueueAttributes PrintQueueAttributes;
    public global::System.Printing.PrintQueueIndexedProperty PrintQueueIndexedProperty;
    public global::System.Printing.PrintQueueStatus PrintQueueStatus;
    public global::System.Printing.PrintQueueStringPropertyType PrintQueueStringPropertyType;
    public global::System.Printing.PrintServerEventLoggingTypes PrintServerEventLoggingTypes;
    public global::System.Printing.PrintServerIndexedProperty PrintServerIndexedProperty;
    public global::System.Printing.PrintSystemDesiredAccess PrintSystemDesiredAccess;
    public global::System.Printing.PrintSystemObjectLoadMode PrintSystemObjectLoadMode;
    public global::System.Windows.Automation.AutomationElementMode AutomationElementMode;
    public global::System.Windows.Automation.ClientSideProviderMatchIndicator ClientSideProviderMatchIndicator;
    public global::System.Windows.Automation.PropertyConditionFlags PropertyConditionFlags;
    public global::System.Windows.Automation.Provider.NavigateDirection NavigateDirection;

    public static global::System.Windows.Xps.Serialization.FontSubsetterCommitPolicies Identity(global::System.Windows.Xps.Serialization.FontSubsetterCommitPolicies value) => value;
    public static global::System.Windows.Xps.Serialization.PrintTicketLevel Identity(global::System.Windows.Xps.Serialization.PrintTicketLevel value) => value;
    public static global::System.Windows.Xps.Serialization.SerializationState Identity(global::System.Windows.Xps.Serialization.SerializationState value) => value;
    public static global::System.Windows.Xps.Serialization.XpsWritingProgressChangeLevel Identity(global::System.Windows.Xps.Serialization.XpsWritingProgressChangeLevel value) => value;
    public static global::System.Windows.Xps.Packaging.PackageInterleavingOrder Identity(global::System.Windows.Xps.Packaging.PackageInterleavingOrder value) => value;
    public static global::System.Windows.Xps.Packaging.PackagingAction Identity(global::System.Windows.Xps.Packaging.PackagingAction value) => value;
    public static global::System.Windows.Xps.Packaging.XpsDigSigPartAlteringRestrictions Identity(global::System.Windows.Xps.Packaging.XpsDigSigPartAlteringRestrictions value) => value;
    public static global::System.Windows.Xps.Packaging.XpsImageType Identity(global::System.Windows.Xps.Packaging.XpsImageType value) => value;
    public static global::System.Windows.Xps.Packaging.XpsResourceSharing Identity(global::System.Windows.Xps.Packaging.XpsResourceSharing value) => value;
    public static global::System.Printing.Collation Identity(global::System.Printing.Collation value) => value;
    public static global::System.Printing.ConflictStatus Identity(global::System.Printing.ConflictStatus value) => value;
    public static global::System.Printing.DeviceFontSubstitution Identity(global::System.Printing.DeviceFontSubstitution value) => value;
    public static global::System.Printing.Duplexing Identity(global::System.Printing.Duplexing value) => value;
    public static global::System.Printing.InputBin Identity(global::System.Printing.InputBin value) => value;
    public static global::System.Printing.OutputColor Identity(global::System.Printing.OutputColor value) => value;
    public static global::System.Printing.OutputQuality Identity(global::System.Printing.OutputQuality value) => value;
    public static global::System.Printing.PageBorderless Identity(global::System.Printing.PageBorderless value) => value;
    public static global::System.Printing.PageMediaSizeName Identity(global::System.Printing.PageMediaSizeName value) => value;
    public static global::System.Printing.PageMediaType Identity(global::System.Printing.PageMediaType value) => value;
    public static global::System.Printing.PageOrder Identity(global::System.Printing.PageOrder value) => value;
    public static global::System.Printing.PageOrientation Identity(global::System.Printing.PageOrientation value) => value;
    public static global::System.Printing.PageQualitativeResolution Identity(global::System.Printing.PageQualitativeResolution value) => value;
    public static global::System.Printing.PagesPerSheetDirection Identity(global::System.Printing.PagesPerSheetDirection value) => value;
    public static global::System.Printing.PhotoPrintingIntent Identity(global::System.Printing.PhotoPrintingIntent value) => value;
    public static global::System.Printing.PrintTicketScope Identity(global::System.Printing.PrintTicketScope value) => value;
    public static global::System.Printing.Stapling Identity(global::System.Printing.Stapling value) => value;
    public static global::System.Printing.TrueTypeFontMode Identity(global::System.Printing.TrueTypeFontMode value) => value;
    public static global::System.Printing.Interop.BaseDevModeType Identity(global::System.Printing.Interop.BaseDevModeType value) => value;
    public static global::System.Windows.Xps.XpsDocumentNotificationLevel Identity(global::System.Windows.Xps.XpsDocumentNotificationLevel value) => value;
    public static global::System.Printing.EnumeratedPrintQueueTypes Identity(global::System.Printing.EnumeratedPrintQueueTypes value) => value;
    public static global::System.Printing.LocalPrintServerIndexedProperty Identity(global::System.Printing.LocalPrintServerIndexedProperty value) => value;
    public static global::System.Printing.PrintJobPriority Identity(global::System.Printing.PrintJobPriority value) => value;
    public static global::System.Printing.PrintJobStatus Identity(global::System.Printing.PrintJobStatus value) => value;
    public static global::System.Printing.PrintJobType Identity(global::System.Printing.PrintJobType value) => value;
    public static global::System.Printing.PrintQueueAttributes Identity(global::System.Printing.PrintQueueAttributes value) => value;
    public static global::System.Printing.PrintQueueIndexedProperty Identity(global::System.Printing.PrintQueueIndexedProperty value) => value;
    public static global::System.Printing.PrintQueueStatus Identity(global::System.Printing.PrintQueueStatus value) => value;
    public static global::System.Printing.PrintQueueStringPropertyType Identity(global::System.Printing.PrintQueueStringPropertyType value) => value;
    public static global::System.Printing.PrintServerEventLoggingTypes Identity(global::System.Printing.PrintServerEventLoggingTypes value) => value;
    public static global::System.Printing.PrintServerIndexedProperty Identity(global::System.Printing.PrintServerIndexedProperty value) => value;
    public static global::System.Printing.PrintSystemDesiredAccess Identity(global::System.Printing.PrintSystemDesiredAccess value) => value;
    public static global::System.Printing.PrintSystemObjectLoadMode Identity(global::System.Printing.PrintSystemObjectLoadMode value) => value;
    public static global::System.Windows.Automation.AutomationElementMode Identity(global::System.Windows.Automation.AutomationElementMode value) => value;
    public static global::System.Windows.Automation.ClientSideProviderMatchIndicator Identity(global::System.Windows.Automation.ClientSideProviderMatchIndicator value) => value;
    public static global::System.Windows.Automation.PropertyConditionFlags Identity(global::System.Windows.Automation.PropertyConditionFlags value) => value;
    public static global::System.Windows.Automation.Provider.NavigateDirection Identity(global::System.Windows.Automation.Provider.NavigateDirection value) => value;
}

public static class EnumExercise
{
    public static string Run()
    {
        Type[] types =
        [
            typeof(global::System.Windows.Xps.Serialization.FontSubsetterCommitPolicies),
            typeof(global::System.Windows.Xps.Serialization.PrintTicketLevel),
            typeof(global::System.Windows.Xps.Serialization.SerializationState),
            typeof(global::System.Windows.Xps.Serialization.XpsWritingProgressChangeLevel),
            typeof(global::System.Windows.Xps.Packaging.PackageInterleavingOrder),
            typeof(global::System.Windows.Xps.Packaging.PackagingAction),
            typeof(global::System.Windows.Xps.Packaging.XpsDigSigPartAlteringRestrictions),
            typeof(global::System.Windows.Xps.Packaging.XpsImageType),
            typeof(global::System.Windows.Xps.Packaging.XpsResourceSharing),
            typeof(global::System.Printing.Collation),
            typeof(global::System.Printing.ConflictStatus),
            typeof(global::System.Printing.DeviceFontSubstitution),
            typeof(global::System.Printing.Duplexing),
            typeof(global::System.Printing.InputBin),
            typeof(global::System.Printing.OutputColor),
            typeof(global::System.Printing.OutputQuality),
            typeof(global::System.Printing.PageBorderless),
            typeof(global::System.Printing.PageMediaSizeName),
            typeof(global::System.Printing.PageMediaType),
            typeof(global::System.Printing.PageOrder),
            typeof(global::System.Printing.PageOrientation),
            typeof(global::System.Printing.PageQualitativeResolution),
            typeof(global::System.Printing.PagesPerSheetDirection),
            typeof(global::System.Printing.PhotoPrintingIntent),
            typeof(global::System.Printing.PrintTicketScope),
            typeof(global::System.Printing.Stapling),
            typeof(global::System.Printing.TrueTypeFontMode),
            typeof(global::System.Printing.Interop.BaseDevModeType),
            typeof(global::System.Windows.Xps.XpsDocumentNotificationLevel),
            typeof(global::System.Printing.EnumeratedPrintQueueTypes),
            typeof(global::System.Printing.LocalPrintServerIndexedProperty),
            typeof(global::System.Printing.PrintJobPriority),
            typeof(global::System.Printing.PrintJobStatus),
            typeof(global::System.Printing.PrintJobType),
            typeof(global::System.Printing.PrintQueueAttributes),
            typeof(global::System.Printing.PrintQueueIndexedProperty),
            typeof(global::System.Printing.PrintQueueStatus),
            typeof(global::System.Printing.PrintQueueStringPropertyType),
            typeof(global::System.Printing.PrintServerEventLoggingTypes),
            typeof(global::System.Printing.PrintServerIndexedProperty),
            typeof(global::System.Printing.PrintSystemDesiredAccess),
            typeof(global::System.Printing.PrintSystemObjectLoadMode),
            typeof(global::System.Windows.Automation.AutomationElementMode),
            typeof(global::System.Windows.Automation.ClientSideProviderMatchIndicator),
            typeof(global::System.Windows.Automation.PropertyConditionFlags),
            typeof(global::System.Windows.Automation.Provider.NavigateDirection),
        ];
        string[] expectedOwners =
        [
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "ReachFramework",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "System.Printing",
            "UIAutomationClient",
            "UIAutomationClient",
            "UIAutomationClient",
            "UIAutomationProvider",
        ];
        if (types.Length != 46 || types.Select(t => t.FullName).Distinct().Count() != 46)
            throw new InvalidDataException("Exactly forty-six distinct enum types required.");
        var observations = types.Select((t, index) =>
        {
            if (!t.IsEnum || Enum.GetUnderlyingType(t) != typeof(int) || t.Assembly.GetName().Name != expectedOwners[index])
                throw new InvalidDataException("Enum owner or Int32 backing type mismatch: " + t);
            var identity = typeof(EnumSignatures).GetMethod("Identity", [t])
                ?? throw new MissingMethodException("Missing typed Identity: " + t);
            var slot = typeof(EnumSignatures).GetField(t.Name)
                ?? throw new MissingFieldException("Missing typed field: " + t);
            if (slot.FieldType != t || identity.ReturnType != t || identity.GetParameters()[0].ParameterType != t)
                throw new InvalidDataException("Genuine-compiled typed signature did not bind.");
            var holder = new EnumSignatures();
            var names = Enum.GetNames(t);
            var values = Enum.GetValues(t);
            if (names.Length != values.Length) throw new InvalidDataException("Enum names/value count mismatch.");
            var members = names.Select((name, i) =>
            {
                var value = values.GetValue(i)!;
                var field = t.GetField(name)!;
                if (Convert.ToInt32(value, CultureInfo.InvariantCulture) != (int)field.GetRawConstantValue()! ||
                    !Enum.Parse(t, name).Equals(value) || !identity.Invoke(null, [value])!.Equals(value))
                    throw new InvalidDataException("Enum literal, parse or typed Identity mismatch: " + t + "." + name);
                slot.SetValue(holder, value);
                if (!slot.GetValue(holder)!.Equals(value)) throw new InvalidDataException("Typed field roundtrip failed.");
                return new { name, value = Convert.ToInt32(value, CultureInfo.InvariantCulture),
                    flags = (int)field.Attributes, attributes = Attributes(field) };
            }).ToArray();
            var valueField = t.GetField("value__")!;
            return new { name = t.FullName, owner = t.Assembly.FullName, flags = (int)t.Attributes,
                attributes = Attributes(t), members,
                valueField = new { flags = (int)valueField.Attributes, attributes = Attributes(valueField) } };
        }).ToArray();
        var owners = types.Select(t => t.Assembly).Distinct().Select(a =>
            new { identity = a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray();
        return JsonSerializer.Serialize(new { owners, observations });
    }

    // Observations remain unfiltered. Reference omissions never remove runtime COM attributes.
    private static object[] Attributes(MemberInfo member) => member.GetCustomAttributesData().Select(a => (object)new
    {
        type = a.AttributeType.FullName,
        arguments = a.ConstructorArguments.Select(v => new { type = v.ArgumentType.FullName,
            value = Convert.ToString(v.Value, CultureInfo.InvariantCulture) }).ToArray(),
        named = a.NamedArguments.Select(v => new { v.MemberName, v.IsField, type = v.TypedValue.ArgumentType.FullName,
            value = Convert.ToString(v.TypedValue.Value, CultureInfo.InvariantCulture) }).ToArray()
    }).ToArray();
}


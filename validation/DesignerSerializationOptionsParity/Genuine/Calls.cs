using System.ComponentModel;
using System.Text.Json;
using System.Windows.Markup;

public static class Calls
{
    public sealed class Decorated
    {
        [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
        public string Field = "field";
        [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
        public string Value { get; set; } = "consumer";
        [DesignerSerializationOptions(DesignerSerializationOptions.SerializeAsAttribute)]
        public static string GetAttached(Decorated target) => target.Value;
    }

    public static string Run()
    {
        var rows = new List<object>();
        foreach (var value in new[] { int.MinValue, -2, -1, 0, 1, 2, 3, 4, 5, 7, 255, int.MaxValue })
        {
            try
            {
                var attribute = new DesignerSerializationOptionsAttribute((DesignerSerializationOptions)value);
                rows.Add(new { value, accepted = true, stored = (int)attribute.DesignerSerializationOptions, typeId = attribute.TypeId.ToString(), isDefault = attribute.IsDefaultAttribute(), equalsSame = attribute.Equals(new DesignerSerializationOptionsAttribute((DesignerSerializationOptions)value)) });
            }
            catch (InvalidEnumArgumentException error)
            {
                rows.Add(new { value, accepted = false, exception = error.GetType().FullName, error.ParamName, error.Message, error.HResult });
            }
        }
        foreach (var member in new System.Reflection.MemberInfo[] { typeof(Decorated).GetField(nameof(Decorated.Field))!, typeof(Decorated).GetProperty(nameof(Decorated.Value))!, typeof(Decorated).GetMethod(nameof(Decorated.GetAttached))! })
        {
            var attribute = (DesignerSerializationOptionsAttribute)Attribute.GetCustomAttribute(member, typeof(DesignerSerializationOptionsAttribute))!;
            rows.Add(new { member = member.Name, stored = (int)attribute.DesignerSerializationOptions });
        }
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true });
    }
}

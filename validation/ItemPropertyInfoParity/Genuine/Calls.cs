#nullable disable
using System.ComponentModel;
using System.Text.Json;

public static class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        object descriptor = new();
        string name = new(['n', 'a', 'm', 'e']);
        Record("values", name, typeof(string), descriptor);
        Record("null-name", null, typeof(int), descriptor);
        Record("null-type", name, null, descriptor);
        Record("null-descriptor", name, typeof(object), null);
        Record("all-null", null, null, null);
        Record("empty", "", typeof(List<>), "descriptor");
        Record("unicode", "héllo\0世界", typeof(int[]), new[] { 1, 2 });
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true });

        void Record(string id, string inputName, Type inputType, object inputDescriptor)
        {
            try
            {
                var item = new ItemPropertyInfo(inputName, inputType, inputDescriptor);
                rows.Add(new { id, name = item.Name, type = item.PropertyType?.FullName,
                    descriptorType = item.Descriptor?.GetType().FullName,
                    nameIdentity = ReferenceEquals(inputName, item.Name),
                    typeIdentity = ReferenceEquals(inputType, item.PropertyType),
                    descriptorIdentity = ReferenceEquals(inputDescriptor, item.Descriptor),
                    repeatStable = ReferenceEquals(item.Name, item.Name) && ReferenceEquals(item.PropertyType, item.PropertyType) && ReferenceEquals(item.Descriptor, item.Descriptor),
                    error = (string)null });
            }
            catch (Exception error) { rows.Add(new { id, error = error.GetType().FullName }); }
        }
    }
}

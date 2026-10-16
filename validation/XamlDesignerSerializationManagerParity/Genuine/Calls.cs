#nullable disable
using System.Text;
using System.Text.Json;
using System.Windows.Markup;
using System.Xml;
public static class Calls
{
    public static string Run()
    {
        var rows = new List<object>();
        void Record(string id, Func<object> action)
        {
            try { rows.Add(new { id, value = action(), error = (string)null, param = (string)null }); }
            catch (Exception ex) { rows.Add(new { id, value = (object)null, error = ex.GetType().FullName, param = (ex as ArgumentException)?.ParamName }); }
        }
        Record("null-writer", () => (int)new XamlDesignerSerializationManager(null).XamlWriterMode);
        var output = new StringBuilder();
        var writer = XmlWriter.Create(output, new XmlWriterSettings { OmitXmlDeclaration=true });
        var manager = new XamlDesignerSerializationManager(writer);
        Record("default-mode", () => new { value=(int)manager.XamlWriterMode, name=manager.XamlWriterMode.ToString() });
        foreach (var mode in new[] { 0, 1, -1, 2, int.MinValue, int.MaxValue, 1, 0 })
        {
            Record("set-mode:"+mode, () => { manager.XamlWriterMode=(XamlWriterMode)mode; return (int)manager.XamlWriterMode; });
            Record("after-mode:"+mode, () => (int)manager.XamlWriterMode);
        }
        Record("no-writer-service", () => manager.GetService(typeof(XmlWriter)) is null);
        Record("no-manager-service", () => manager.GetService(typeof(XamlDesignerSerializationManager)) is null);
        Record("service-null-type", () => manager.GetService(null));
        Record("add-null-type", () => { manager.AddService(null, writer); return true; });
        Record("add-null-service", () => { manager.AddService(typeof(XmlWriter), null); return true; });
        Record("register-original-writer", () => { manager.AddService(typeof(XmlWriter), writer); return ReferenceEquals(writer, manager.GetService(typeof(XmlWriter))); });
        Record("register-same-writer", () => { manager.AddService(typeof(XmlWriter), writer); return ReferenceEquals(writer, ((IServiceProvider)manager).GetService(typeof(XmlWriter))); });
        Record("register-different-writer", () => { manager.AddService(typeof(XmlWriter), XmlWriter.Create(new StringBuilder())); return true; });
        Record("writer-still-original", () => ReferenceEquals(writer, manager.GetService(typeof(XmlWriter))));
        Record("unregistered-service", () => manager.GetService(typeof(string)) is null);
        Record("writer-consumer", () => { var consumer = (XmlWriter)manager.GetService(typeof(XmlWriter)); consumer.WriteStartElement("root"); consumer.WriteString("a<&"); consumer.WriteEndElement(); consumer.Flush(); return output.ToString(); });
        Record("derived", () => { var child = new Derived(writer); child.XamlWriterMode=XamlWriterMode.Expression; return (int)child.XamlWriterMode; });
        Record("closed-writer", () => { writer.Close(); return (int)new XamlDesignerSerializationManager(writer).XamlWriterMode; });
        Record("enum-values", () => Enum.GetValues<XamlWriterMode>().Select(value => new { name=value.ToString(), value=(int)value }).ToArray());
        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented=true });
    }
    private sealed class Derived(XmlWriter writer) : XamlDesignerSerializationManager(writer);
}

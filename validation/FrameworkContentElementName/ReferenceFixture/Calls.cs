using System.Windows;

namespace FrameworkContentElementName;

public static class Calls
{
    public static int NamePropertyContract()
    {
        var content = new FrameworkContentElement();
        var property = FrameworkContentElement.NameProperty;
        var result = ReferenceEquals(property, FrameworkElement.NameProperty) && content.Name == string.Empty ? 1 : 0;
        content.Name = "LocalName";
        if (Equals(content.GetValue(property), "LocalName"))
        {
            result |= 2;
        }

        var style = new Style(typeof(FrameworkContentElement));
        style.Setters.Add(new Setter(property, "StyledName"));
        content.Style = style;
        content.ClearValue(property);
        if (content.Name == "StyledName")
        {
            result |= 4;
        }

        NameScope.SetNameScope(content, new NameScope());
        content.RegisterName("Alias", content);
        content.SetValue(property, "NextName");
        if (content.Name == "NextName" && ReferenceEquals(content.FindName("Alias"), content) && content.FindName("NextName") is null)
        {
            result |= 8;
        }

        try
        {
            content.Name = "9Invalid";
        }
        catch (ArgumentException)
        {
            if (content.Name == "NextName")
            {
                result |= 16;
            }
        }

        return result;
    }
}

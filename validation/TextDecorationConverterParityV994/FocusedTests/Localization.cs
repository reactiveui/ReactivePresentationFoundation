using System.Globalization;
using System.Windows;

public sealed class Localization
{
    [Test]
    public void FrenchErrorsUseUICultureAndPreserveInput()
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var converter = new TextDecorationCollectionConverter();
            Check(() => converter.ConvertFrom(42), "Type de l'objet transmis à 'ConvertFrom' non valide.", "input");
            Check(() => TextDecorationCollectionConverter.ConvertFromString("unknown"), "La chaîne TextDecorationCollection demandée n'est pas valide\u00A0: 'unknown'.", null);
            Check(() => new TextDecorationCollection(new TextDecoration[] { null! }), "Impossible d'ajouter la valeur null à la collection.", null);
        }
        finally { CultureInfo.CurrentUICulture = previous; }
    }

    private static void Check(Action action, string expected, string? parameter)
    {
        try { action(); }
        catch (ArgumentException error)
        {
            if (!error.Message.StartsWith(expected, StringComparison.Ordinal) || error.ParamName != parameter)
                throw new InvalidOperationException("Localized exception differed: " + error.Message);
            return;
        }
        throw new InvalidOperationException("Expected ArgumentException.");
    }
}

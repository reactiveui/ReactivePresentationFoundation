using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;

// The source is compiled unchanged against genuine WPF references and the actual
// RPF SDK. Execution is only against RPF. Constructor edge expectations below are
// the documented portable policy pending a Windows oracle, not native WPF proof.
public static class RelativeSourceCaller
{
    public static int Contract()
    {
        RelativeSourceMode[] modes = [RelativeSourceMode.PreviousData, RelativeSourceMode.TemplatedParent, RelativeSourceMode.Self];
        RelativeSource[] shared = [RelativeSource.PreviousData, RelativeSource.TemplatedParent, RelativeSource.Self];
        for (var index = 0; index < modes.Length; index++)
        {
            var source = new RelativeSource(modes[index]);
            var qualified = new RelativeSource(modes[index], null, -1);
            ISupportInitialize initialize = qualified;
            initialize.BeginInit();
            initialize.EndInit();
            MarkupExtension extension = source;
            if (source.Mode != modes[index] || qualified.Mode != modes[index]
                || !ReferenceEquals(extension.ProvideValue(null), shared[index])
                || qualified.AncestorType != source.AncestorType || qualified.AncestorLevel != source.AncestorLevel)
                return 1;
        }

        var ancestor = new RelativeSource();
        ISupportInitialize pending = ancestor;
        pending.BeginInit();
        ancestor.AncestorType = typeof(Border);
        ancestor.AncestorLevel = 2;
        pending.EndInit();
        var modeAttribute = typeof(RelativeSource).GetProperty(nameof(RelativeSource.Mode))!.GetCustomAttributes(typeof(ConstructorArgumentAttribute), false);
        var values = Enum.GetValues<RelativeSourceMode>();
        return values.Length == 4 && (int)values[0] == 0 && (int)values[1] == 1 && (int)values[2] == 2 && (int)values[3] == 3
            && ancestor.Mode == RelativeSourceMode.FindAncestor && ancestor.ShouldSerializeAncestorType()
            && ancestor.ShouldSerializeAncestorLevel() && ReferenceEquals(ancestor.ProvideValue(null), ancestor)
            && modeAttribute is [ConstructorArgumentAttribute { ArgumentName: "mode" }] ? 31 : 2;
    }
}

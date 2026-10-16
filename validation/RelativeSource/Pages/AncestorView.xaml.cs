namespace RelativeSourceValidation;

public class OwnerBorder : System.Windows.Controls.Border;

public partial class AncestorView : System.Windows.Window
{
    public AncestorView() => InitializeComponent();

    public int Check()
    {
        if (AncestorTarget.Height != 57) return 1;
        AncestorOwner.Width = 83;
        return AncestorTarget.Height == 83 ? 31 : 2;
    }
}

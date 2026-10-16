using System.Globalization;
using System.Reflection;
using System.Windows.Threading;

namespace AutomationEnumContract;

/// <summary>Exercises runtime enum references rather than inlined constants.</summary>
public static class Probe
{
    private const int Passed = 31;

    /// <summary>Checks the existing dispatcher dependency separately from missing enum resolution.</summary>
    public static int Control()
    {
        var owner = new Owner();
        owner.VerifyAccess();
        return owner.CheckAccess() ? Passed : throw new InvalidOperationException("DispatcherObject control failed.");
    }

    /// <summary>Checks every canonical name/value and exact runtime enum type identity.</summary>
    public static int AllEnums()
    {
        Check<System.Windows.Automation.AutomationHeadingLevel>("Level1=1,Level2=2,Level3=3,Level4=4,Level5=5,Level6=6,Level7=7,Level8=8,Level9=9,None=0");
        Check<System.Windows.Automation.AutomationLiveSetting>("Assertive=2,Off=0,Polite=1");
        Check<System.Windows.Automation.Peers.AutomationControlType>("Button=0,Calendar=1,CheckBox=2,ComboBox=3,Custom=25,DataGrid=28,DataItem=29,Document=30,Edit=4,Group=26,Header=34,HeaderItem=35,Hyperlink=5,Image=6,List=8,ListItem=7,Menu=9,MenuBar=10,MenuItem=11,Pane=33,ProgressBar=12,RadioButton=13,ScrollBar=14,Separator=38,Slider=15,Spinner=16,SplitButton=31,StatusBar=17,Tab=18,TabItem=19,Table=36,Text=20,Thumb=27,TitleBar=37,ToolBar=21,ToolTip=22,Tree=23,TreeItem=24,Window=32");
        Check<System.Windows.Automation.Peers.AutomationEvents>("ActiveTextPositionChanged=20,AsyncContentLoaded=12,AutomationFocusChanged=4,InputDiscarded=17,InputReachedOtherElement=16,InputReachedTarget=15,InvokePatternOnInvoked=5,LiveRegionChanged=18,MenuClosed=3,MenuOpened=2,Notification=19,PropertyChanged=13,SelectionItemPatternOnElementAddedToSelection=6,SelectionItemPatternOnElementRemovedFromSelection=7,SelectionItemPatternOnElementSelected=8,SelectionPatternOnInvalidated=9,StructureChanged=14,TextPatternOnTextChanged=11,TextPatternOnTextSelectionChanged=10,ToolTipClosed=1,ToolTipOpened=0");
        Check<System.Windows.Automation.Peers.AutomationOrientation>("Horizontal=1,None=0,Vertical=2");
        Check<System.Windows.Automation.Peers.PatternInterface>("Dock=12,ExpandCollapse=6,Grid=7,GridItem=8,Invoke=0,ItemContainer=18,MultipleView=9,RangeValue=3,Scroll=4,ScrollItem=5,Selection=1,SelectionItem=11,SynchronizedInput=20,Table=13,TableItem=14,Text=17,Toggle=15,Transform=16,Value=2,VirtualizedItem=19,Window=10");
        return Passed;
    }

    private static void Check<T>(string expected) where T : struct, Enum
    {
        var type = typeof(T);
        if (type.Assembly.GetName().Name != "PresentationCore" || !type.IsPublic || !type.IsSealed || Enum.GetUnderlyingType(type) != typeof(int) || type.GetCustomAttributesData().Count != 0)
        {
            throw new InvalidOperationException("Incorrect enum identity or declaration: " + type.FullName);
        }

        var values = Enum.GetValues<T>();
        var names = Enum.GetNames<T>();
        var members = names.Select((name, index) => name + "=" + Convert.ToInt32(values[index], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)).Order(StringComparer.Ordinal);
        if (string.Join(',', members) != expected || type.GetFields(BindingFlags.Public | BindingFlags.Static).Any(f => !f.IsLiteral || !f.IsStatic || f.GetCustomAttributesData().Count != 0))
        {
            throw new InvalidOperationException("Incorrect complete enum values: " + type.FullName);
        }
    }

    private sealed class Owner : DispatcherObject;
}

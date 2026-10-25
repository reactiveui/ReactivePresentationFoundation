using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
class Program
{
    [STAThread]static void Main()
    {
        var run=new CoercedRun{Text="before"};var paragraph=new Paragraph(run);_ =new FlowDocument(paragraph);var observed=new List<string>();
        run.Callback=v=>{observed.Add(new TextRange(paragraph.ContentStart,paragraph.ContentEnd).Text);return ((string)v).ToUpperInvariant();};run.Text="after";
        Console.WriteLine($"run/observed={string.Join('|',observed)}/text={run.Text}/physical={new TextRange(paragraph.ContentStart,paragraph.ContentEnd).Text}");
        var owner=new CoercedContent();var original=new FrameworkElement();var nested=new FrameworkElement();owner.Content=original;owner.Callback=()=>owner.Content=nested;owner.Content=original;
        var children=owner.Read();Console.WriteLine($"content/effectiveOriginal={ReferenceEquals(owner.Content,original)}/localOriginal={ReferenceEquals(owner.ReadLocalValue(ContentControl.ContentProperty),original)}/originalParent={ReferenceEquals(original.Parent,owner)}/nestedParent={ReferenceEquals(nested.Parent,owner)}/children={children.Length}/childOriginal={children.Length==1&&ReferenceEquals(children[0],original)}/childNested={children.Length==1&&ReferenceEquals(children[0],nested)}/changes={owner.Changes}");
        var brush=new SolidColorBrush(Colors.Red);brush.SetValue(Brush.OpacityProperty,0.8);brush.SetCurrentValue(Brush.OpacityProperty,0.6);var animation=new DoubleAnimation(0.4,0.4,TimeSpan.FromMinutes(1));var clock=animation.CreateClock();brush.ApplyAnimationClock(Brush.OpacityProperty,clock);clock.Controller?.Begin();clock.Controller?.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(1),TimeSeekOrigin.BeginTime);Pump();
        Console.WriteLine($"animation/before={brush.Opacity}/base={brush.GetAnimationBaseValue(Brush.OpacityProperty)}");brush.InvalidateProperty(Brush.OpacityProperty);Console.WriteLine($"animation/invalidated={brush.Opacity}/base={brush.GetAnimationBaseValue(Brush.OpacityProperty)}/local={brush.ReadLocalValue(Brush.OpacityProperty)}");brush.BeginAnimation(Brush.OpacityProperty,null);brush.InvalidateProperty(Brush.OpacityProperty);Console.WriteLine($"animation/removed={brush.Opacity}/base={brush.GetAnimationBaseValue(Brush.OpacityProperty)}/local={brush.ReadLocalValue(Brush.OpacityProperty)}");
    }
    static void Pump(){var f=new DispatcherFrame();var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(30)};t.Tick+=(_,_)=>{t.Stop();f.Continue=false;};t.Start();Dispatcher.PushFrame(f);}
}
class CoercedRun:Run{public Func<object,object>? Callback;static CoercedRun()=>TextProperty.OverrideMetadata(typeof(CoercedRun),new FrameworkPropertyMetadata{CoerceValueCallback=(d,v)=>((CoercedRun)d).Callback?.Invoke(v)??v});}
class CoercedContent:ContentControl
{
    public Action? Callback;public int Changes;
    static CoercedContent()=>ContentProperty.OverrideMetadata(typeof(CoercedContent),new FrameworkPropertyMetadata{CoerceValueCallback=(d,v)=>{var p=(CoercedContent)d;var a=p.Callback;p.Callback=null;a?.Invoke();return v;}});
    protected override void OnContentChanged(object oldContent,object newContent){Changes++;base.OnContentChanged(oldContent,newContent);}
    public object?[] Read(){var l=new List<object?>();var e=LogicalChildren;while(e.MoveNext())l.Add(e.Current);return l.ToArray();}
}

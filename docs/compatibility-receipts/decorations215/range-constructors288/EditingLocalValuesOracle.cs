using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
RootBindingSource();
Source source=new(); object reference=new(); SolidColorBrush brush=new(Colors.Red);
CustomRun run=new(){Text="abcd",Reference=reference,Background=brush};run.SetReadOnly(77);
BindingOperations.SetBinding(run,CustomRun.ValueProperty,new Binding(nameof(Source.Value)){Source=source});
Paragraph paragraph=new(run);FlowDocument document=new(paragraph);
_=new Bold(run.ContentStart.GetPositionAtOffset(1)!,run.ContentStart.GetPositionAtOffset(3)!);
Dump("before");source.Value=93;Dump("after");
void Dump(string phase){foreach(Inline item in paragraph.Inlines)Walk(item,phase);}
void Walk(Inline item,string phase){if(item is CustomRun r)Console.WriteLine($"{phase}/{r.Text}/original={ReferenceEquals(run,r)}/value={r.Value}/binding={BindingOperations.GetBindingExpression(r,CustomRun.ValueProperty)!=null}/local={r.ReadLocalValue(CustomRun.ValueProperty)?.GetType().Name}/reference={ReferenceEquals(reference,r.Reference)}/brush={ReferenceEquals(brush,r.Background)}/readonly={r.ReadOnly}");if(item is Span span)foreach(Inline child in span.Inlines)Walk(child,phase);}
[System.Diagnostics.CodeAnalysis.DynamicDependency(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicProperties, typeof(Source))]
static void RootBindingSource() { }
class CustomRun:Run {
public static readonly DependencyProperty ValueProperty=DependencyProperty.Register("Value",typeof(int),typeof(CustomRun),new PropertyMetadata(-1));public int Value{get=>(int)GetValue(ValueProperty);set=>SetValue(ValueProperty,value);}
public static readonly DependencyProperty ReferenceProperty=DependencyProperty.Register("Reference",typeof(object),typeof(CustomRun));public object Reference{get=>GetValue(ReferenceProperty);set=>SetValue(ReferenceProperty,value);}
static readonly DependencyPropertyKey ReadOnlyKey=DependencyProperty.RegisterReadOnly("ReadOnly",typeof(int),typeof(CustomRun),new PropertyMetadata(0));public static readonly DependencyProperty ReadOnlyProperty=ReadOnlyKey.DependencyProperty;public int ReadOnly=>(int)GetValue(ReadOnlyProperty);public void SetReadOnly(int value)=>SetValue(ReadOnlyKey,value);public CustomRun(){SetReadOnly(71);}}
class Source:INotifyPropertyChanged{int value=42;public int Value{get=>value;set{this.value=value;PropertyChanged?.Invoke(this,new(nameof(Value)));}}public event PropertyChangedEventHandler? PropertyChanged;}

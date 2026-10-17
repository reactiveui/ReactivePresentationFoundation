using System.Xaml;

// Independent assertions for actual executable branches outside the frozen 151.
// These are never inserted into, or counted as, canonical genuine observations.
internal static class CoverageProbes
{
 internal static object Run()
 {
  var ids=new List<string>();
  try{XamlServices.Save(string.Empty,null!);throw new InvalidOperationException("Empty save filename accepted.");}
  catch(ArgumentException e){Guard.Require(e.ParamName=="fileName","Empty Save filename must identify fileName.");ids.Add("actual.save.empty-filename");}
  var plainReader=new PlainReader();var plainWriter=new PlainWriter();XamlServices.Transform(plainReader,plainWriter,false);
  Guard.Require(plainReader.Reads==2&&!plainReader.Closed&&!plainWriter.Closed&&plainWriter.Values.SequenceEqual(new[]{"probe"}),"Reader/writer without line interfaces must copy and remain open.");ids.Add("actual.transform.no-line-interfaces");
  var readerWithLines=new LineReader();var writerWithoutLines=new PlainWriter();XamlServices.Transform(readerWithLines,writerWithoutLines,true);
  Guard.Require(readerWithLines.Reads==2&&!readerWithLines.Closed&&readerWithLines.LineReads==0&&writerWithoutLines.Closed&&writerWithoutLines.Values.SequenceEqual(new[]{"probe"}),"Line reader with plain writer must skip line getters and close writer.");ids.Add("actual.transform.no-consumer-interface");
  var zero=new LineReader{Number=0};var consumer=new LineWriter();XamlServices.Transform(zero,consumer,false);
  Guard.Require(zero.LineReads==1&&zero.PositionReads==0&&consumer.Lines.Count==0&&consumer.Values.SequenceEqual(new[]{"probe"})&&!consumer.Closed,"Zero line number must skip position and SetLineInfo.");ids.Add("actual.transform.zero-line");
  var declined=new LineReader();var declining=new LineWriter{Consume=false};XamlServices.Transform(declined,declining,false);
  Guard.Require(declined.LineReads==0&&declined.PositionReads==0&&declining.Lines.Count==0&&declining.Values.SequenceEqual(new[]{"probe"})&&!declining.Closed,"Declining consumer must skip line callbacks.");ids.Add("actual.transform.consumer-declines");
  Guard.Require(ids.Count==5&&ids.Distinct(StringComparer.Ordinal).Count()==5,"Five unique independent probes required.");
  return new{count=5,ids,passed=true,scope="Independent product assertions for coverage; not genuine canonical rows."};
 }
 private class PlainReader:XamlReader
 {
  private readonly XamlSchemaContext schema=new();public int Reads;public bool Closed;
  public override bool Read()=>++Reads==1;
  public override XamlNodeType NodeType=>Reads==1?XamlNodeType.Value:XamlNodeType.None;
  public override bool IsEof=>Reads>1;
  public override XamlType Type=>null!;
  public override XamlMember Member=>null!;
  public override object Value=>"probe";
  public override NamespaceDeclaration Namespace=>null!;
  public override XamlSchemaContext SchemaContext=>schema;
  protected override void Dispose(bool disposing){Closed=true;base.Dispose(disposing);}
 }
 private sealed class LineReader:PlainReader,IXamlLineInfo
 {
  public int Number=7,LineReads,PositionReads;
  public bool HasLineInfo=>true;
  public int LineNumber{get{LineReads++;return Number;}}
  public int LinePosition{get{PositionReads++;return 9;}}
 }
 private class PlainWriter:XamlWriter
 {
  private readonly XamlSchemaContext schema=new();public bool Closed;public readonly List<string> Values=[];
  public override XamlSchemaContext SchemaContext=>schema;
  public override void WriteValue(object value)=>Values.Add((string)value);
  public override void WriteStartObject(XamlType type)=>throw new InvalidOperationException("Unexpected StartObject");
  public override void WriteEndObject()=>throw new InvalidOperationException("Unexpected EndObject");
  public override void WriteStartMember(XamlMember property)=>throw new InvalidOperationException("Unexpected StartMember");
  public override void WriteEndMember()=>throw new InvalidOperationException("Unexpected EndMember");
  public override void WriteGetObject()=>throw new InvalidOperationException("Unexpected GetObject");
  public override void WriteNamespace(NamespaceDeclaration ns)=>throw new InvalidOperationException("Unexpected NamespaceDeclaration");
  protected override void Dispose(bool disposing){Closed=true;base.Dispose(disposing);}
 }
 private sealed class LineWriter:PlainWriter,IXamlLineInfoConsumer
 {
  public bool Consume=true;public readonly List<(int,int)> Lines=[];
  public bool ShouldProvideLineInfo=>Consume;
  public void SetLineInfo(int lineNumber,int linePosition)=>Lines.Add((lineNumber,linePosition));
 }
}

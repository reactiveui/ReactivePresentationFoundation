using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
class Program {
static string Name(MetadataReader r, TypeDefinitionHandle h) {var t=r.GetTypeDefinition(h);return t.IsNested?Name(r,t.GetDeclaringType())+"+"+r.GetString(t.Name):r.GetString(t.Namespace)+"."+r.GetString(t.Name);}
static bool Public(MetadataReader r,TypeDefinitionHandle h){var t=r.GetTypeDefinition(h);var a=t.Attributes&TypeAttributes.VisibilityMask; return a==TypeAttributes.Public || ((a==TypeAttributes.NestedPublic||a==TypeAttributes.NestedFamily||a==TypeAttributes.NestedFamORAssem)&&Public(r,t.GetDeclaringType()));}
static string Token(byte[] b,bool full){if(b.Length==0)return "null";if(full)b=SHA1.HashData(b).TakeLast(8).Reverse().ToArray();return Convert.ToHexString(b).ToLowerInvariant();}
static string Ref(MetadataReader r,AssemblyReferenceHandle h){var a=r.GetAssemblyReference(h);return $"{r.GetString(a.Name)}, Version={a.Version}, Culture={(a.Culture.IsNil?"neutral":r.GetString(a.Culture))}, PublicKeyToken={Token(r.GetBlobBytes(a.PublicKeyOrToken),(a.Flags&AssemblyFlags.PublicKey)!=0)}";}
static string Export(MetadataReader r, ExportedTypeHandle h){var e=r.GetExportedType(h);return e.Implementation.Kind==HandleKind.ExportedType?Export(r,(ExportedTypeHandle)e.Implementation)+"+"+r.GetString(e.Name):r.GetString(e.Namespace)+"."+r.GetString(e.Name);}
static string Destination(MetadataReader r,ExportedTypeHandle h){var e=r.GetExportedType(h);return e.Implementation.Kind==HandleKind.AssemblyReference?Ref(r,(AssemblyReferenceHandle)e.Implementation):e.Implementation.Kind==HandleKind.ExportedType?Destination(r,(ExportedTypeHandle)e.Implementation):e.Implementation.Kind.ToString();}
static object Inspect(string p){using var pe=new PEReader(File.OpenRead(p));var r=pe.GetMetadataReader();var a=r.GetAssemblyDefinition();var defs=r.TypeDefinitions.Where(h=>Public(r,h)).Select(h=>Name(r,h)).Order().ToArray();var forwards=r.ExportedTypes.Select(h=>new {type=Export(r,h),forwarder=r.GetExportedType(h).IsForwarder,destination=Destination(r,h)}).OrderBy(x=>x.type).ToArray();var refs=r.TypeReferences.Select(h=>r.GetTypeReference(h)).Where(t=>t.ResolutionScope.Kind==HandleKind.AssemblyReference).Select(t=>new {type=r.GetString(t.Namespace)+"."+r.GetString(t.Name),scope=Ref(r,(AssemblyReferenceHandle)t.ResolutionScope)}).Where(x=>x.scope.StartsWith("WindowsBase,")||x.scope.StartsWith("RPF.WindowsBase,")).OrderBy(x=>x.type).ToArray();return new{path=p,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant(),identity=$"{r.GetString(a.Name)}, Version={a.Version}, Culture={(a.Culture.IsNil?"neutral":r.GetString(a.Culture))}, PublicKeyToken={Token(r.GetBlobBytes(a.PublicKey),true)}",mvid=r.GetGuid(r.GetModuleDefinition().Mvid),publicTypes=defs,exportedTypes=forwards,assemblyReferences=r.AssemblyReferences.Select(h=>Ref(r,h)).ToArray(),windowsBaseTypeReferences=refs};}
static void Main(string[] args){Console.WriteLine(JsonSerializer.Serialize(args.Select(Inspect).ToArray(),new JsonSerializerOptions{WriteIndented=true}));}}

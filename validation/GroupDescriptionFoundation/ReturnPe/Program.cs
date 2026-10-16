// Public declaration metadata only: no MethodBodyBlock, IL, private fields or Microsoft source.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var path]) throw new ArgumentException("PINNED_WINDOWSBASE_METADATA_PATH");
using var stream = File.OpenRead(path);
var hash = Convert.ToHexStringLower(SHA256.HashData(stream));
stream.Position = 0;
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var typeHandle = reader.TypeDefinitions.Single(handle =>
{
    var type = reader.GetTypeDefinition(handle);
    return reader.GetString(type.Namespace) == "System.ComponentModel" && reader.GetString(type.Name) == "GroupDescription";
});
var methods = reader.GetTypeDefinition(typeHandle).GetMethods().Select(handle =>
{
    var method = reader.GetMethodDefinition(handle);
    var name = reader.GetString(method.Name);
    var access = method.Attributes & MethodAttributes.MemberAccessMask;
    var selected = name != ".ctor" && (access is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem || name.StartsWith("System.ComponentModel.INotifyPropertyChanged.", StringComparison.Ordinal));
    var parameters = method.GetParameters().Select(parameterHandle =>
    {
        var parameter = reader.GetParameter(parameterHandle);
        var constantHandle = parameter.GetDefaultValue();
        object? constant = null;
        if (!constantHandle.IsNil)
        {
            var value = reader.GetConstant(constantHandle);
            constant = new { token = MetadataTokens.GetToken(constantHandle), typeCode = value.TypeCode.ToString(), bytes = Convert.ToHexStringLower(reader.GetBlobBytes(value.Value)) };
        }
        return new { token = MetadataTokens.GetToken(parameterHandle), sequence = parameter.SequenceNumber, name = reader.GetString(parameter.Name), flags = parameter.Attributes.ToString(), hasDefaultFlag = (parameter.Attributes & ParameterAttributes.HasDefault) != 0, hasConstant = !constantHandle.IsNil, constant };
    }).ToArray();
    var returns = parameters.Where(parameter => parameter.sequence == 0).ToArray();
    return new { selected, name, token = MetadataTokens.GetToken(handle), flags = method.Attributes.ToString(), returnParamRows = returns, returnHasDefaultFlag = returns.Any(parameter => parameter.hasDefaultFlag), returnHasConstant = returns.Any(parameter => parameter.hasConstant), parameters };
}).Where(method => method.selected).ToArray();
var noReturnDefaults = methods.All(method => !method.returnHasDefaultFlag && !method.returnHasConstant);
Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = hash, type = "System.ComponentModel.GroupDescription", methods, selectedMethods = methods.Length, returnParamRows = methods.Sum(method => method.returnParamRows.Length), noReturnDefaults, scope = "Public/protected declarations and explicit public-interface event map methods; raw Param/Constant tables only, no implementation bodies." }, new JsonSerializerOptions { WriteIndented = true }));
return methods.Length == 13 && noReturnDefaults ? 0 : 1;

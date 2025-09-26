using SwaggerCodeGenerator.Models;
using System.Text;
using System.Text.Json;

namespace SwaggerCodeGenerator.Generators;

/// <summary>
///     C# 代码生成器
/// </summary>
public class CSharpCodeGenerator(SwaggerDocument swagger, string outputPath, string namespaceName = "ApiClient")
{
    private readonly HashSet<string> _generatedModels = [];

    /// <summary>
    ///     生成所有代码
    /// </summary>
    public async Task GenerateAllAsync()
    {
        // 创建输出目录
        Directory.CreateDirectory(outputPath);
        Directory.CreateDirectory(Path.Combine(outputPath, "Models"));
        Directory.CreateDirectory(Path.Combine(outputPath, "Services"));

        // 生成模型类
        await GenerateModelsAsync();

        // 生成服务类
        await GenerateServicesAsync();

        // 生成主客户端类
        await GenerateMainClientAsync();

        // 生成配置类
        await GenerateConfigurationAsync();

        // 生成项目文件
        await GenerateProjectFileAsync();

        Console.WriteLine($"代码生成完成，输出路径: {outputPath}");
    }

    /// <summary>
    ///     生成模型类
    /// </summary>
    private async Task GenerateModelsAsync()
    {
        foreach (var schema in swagger.Components.Schemas)
            if (!_generatedModels.Contains(schema.Key))
            {
                var code = GenerateModelClass(schema.Key, schema.Value);
                var filePath = Path.Combine(outputPath, "Models", $"{schema.Key}.cs");
                await File.WriteAllTextAsync(filePath, code);
                _generatedModels.Add(schema.Key);
            }
    }

    /// <summary>
    ///     生成单个模型类
    /// </summary>
    private string GenerateModelClass(string className, Schema schema)
    {
        var sb = new StringBuilder();

        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using System.Text.Json.Serialization;");
        sb.AppendLine("using Newtonsoft.Json;");
        sb.AppendLine();
        sb.AppendLine($"namespace {namespaceName}.Models;");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(schema.Description))
        {
            sb.AppendLine("/// <summary>");
            sb.AppendLine($"/// {CleanDescription(schema.Description)}");
            sb.AppendLine("/// </summary>");
        }

        if (schema.Enum is { Length: > 0 })
        {
            // 生成枚举
            sb.AppendLine($"public enum {className}");
            sb.AppendLine("{");

            for (var i = 0; i < schema.Enum.Length; i++)
            {
                var value = schema.Enum[i];
                if (value.ValueKind == JsonValueKind.Number)
                    sb.AppendLine($"    Value{i} = {value.GetInt32()}{(i < schema.Enum.Length - 1 ? "," : "")}");
                else if (value.ValueKind == JsonValueKind.String)
                    sb.AppendLine(
                        $"    {SanitizeIdentifier(value.GetString() ?? $"Value{i}")}{(i < schema.Enum.Length - 1 ? "," : "")}");
            }

            sb.AppendLine("}");
        }
        else
        {
            // 生成类
            sb.AppendLine($"public class {className}");
            sb.AppendLine("{");

            foreach (var property in schema.Properties)
                GenerateProperty(sb, property.Key, property.Value, schema.Required.Contains(property.Key));

            sb.AppendLine("}");
        }

        return sb.ToString();
    }

    /// <summary>
    ///     生成属性
    /// </summary>
    private void GenerateProperty(StringBuilder sb, string propertyName, Schema propertySchema, bool isRequired)
    {
        if (!string.IsNullOrEmpty(propertySchema.Description))
        {
            sb.AppendLine("    /// <summary>");
            sb.AppendLine($"    /// {CleanDescription(propertySchema.Description)}");
            sb.AppendLine("    /// </summary>");
        }

        sb.AppendLine($"    [JsonPropertyName(\"{propertyName}\")]");
        sb.AppendLine($"    [JsonProperty(\"{propertyName}\")]");

        var csharpType = GetCSharpType(propertySchema);
        var nullable = propertySchema.Nullable || !isRequired;

        // 只对值类型添加?，但要避免重复添加
        var valueTypes = new[]
            { "int", "long", "float", "double", "decimal", "bool", "DateTime", "DateOnly", "TimeOnly" };
        if (nullable && !csharpType.EndsWith("?") && valueTypes.Contains(csharpType)) csharpType += "?";

        var capitalizedName = CapitalizeName(propertyName);
        sb.AppendLine(
            $"    public {csharpType} {capitalizedName} {{ get; set; }}{GetDefaultValue(propertySchema, nullable)}");
        sb.AppendLine();
    }

    /// <summary>
    ///     获取C#类型
    /// </summary>
    private string GetCSharpType(Schema schema)
    {
        if (!string.IsNullOrEmpty(schema.Ref)) return ExtractModelNameFromRef(schema.Ref);

        return schema.Type.ToLower() switch
        {
            "string" => schema.Format switch
            {
                "date-time" => "DateTime",
                "date" => "DateOnly",
                "time" => "TimeOnly",
                "binary" => "byte[]",
                _ => "string"
            },
            "integer" => schema.Format switch
            {
                "int64" => "long",
                _ => "int"
            },
            "number" => schema.Format switch
            {
                "float" => "float",
                "double" => "double",
                _ => "decimal"
            },
            "boolean" => "bool",
            "array" => $"List<{GetCSharpType(schema.Items!)}>",
            "object" when schema.Properties.Any() => "object",
            _ => "object"
        };
    }

    /// <summary>
    ///     获取默认值
    /// </summary>
    private string GetDefaultValue(Schema schema, bool nullable)
    {
        if (schema.Type == "array") return " = new();";

        if (schema.Type == "object" && schema.Properties.Any()) return " = new();";

        if (!nullable && schema.Type == "string") return " = string.Empty;";

        return "";
    }

    /// <summary>
    ///     生成服务类
    /// </summary>
    private async Task GenerateServicesAsync()
    {
        var tagGroups = swagger.Paths
            .SelectMany(p => GetOperationsFromPath(p.Key, p.Value))
            .GroupBy(o => o.Operation.Tags.FirstOrDefault() ?? "Default");

        foreach (var tagGroup in tagGroups)
        {
            var serviceCode = GenerateServiceClass(tagGroup.Key, tagGroup.ToList());
            var filePath = Path.Combine(outputPath, "Services", $"{CapitalizeName(tagGroup.Key)}Service.cs");
            await File.WriteAllTextAsync(filePath, serviceCode);
        }
    }

    /// <summary>
    ///     生成单个服务类
    /// </summary>
    private string GenerateServiceClass(string tag, List<OperationInfo> operations)
    {
        var sb = new StringBuilder();
        var serviceName = $"{CapitalizeName(tag)}Service";

        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using System.Linq;");
        sb.AppendLine("using System.Net.Http;");
        sb.AppendLine("using System.Text;");
        sb.AppendLine("using System.Threading.Tasks;");
        sb.AppendLine("using System.Text.Json;");
        sb.AppendLine("using Newtonsoft.Json;");
        sb.AppendLine($"using {namespaceName}.Models;");
        sb.AppendLine();
        sb.AppendLine($"namespace {namespaceName}.Services;");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine($"/// {tag} 相关服务");
        sb.AppendLine("/// </summary>");
        sb.AppendLine($"public class {serviceName}");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly HttpClient _httpClient;");
        sb.AppendLine("    private readonly ApiConfiguration _configuration;");
        sb.AppendLine();
        sb.AppendLine($"    public {serviceName}(HttpClient httpClient, ApiConfiguration configuration)");
        sb.AppendLine("    {");
        sb.AppendLine("        _httpClient = httpClient;");
        sb.AppendLine("        _configuration = configuration;");
        sb.AppendLine("    }");
        sb.AppendLine();

        foreach (var operation in operations) GenerateServiceMethod(sb, operation);

        sb.AppendLine("}");
        return sb.ToString();
    }

    /// <summary>
    ///     生成服务方法
    /// </summary>
    private void GenerateServiceMethod(StringBuilder sb, OperationInfo operation)
    {
        var methodName = GenerateMethodName(operation.Path, operation.HttpMethod);
        var returnType = GetReturnType(operation.Operation);

        // 生成方法注释
        sb.AppendLine("    /// <summary>");
        sb.AppendLine($"    /// {CleanDescription(operation.Operation.Summary)}");
        if (!string.IsNullOrEmpty(operation.Operation.Description))
            sb.AppendLine($"    /// {CleanDescription(operation.Operation.Description)}");
        sb.AppendLine("    /// </summary>");

        // 生成方法签名
        var parameters = GenerateMethodParameters(operation);
        sb.AppendLine($"    public async Task<{returnType}> {methodName}Async({string.Join(", ", parameters)})");
        sb.AppendLine("    {");

        // 生成方法体
        GenerateMethodBody(sb, operation, returnType);

        sb.AppendLine("    }");
        sb.AppendLine();
    }

    /// <summary>
    ///     生成方法体
    /// </summary>
    private void GenerateMethodBody(StringBuilder sb, OperationInfo operation, string returnType)
    {
        // 首先获取所有参数名映射，需要与参数生成保持一致
        var parameterNameMap = new Dictionary<string, string>();
        var usedParameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 确保系统保留字段被预留
        usedParameterNames.Add("httpRequest");
        usedParameterNames.Add("response");
        usedParameterNames.Add("content");
        usedParameterNames.Add("json");
        usedParameterNames.Add("url");

        // 构建参数名映射（必须与GenerateMethodParameters保持相同的顺序）
        // 路径参数
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "path"))
        {
            var uniqueName = GetUniqueParameterName(param.Name, usedParameterNames);
            parameterNameMap[param.Name] = uniqueName;
        }

        // 查询参数
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "query"))
        {
            var uniqueName = GetUniqueParameterName(param.Name, usedParameterNames);
            parameterNameMap[param.Name] = uniqueName;
        }

        // 请求体参数
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "body"))
        {
            var uniqueName = GetUniqueParameterName(param.Name, usedParameterNames);
            parameterNameMap[param.Name] = uniqueName;
        }

        // 请求体参数名
        string? requestBodyParamName = null;
        if (operation.Operation.RequestBody != null)
            requestBodyParamName = GetUniqueParameterName("requestBody", usedParameterNames);

        sb.AppendLine("        try");
        sb.AppendLine("        {");

        // 构建URL
        var pathWithParams = operation.Path;
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "path"))
        {
            var paramName = parameterNameMap[param.Name];
            var paramType = GetCSharpType(param.Schema!);
            var isNullable = paramType.EndsWith("?") || paramType == "string";

            if (isNullable)
                pathWithParams = pathWithParams.Replace($"{{{param.Name}}}",
                    $"{{Uri.EscapeDataString({paramName}?.ToString() ?? string.Empty)}}");
            else
                pathWithParams = pathWithParams.Replace($"{{{param.Name}}}",
                    $"{{Uri.EscapeDataString({paramName}.ToString())}}");
        }

        sb.AppendLine($"            var url = $\"{pathWithParams}\";");

        // 处理查询参数
        var queryParams = operation.Operation.Parameters.Where(p => p.In == "query").ToList();
        if (queryParams.Any())
        {
            sb.AppendLine("            var queryParams = new List<string>();");
            foreach (var param in queryParams)
            {
                var paramName = parameterNameMap[param.Name];
                sb.AppendLine($"            if ({paramName} != null)");
                sb.AppendLine(
                    $"                queryParams.Add($\"{param.Name}={{Uri.EscapeDataString({paramName}.ToString())}}\");");
            }

            sb.AppendLine("            if (queryParams.Any())");
            sb.AppendLine("                url += \"?\" + string.Join(\"&\", queryParams);");
            sb.AppendLine();
        }

        // 创建请求
        sb.AppendLine(
            $"            using var httpRequest = new HttpRequestMessage(HttpMethod.{CapitalizeName(operation.HttpMethod)}, url);");

        // 添加请求头
        sb.AppendLine("            if (!string.IsNullOrEmpty(_configuration.AccessToken))");
        sb.AppendLine(
            "                httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(\"Bearer\", _configuration.AccessToken);");
        sb.AppendLine();

        // 处理请求体
        if (operation.Operation.RequestBody != null && !string.IsNullOrEmpty(requestBodyParamName))
        {
            sb.AppendLine($"            if ({requestBodyParamName} != null)");
            sb.AppendLine("            {");
            sb.AppendLine($"                var json = JsonConvert.SerializeObject({requestBodyParamName});");
            sb.AppendLine(
                "                httpRequest.Content = new StringContent(json, Encoding.UTF8, \"application/json\");");
            sb.AppendLine("            }");
            sb.AppendLine();
        }

        // 发送请求
        sb.AppendLine("            using var response = await _httpClient.SendAsync(httpRequest);");
        sb.AppendLine("            var content = await response.Content.ReadAsStringAsync();");
        sb.AppendLine();
        sb.AppendLine("            if (response.IsSuccessStatusCode)");
        sb.AppendLine("            {");

        if (returnType != "object")
            sb.AppendLine(
                $"                return JsonConvert.DeserializeObject<{returnType}>(content) ?? new {returnType}();");
        else
            sb.AppendLine("                return JsonConvert.DeserializeObject(content) ?? new object();");

        sb.AppendLine("            }");
        sb.AppendLine("            else");
        sb.AppendLine("            {");
        sb.AppendLine(
            "                throw new HttpRequestException($\"API调用失败: {response.StatusCode} - {content}\");");
        sb.AppendLine("            }");
        sb.AppendLine("        }");
        sb.AppendLine("        catch (Exception ex)");
        sb.AppendLine("        {");
        sb.AppendLine($"            throw new Exception($\"调用 {operation.Path} 时发生错误\", ex);");
        sb.AppendLine("        }");
    }

    /// <summary>
    ///     生成方法参数
    /// </summary>
    private List<string> GenerateMethodParameters(OperationInfo operation)
    {
        var parameters = new List<string>();
        var requiredParameters = new List<string>();
        var optionalParameters = new List<string>();
        var usedParameterNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 确保系统保留字段被预留
        usedParameterNames.Add("httpRequest");
        usedParameterNames.Add("response");
        usedParameterNames.Add("content");
        usedParameterNames.Add("json");
        usedParameterNames.Add("url");

        // 路径参数（总是必需的）
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "path"))
        {
            var paramType = GetCSharpType(param.Schema!);
            var paramName = GetUniqueParameterName(param.Name, usedParameterNames);
            requiredParameters.Add($"{paramType} {paramName}");
        }

        // 查询参数
        foreach (var param in operation.Operation.Parameters.Where(p => p.In == "query"))
        {
            var paramType = GetCSharpType(param.Schema!);
            var paramName = GetUniqueParameterName(param.Name, usedParameterNames);

            if (param.Required)
                requiredParameters.Add($"{paramType} {paramName}");
            else
                optionalParameters.Add($"{paramType}? {paramName} = null");
        }

        // 请求体参数
        if (operation.Operation.RequestBody != null)
        {
            var requestBodyType = GetRequestBodyType(operation.Operation.RequestBody);
            if (!string.IsNullOrEmpty(requestBodyType))
            {
                var paramName = GetUniqueParameterName("requestBody", usedParameterNames);

                if (operation.Operation.RequestBody.Required)
                    requiredParameters.Add($"{requestBodyType} {paramName}");
                else
                    optionalParameters.Add($"{requestBodyType}? {paramName} = null");
            }
        }

        // 合并参数：先必需参数，后可选参数
        parameters.AddRange(requiredParameters);
        parameters.AddRange(optionalParameters);

        return parameters;
    }

    /// <summary>
    ///     获取唯一的参数名称
    /// </summary>
    private string GetUniqueParameterName(string originalName, HashSet<string> usedNames)
    {
        var sanitized = SanitizeParameterName(originalName);
        var paramName = sanitized;
        var counter = 1;

        while (usedNames.Contains(paramName))
        {
            paramName = $"{sanitized}{counter}";
            counter++;
        }

        usedNames.Add(paramName);
        return paramName;
    }

    /// <summary>
    ///     生成主客户端类
    /// </summary>
    private async Task GenerateMainClientAsync()
    {
        var sb = new StringBuilder();

        sb.AppendLine("using System;");
        sb.AppendLine("using System.Net.Http;");
        sb.AppendLine($"using {namespaceName}.Services;");
        sb.AppendLine();
        sb.AppendLine($"namespace {namespaceName};");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// API 客户端主类");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("public class ApiClient : IDisposable");
        sb.AppendLine("{");
        sb.AppendLine("    private readonly HttpClient _httpClient;");
        sb.AppendLine("    private readonly ApiConfiguration _configuration;");
        sb.AppendLine("    private readonly bool _disposeHttpClient;");
        sb.AppendLine();

        // 生成服务属性
        var tags = swagger.Paths
            .SelectMany(p => GetOperationsFromPath(p.Key, p.Value))
            .SelectMany(o => o.Operation.Tags)
            .Distinct()
            .Where(t => !string.IsNullOrEmpty(t));

        foreach (var tag in tags)
        {
            var serviceName = $"{CapitalizeName(tag)}Service";
            sb.AppendLine($"    public {serviceName} {CapitalizeName(tag)} {{ get; }}");
        }

        sb.AppendLine();

        // 构造函数
        sb.AppendLine("    public ApiClient(string baseUrl, string? accessToken = null)");
        sb.AppendLine("        : this(new HttpClient(), baseUrl, accessToken, true)");
        sb.AppendLine("    {");
        sb.AppendLine("    }");
        sb.AppendLine();

        sb.AppendLine(
            "    public ApiClient(HttpClient httpClient, string baseUrl, string? accessToken = null, bool disposeHttpClient = false)");
        sb.AppendLine("    {");
        sb.AppendLine("        _httpClient = httpClient;");
        sb.AppendLine("        _disposeHttpClient = disposeHttpClient;");
        sb.AppendLine("        _configuration = new ApiConfiguration");
        sb.AppendLine("        {");
        sb.AppendLine("            BaseUrl = baseUrl,");
        sb.AppendLine("            AccessToken = accessToken");
        sb.AppendLine("        };");
        sb.AppendLine();
        sb.AppendLine("        if (!string.IsNullOrEmpty(baseUrl))");
        sb.AppendLine("            _httpClient.BaseAddress = new Uri(baseUrl);");
        sb.AppendLine();

        // 初始化服务
        foreach (var tag in tags)
        {
            var serviceName = $"{CapitalizeName(tag)}Service";
            sb.AppendLine($"        {CapitalizeName(tag)} = new {serviceName}(_httpClient, _configuration);");
        }

        sb.AppendLine("    }");
        sb.AppendLine();

        // 设置访问令牌的方法
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// 设置访问令牌");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    public void SetAccessToken(string accessToken)");
        sb.AppendLine("    {");
        sb.AppendLine("        _configuration.AccessToken = accessToken;");
        sb.AppendLine("    }");
        sb.AppendLine();

        // Dispose 方法
        sb.AppendLine("    public void Dispose()");
        sb.AppendLine("    {");
        sb.AppendLine("        if (_disposeHttpClient)");
        sb.AppendLine("            _httpClient?.Dispose();");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        var filePath = Path.Combine(outputPath, "ApiClient.cs");
        await File.WriteAllTextAsync(filePath, sb.ToString());
    }

    /// <summary>
    ///     生成配置类
    /// </summary>
    private async Task GenerateConfigurationAsync()
    {
        var sb = new StringBuilder();

        sb.AppendLine("using System;");
        sb.AppendLine();
        sb.AppendLine($"namespace {namespaceName};");
        sb.AppendLine();
        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// API 配置");
        sb.AppendLine("/// </summary>");
        sb.AppendLine("public class ApiConfiguration");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// 基础URL");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    public string BaseUrl { get; set; } = string.Empty;");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// 访问令牌");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    public string? AccessToken { get; set; }");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.AppendLine("    /// 请求超时时间（秒）");
        sb.AppendLine("    /// </summary>");
        sb.AppendLine("    public int TimeoutSeconds { get; set; } = 30;");
        sb.AppendLine("}");

        var filePath = Path.Combine(outputPath, "ApiConfiguration.cs");
        await File.WriteAllTextAsync(filePath, sb.ToString());
    }

    /// <summary>
    ///     生成项目文件
    /// </summary>
    private async Task GenerateProjectFileAsync()
    {
        var sb = new StringBuilder();

        sb.AppendLine("<Project Sdk=\"Microsoft.NET.Sdk\">");
        sb.AppendLine();
        sb.AppendLine("  <PropertyGroup>");
        sb.AppendLine("    <TargetFramework>netstandard2.0</TargetFramework>");
        sb.AppendLine("    <LangVersion>latest</LangVersion>");
        sb.AppendLine("    <Nullable>enable</Nullable>");
        sb.AppendLine("    <GeneratePackageOnBuild>false</GeneratePackageOnBuild>");
        sb.AppendLine("    <PackageId>ApiClient</PackageId>");
        sb.AppendLine("    <Version>1.0.0</Version>");
        sb.AppendLine("    <Authors>SwaggerCodeGenerator</Authors>");
        sb.AppendLine("    <Description>Auto-generated API client from Swagger specification</Description>");
        sb.AppendLine("  </PropertyGroup>");
        sb.AppendLine();
        sb.AppendLine("  <ItemGroup>");
        sb.AppendLine("    <PackageReference Include=\"System.Net.Http\" Version=\"4.3.4\" />");
        sb.AppendLine("    <PackageReference Include=\"System.Text.Json\" Version=\"8.0.4\" />");
        sb.AppendLine("    <PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.3\" />");
        sb.AppendLine("  </ItemGroup>");
        sb.AppendLine();
        sb.AppendLine("</Project>");

        var filePath = Path.Combine(outputPath, "ApiClient.csproj");
        await File.WriteAllTextAsync(filePath, sb.ToString());
    }

    // 辅助方法
    private List<OperationInfo> GetOperationsFromPath(string path, PathItem pathItem)
    {
        var operations = new List<OperationInfo>();

        if (pathItem.Get != null) operations.Add(new OperationInfo(path, "get", pathItem.Get));
        if (pathItem.Post != null) operations.Add(new OperationInfo(path, "post", pathItem.Post));
        if (pathItem.Put != null) operations.Add(new OperationInfo(path, "put", pathItem.Put));
        if (pathItem.Delete != null) operations.Add(new OperationInfo(path, "delete", pathItem.Delete));
        if (pathItem.Patch != null) operations.Add(new OperationInfo(path, "patch", pathItem.Patch));

        return operations;
    }

    private string GenerateMethodName(string path, string httpMethod)
    {
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Where(s => !s.StartsWith("{"))
            .Select(CapitalizeName);

        var methodPrefix = httpMethod.ToLower() switch
        {
            "get" => "Get",
            "post" => "Create",
            "put" => "Update",
            "delete" => "Delete",
            "patch" => "Patch",
            _ => CapitalizeName(httpMethod)
        };

        return methodPrefix + string.Join("", segments);
    }

    private string GetReturnType(Operation operation)
    {
        var response200 = operation.Responses.GetValueOrDefault("200");
        if (response200?.Content?.ContainsKey("application/json") == true)
        {
            var schema = response200.Content["application/json"].Schema;
            if (schema != null) return GetCSharpType(schema);
        }

        return "object";
    }

    private string GetRequestBodyType(RequestBody requestBody)
    {
        var jsonContent = requestBody.Content.GetValueOrDefault("application/json");
        if (jsonContent?.Schema != null) return GetCSharpType(jsonContent.Schema);
        return "object";
    }

    private string GetRequestBodyParameter(Operation operation)
    {
        if (operation.RequestBody != null) return "request";
        return string.Empty;
    }

    private string ExtractModelNameFromRef(string refPath)
    {
        return refPath.Split('/').LastOrDefault() ?? "object";
    }

    private string CapitalizeName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        return char.ToUpper(name[0]) + name.Substring(1);
    }

    private string SanitizeIdentifier(string identifier)
    {
        if (string.IsNullOrEmpty(identifier)) return "Unknown";

        var sanitized = new StringBuilder();
        foreach (var c in identifier)
            if (char.IsLetterOrDigit(c) || c == '_')
                sanitized.Append(c);
            else
                sanitized.Append('_');

        var result = sanitized.ToString();
        if (char.IsDigit(result[0]))
            result = "_" + result;

        return result;
    }

    private string SanitizeParameterName(string parameterName)
    {
        return SanitizeIdentifier(parameterName);
    }

    private string CleanDescription(string description)
    {
        return description
            .Replace("\r\n", " ")
            .Replace("\n", " ")
            .Replace("\r", " ")
            .Replace("&nbsp;", " ")
            .Replace("&lt;", "<")
            .Replace("&gt;", ">")
            .Replace("&amp;", "&")
            .Replace("&quot;", "\"")
            .Replace("  ", " ")
            .Trim();
    }
}

/// <summary>
///     操作信息
/// </summary>
public record OperationInfo(string Path, string HttpMethod, Operation Operation);
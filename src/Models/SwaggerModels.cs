using System.Text.Json;
using System.Text.Json.Serialization;

namespace SwaggerCodeGenerator.Models;

/// <summary>
///     Swagger 文档的根对象
/// </summary>
public class SwaggerDocument
{
    [JsonPropertyName("openapi")] public string OpenApi { get; set; } = string.Empty;

    [JsonPropertyName("info")] public SwaggerInfo Info { get; set; } = new();

    [JsonPropertyName("paths")] public Dictionary<string, PathItem> Paths { get; set; } = new();

    [JsonPropertyName("components")] public Components Components { get; set; } = new();
}

/// <summary>
///     API 信息
/// </summary>
public class SwaggerInfo
{
    [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("version")] public string Version { get; set; } = string.Empty;
}

/// <summary>
///     组件定义
/// </summary>
public class Components
{
    [JsonPropertyName("schemas")] public Dictionary<string, Schema> Schemas { get; set; } = new();
}

/// <summary>
///     路径项
/// </summary>
public class PathItem
{
    [JsonPropertyName("get")] public Operation? Get { get; set; }

    [JsonPropertyName("post")] public Operation? Post { get; set; }

    [JsonPropertyName("put")] public Operation? Put { get; set; }

    [JsonPropertyName("delete")] public Operation? Delete { get; set; }

    [JsonPropertyName("patch")] public Operation? Patch { get; set; }
}

/// <summary>
///     操作定义
/// </summary>
public class Operation
{
    [JsonPropertyName("tags")] public List<string> Tags { get; set; } = new();

    [JsonPropertyName("summary")] public string Summary { get; set; } = string.Empty;

    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("operationId")] public string OperationId { get; set; } = string.Empty;

    [JsonPropertyName("parameters")] public List<Parameter> Parameters { get; set; } = new();

    [JsonPropertyName("requestBody")] public RequestBody? RequestBody { get; set; }

    [JsonPropertyName("responses")] public Dictionary<string, Response> Responses { get; set; } = new();
}

/// <summary>
///     参数定义
/// </summary>
public class Parameter
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;

    [JsonPropertyName("in")] public string In { get; set; } = string.Empty;

    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("required")] public bool Required { get; set; }

    [JsonPropertyName("schema")] public Schema? Schema { get; set; }
}

/// <summary>
///     请求体定义
/// </summary>
public class RequestBody
{
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("content")] public Dictionary<string, MediaType> Content { get; set; } = new();

    [JsonPropertyName("required")] public bool Required { get; set; }
}

/// <summary>
///     媒体类型定义
/// </summary>
public class MediaType
{
    [JsonPropertyName("schema")] public Schema? Schema { get; set; }
}

/// <summary>
///     响应定义
/// </summary>
public class Response
{
    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("content")] public Dictionary<string, MediaType> Content { get; set; } = new();
}

/// <summary>
///     模式定义
/// </summary>
public class Schema
{
    [JsonPropertyName("type")] public string Type { get; set; } = string.Empty;

    [JsonPropertyName("format")] public string Format { get; set; } = string.Empty;

    [JsonPropertyName("description")] public string Description { get; set; } = string.Empty;

    [JsonPropertyName("properties")] public Dictionary<string, Schema> Properties { get; set; } = new();

    [JsonPropertyName("required")] public List<string> Required { get; set; } = new();

    [JsonPropertyName("$ref")] public string Ref { get; set; } = string.Empty;

    [JsonPropertyName("items")] public Schema? Items { get; set; }

    [JsonPropertyName("enum")] public JsonElement[]? Enum { get; set; }

    [JsonPropertyName("nullable")] public bool Nullable { get; set; }

    [JsonPropertyName("example")] public JsonElement? Example { get; set; }

    [JsonPropertyName("allOf")] public List<Schema>? AllOf { get; set; }

    [JsonPropertyName("oneOf")] public List<Schema>? OneOf { get; set; }

    [JsonPropertyName("anyOf")] public List<Schema>? AnyOf { get; set; }
}
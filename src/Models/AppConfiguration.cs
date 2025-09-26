using System.Text.Json.Serialization;

namespace SwaggerCodeGenerator.Models;

/// <summary>
///     应用程序配置
/// </summary>
public class AppConfiguration
{
    /// <summary>
    ///     Swagger JSON 文件路径
    /// </summary>
    [JsonPropertyName("swaggerFilePath")]
    public string SwaggerFilePath { get; init; } = "swagger.json";

    /// <summary>
    ///     生成代码的输出路径
    /// </summary>
    [JsonPropertyName("outputPath")]
    public string OutputPath { get; init; } = "Generated";

    /// <summary>
    ///     生成代码的命名空间
    /// </summary>
    [JsonPropertyName("namespaceName")]
    public string NamespaceName { get; init; } = "ApiClient";

    /// <summary>
    ///     是否使用绝对路径（如果为false，则使用相对于当前目录的路径）
    /// </summary>
    [JsonPropertyName("useAbsolutePaths")]
    public bool UseAbsolutePaths { get; init; }
}
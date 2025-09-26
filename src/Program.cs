using SwaggerCodeGenerator.Generators;
using SwaggerCodeGenerator.Models;
using System.Text.Json;

namespace SwaggerCodeGenerator;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        try
        {
            Console.WriteLine("=== Swagger C# API 客户端代码生成器 ===");

            // 读取配置文件
            var config = await LoadConfigurationAsync();

            Console.WriteLine("配置信息:");
            Console.WriteLine($"  Swagger 文件路径: {config.SwaggerFilePath}");
            Console.WriteLine($"  输出路径: {config.OutputPath}");
            Console.WriteLine($"  命名空间: {config.NamespaceName}");
            Console.WriteLine($"  使用绝对路径: {config.UseAbsolutePaths}");
            Console.WriteLine();

            // 构建实际的文件路径
            var swaggerFilePath = GetActualPath(config.SwaggerFilePath, config.UseAbsolutePaths);
            var outputPath = GetActualPath(config.OutputPath, config.UseAbsolutePaths);

            if (!File.Exists(swaggerFilePath))
            {
                Console.WriteLine($"错误: 找不到 swagger.json 文件，路径: {swaggerFilePath}");
                Console.WriteLine("请确保 swagger.json 文件存在或修改 config.json 中的路径配置。");
                return;
            }

            Console.WriteLine($"正在读取 Swagger 文件: {swaggerFilePath}");

            // 读取并解析 Swagger 文件
            var jsonContent = await File.ReadAllTextAsync(swaggerFilePath);
            var swagger = JsonSerializer.Deserialize<SwaggerDocument>(jsonContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (swagger == null)
            {
                Console.WriteLine("错误: 无法解析 Swagger JSON 文件");
                return;
            }

            Console.WriteLine("Swagger 文档信息:");
            Console.WriteLine($"  标题: {swagger.Info.Title}");
            Console.WriteLine($"  版本: {swagger.Info.Version}");
            Console.WriteLine($"  API 路径数量: {swagger.Paths.Count}");
            Console.WriteLine($"  模型数量: {swagger.Components.Schemas.Count}");
            Console.WriteLine();

            Console.WriteLine($"生成路径: {outputPath}");
            Console.WriteLine("开始生成 C# 代码...");
            Console.WriteLine();

            // 创建代码生成器并生成代码，传入命名空间配置
            var generator = new CSharpCodeGenerator(swagger, outputPath, config.NamespaceName);
            await generator.GenerateAllAsync();

            Console.WriteLine();
            Console.WriteLine("=== 生成完成 ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"生成过程中发生错误: {ex.Message}");
            Console.WriteLine($"详细错误: {ex}");
        }

        Console.WriteLine();
        Console.WriteLine("按任意键退出...");
        Console.ReadKey();
    }

    /// <summary>
    ///     加载配置文件
    /// </summary>
    private static async Task<AppConfiguration> LoadConfigurationAsync()
    {
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "config.json");

        if (!File.Exists(configPath))
        {
            Console.WriteLine($"警告: 配置文件 {configPath} 不存在，使用默认配置。");
            Console.WriteLine("你可以创建 config.json 文件来自定义配置。");
            return new AppConfiguration();
        }

        try
        {
            var configContent = await File.ReadAllTextAsync(configPath);
            var config = JsonSerializer.Deserialize<AppConfiguration>(configContent, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            return config ?? new AppConfiguration();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"警告: 读取配置文件时发生错误: {ex.Message}");
            Console.WriteLine("使用默认配置。");
            return new AppConfiguration();
        }
    }

    /// <summary>
    ///     获取实际路径（绝对路径或相对路径）
    /// </summary>
    private static string GetActualPath(string path, bool useAbsolutePaths)
    {
        if (useAbsolutePaths || Path.IsPathRooted(path)) return path;

        return Path.Combine(Directory.GetCurrentDirectory(), path);
    }
}
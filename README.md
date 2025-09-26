# Swagger C# API 客户端代码生成器

基于 Swagger/OpenAPI 3.0 规范自动生成 C# API 客户端代码的工具。

## 功能特性

- ✅ 支持 OpenAPI 3.0 规范
- ✅ 生成完整的 C# API 客户端库
- ✅ 目标框架：.NET Standard 2.0（兼容 .NET Framework 4.6.1+ 和 .NET Core 2.0+）
- ✅ 异步编程模式（async/await）
- ✅ 完整的错误处理机制
- ✅ 支持认证 Token 管理
- ✅ 自动生成数据模型类
- ✅ 按 API 标签分组生成服务类
- ✅ 完整的 XML 文档注释
- ✅ 支持路径参数、查询参数、请求体
- ✅ JSON 序列化（Newtonsoft.Json 和 System.Text.Json）
- ✅ **配置文件支持**（可自定义命名空间、文件路径等）

## 快速开始

### 1. 准备工作

确保你的系统已安装：
- .NET 8.0 SDK 或更高版本

### 2. 配置文件

在项目根目录下创建 `config.json` 文件来自定义生成参数：

```json
{
  "swaggerFilePath": "swagger.json",
  "outputPath": "Generated",
  "namespaceName": "ApiClient",
  "useAbsolutePaths": false
}
```

#### 配置选项说明

| 选项 | 类型 | 默认值 | 说明 |
|-----|------|--------|------|
| `swaggerFilePath` | string | "swagger.json" | Swagger JSON 文件的路径 |
| `outputPath` | string | "Generated" | 生成代码的输出目录 |
| `namespaceName` | string | "ApiClient" | 生成的 C# 代码的根命名空间 |
| `useAbsolutePaths` | bool | false | 是否使用绝对路径 |

#### 配置示例

**基本配置：**
```json
{
  "swaggerFilePath": "api-docs/swagger.json",
  "outputPath": "MyApiClient",
  "namespaceName": "MyCompany.ApiClient"
}
```

**绝对路径配置：**
```json
{
  "swaggerFilePath": "C:\\Projects\\MyApi\\swagger.json",
  "outputPath": "C:\\Output\\ApiClient",
  "namespaceName": "MyCompany.Services.ApiClient",
  "useAbsolutePaths": true
}
```

### 3. 使用步骤

1. 将你的 `swagger.json` 文件放在配置的位置
2. 创建或修改 `config.json` 配置文件
3. 运行生成脚本：

**Windows (批处理):**
```batch
generate.bat
```

**Windows (PowerShell):**
```powershell
.\generate.ps1
```

**手动运行:**
```bash
dotnet build --configuration Release
dotnet run --configuration Release
```

### 4. 生成结果

生成的代码将保存在配置的 `outputPath` 目录下：

```
Generated/ (或你配置的输出目录)
├── ApiClient.cs                    # 主要的 API 客户端类
├── ApiConfiguration.cs             # 配置类
├── ApiClient.csproj                # 项目文件
├── Models/                         # 数据模型类
│   ├── LoginInput.cs
│   ├── AdminResult_LoginOutput.cs
│   ├── AccountTypeEnum.cs
│   └── ... (其他模型)
└── Services/                       # API 服务类
    ├── SysAuthService.cs           # 系统认证相关 API
    ├── SysUserService.cs           # 用户管理相关 API
    ├── SysLdapService.cs           # LDAP 相关 API
    └── ... (其他服务)
```

## 使用生成的客户端

### 1. 添加 NuGet 包依赖

在你的项目中添加以下 NuGet 包：

```xml
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
<PackageReference Include="System.Text.Json" Version="6.0.0" />
<PackageReference Include="Microsoft.Extensions.Http" Version="6.0.0" />
```

### 2. 基本用法

```csharp
using ApiClient; // 或使用你配置的命名空间
using ApiClient.Models;

// 创建客户端实例
var client = new ApiClient("https://your-api-base-url.com");

// 登录获取 Token
var loginInput = new LoginInput
{
    Account = "superadmin",
    Password = "123456"
};

try
{
    var loginResult = await client.SysAuth.CreateApiSysAuthLoginAsync(loginInput);
    
    if (loginResult?.Data?.AccessToken != null)
    {
        // 设置访问令牌
        client.SetAccessToken(loginResult.Data.AccessToken);
        
        // 现在可以调用需要认证的 API
        var userList = await client.SysUser.GetApiSysUserPageAsync();
        
        Console.WriteLine($"获取到 {userList?.Data?.Records?.Count} 个用户");
    }
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"API 调用失败: {ex.Message}");
}
catch (Exception ex)
{
    Console.WriteLine($"发生错误: {ex.Message}");
}
finally
{
    // 释放资源
    client.Dispose();
}
```

### 3. 高级用法

#### 自定义 HttpClient

```csharp
using var httpClient = new HttpClient();
httpClient.Timeout = TimeSpan.FromSeconds(60);

var client = new ApiClient(httpClient, "https://your-api-base-url.com", disposeHttpClient: false);
```

#### 依赖注入

```csharp
// Startup.cs 或 Program.cs
services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri("https://your-api-base-url.com");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// 使用
public class MyService
{
    private readonly ApiClient _apiClient;
    
    public MyService(ApiClient apiClient)
    {
        _apiClient = apiClient;
    }
    
    public async Task<List<User>> GetUsersAsync()
    {
        var result = await _apiClient.SysUser.GetApiSysUserPageAsync();
        return result?.Data?.Records ?? new List<User>();
    }
}
```

## 支持的 API 特性

### HTTP 方法
- ✅ GET
- ✅ POST  
- ✅ PUT
- ✅ DELETE
- ✅ PATCH

### 参数类型
- ✅ 路径参数 (path parameters)
- ✅ 查询参数 (query parameters)  
- ✅ 请求体 (request body)
- ✅ 表单数据 (form data)

### 数据类型
- ✅ 基本类型 (string, int, bool, DateTime 等)
- ✅ 数组和列表
- ✅ 复杂对象
- ✅ 枚举类型
- ✅ 可空类型

### 认证方式
- ✅ Bearer Token
- ✅ 自定义 Header

## 错误处理

生成的客户端提供了完整的错误处理：

```csharp
try
{
    var result = await client.SysAuth.CreateApiSysAuthLoginAsync(loginInput);
}
catch (HttpRequestException ex)
{
    // HTTP 错误 (4xx, 5xx)
    Console.WriteLine($"HTTP 错误: {ex.Message}");
}
catch (JsonException ex)
{
    // JSON 序列化/反序列化错误
    Console.WriteLine($"JSON 错误: {ex.Message}");
}
catch (TaskCanceledException ex)
{
    // 超时错误
    Console.WriteLine($"请求超时: {ex.Message}");
}
catch (Exception ex)
{
    // 其他错误
    Console.WriteLine($"未知错误: {ex.Message}");
}
```

## 配置说明

### 路径配置

#### 相对路径模式 (`useAbsolutePaths: false`)
- `swaggerFilePath` 和 `outputPath` 相对于程序运行目录
- 例如：`"swagger.json"` → `当前目录/swagger.json`

#### 绝对路径模式 (`useAbsolutePaths: true`)
- `swaggerFilePath` 和 `outputPath` 使用完整路径
- 例如：`"C:\\MyProject\\swagger.json"`

### 注意事项

- 如果 `config.json` 不存在，程序将使用默认配置
- 配置文件格式错误时，程序会显示警告并使用默认配置
- 输出目录不存在时会自动创建
- 命名空间名称会影响所有生成的类的命名空间

## 项目结构

```
SwaggerCodeGenerator/
├── SwaggerCodeGenerator.csproj     # 生成器项目文件
├── Program.cs                      # 主程序入口
├── config.json                     # 配置文件
├── config.example.json            # 配置文件示例
├── Models/
│   ├── SwaggerModels.cs           # Swagger 文档模型定义
│   └── AppConfiguration.cs        # 应用配置模型
├── Generators/
│   └── CSharpCodeGenerator.cs     # C# 代码生成器
├── Templates/
│   └── ApiClient.csproj.template  # 生成项目的模板文件
├── generate.bat                   # Windows 批处理脚本
├── generate.ps1                   # PowerShell 脚本
├── swagger.json                   # 你的 Swagger 文档
└── Generated/                     # 生成的代码输出目录
```

## 贡献

欢迎提交 Issue 和 Pull Request 来改进这个工具！

## 许可证

MIT License

## 更新日志

### v1.1.0
- ✅ 添加配置文件支持
- ✅ 支持自定义命名空间
- ✅ 支持自定义输入/输出路径
- ✅ 支持绝对路径和相对路径模式

### v1.0.0
- 初始版本
- 支持基本的 Swagger 3.0 解析
- 生成完整的 C# API 客户端
- 支持认证和错误处理
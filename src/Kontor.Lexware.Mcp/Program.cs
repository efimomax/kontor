using Kontor.Lexware;
using Kontor.Lexware.Mcp;
using ModelContextProtocol.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// stdout is the MCP channel; everything else goes to stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

var apiKey = Environment.GetEnvironmentVariable("LEXWARE_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    await Console.Error.WriteLineAsync("LEXWARE_API_KEY is not set. Create a key in Lexware Office under Erweiterungen → Public API.");
    return 1;
}

var readOnly = bool.TryParse(Environment.GetEnvironmentVariable("LEXWARE_MCP_READONLY"), out var ro) && ro;

builder.Services.AddLexwareClient(o =>
{
    o.ApiKey = apiKey;
    o.UserAgent = "kontor-lexware-mcp";
});
builder.Services.AddSingleton(new McpSettings(
    ReadOnly: readOnly,
    DownloadDirectory: Environment.GetEnvironmentVariable("LEXWARE_DOWNLOAD_DIR")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "Lexware")));

var mcp = builder.Services
    .AddMcpServer(o => o.ServerInfo = new() { Name = "kontor-lexware", Version = ServerVersion() })
    .WithStdioServerTransport()
    .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellationToken) =>
    {
        // Return Lexware's own error text to the MCP client (invalid key, validation issue, ...)
        try
        {
            return await next(context, cancellationToken);
        }
        catch (Exception ex) when (ex is LexwareApiException or ArgumentException or FormatException)
        {
            return new CallToolResult { IsError = true, Content = [new TextContentBlock { Text = ex.Message }] };
        }
    }))
    .WithTools<LexwareReadTools>();

if (!readOnly)
{
    mcp.WithTools<LexwareWriteTools>();
}

await builder.Build().RunAsync();
return 0;

static string ServerVersion() =>
    typeof(McpSettings).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
        .FirstOrDefault()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

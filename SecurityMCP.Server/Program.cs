using SecurityMCP.Server.Application;
using SecurityMCP.Server.Infrastructure.Adapters;
using SecurityMCP.Server.Infrastructure.Reporting;
using SecurityMCP.Server.Infrastructure.Diagnostics;
using SecurityMCP.Server.Core.Ports;
using System.Text.Json;
using System.Text.Json.Nodes;

// 1. Inicializacion de la Arquitectura Hexagonal
var scanners = new List<ISecurityScanner>
{
    new SastScanner(),
    new ScaScanner(),
    new DastScanner(),
    new IastScanner()
};
var pdfGen = new PdfGenerator();
var orchestrator = new SecurityOrchestrator(scanners, pdfGen);

// 2. Servidor MCP usando stdio
await Console.Error.WriteLineAsync("🔐 Security MCP Server iniciado. Escuchando en stdin/stdout...");
await Console.Error.WriteLineAsync("═══════════════════════════════════════════════════════════════");

while (true)
{
    var line = await Console.In.ReadLineAsync();
    if (string.IsNullOrEmpty(line)) break;

    try
    {
        var request = JsonSerializer.Deserialize<JsonNode>(line);
        if (request == null) continue;

        var id = request["id"];
        var method = request["method"]?.GetValue<string>();
        var paramsNode = request["params"];

        JsonNode response;

        switch (method)
        {
            case "initialize":
                await Console.Error.WriteLineAsync("→ Inicializando servidor...");
                response = new JsonObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id?.DeepClone(),
                    ["result"] = new JsonObject
                    {
                        ["protocolVersion"] = "2024-11-05",
                        ["serverInfo"] = new JsonObject
                        {
                            ["name"] = "Security MCP Server",
                            ["version"] = "1.0.0"
                        },
                        ["capabilities"] = new JsonObject
                        {
                            ["tools"] = new JsonObject()
                        }
                    }
                };
                break;

            case "initialized":
                await Console.Error.WriteLineAsync("✓ Servidor inicializado correctamente");
                continue;

            case "tools/list":
                await Console.Error.WriteLineAsync("→ Listando herramientas disponibles...");
                response = new JsonObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id?.DeepClone(),
                    ["result"] = new JsonObject
                    {
                        ["tools"] = new JsonArray
                        {
                            new JsonObject
                            {
                                ["name"] = "diagnose_tools",
                                ["description"] = "Verifica la disponibilidad de todas las herramientas de seguridad requeridas (semgrep, dependency-check, docker)",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject()
                                }
                            },
                            new JsonObject
                            {
                                ["name"] = "run_sast",
                                ["description"] = "Ejecuta un analisis estatico de codigo (SAST) usando Semgrep",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["projectPath"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "Ruta del proyecto a analizar"
                                        }
                                    },
                                    ["required"] = new JsonArray { "projectPath" }
                                }
                            },
                            new JsonObject
                            {
                                ["name"] = "run_sca",
                                ["description"] = "Ejecuta un analisis de composicion de software (SCA) usando OWASP Dependency-Check",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["projectPath"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "Ruta del proyecto a analizar"
                                        }
                                    },
                                    ["required"] = new JsonArray { "projectPath" }
                                }
                            },
                            new JsonObject
                            {
                                ["name"] = "run_dast",
                                ["description"] = "Ejecuta un analisis dinamico (DAST) usando OWASP ZAP",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["targetUrl"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "URL de la aplicacion a analizar"
                                        },
                                        ["projectPath"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "Ruta del proyecto donde guardar reportes"
                                        }
                                    },
                                    ["required"] = new JsonArray { "targetUrl", "projectPath" }
                                }
                            },
                            new JsonObject
                            {
                                ["name"] = "run_iast",
                                ["description"] = "Ejecuta un analisis interactivo (IAST) usando Semgrep Taint Analysis",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["projectPath"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "Ruta del proyecto a analizar"
                                        }
                                    },
                                    ["required"] = new JsonArray { "projectPath" }
                                }
                            },
                            new JsonObject
                            {
                                ["name"] = "consolidate_report",
                                ["description"] = "Genera un reporte PDF consolidado con todos los analisis de seguridad",
                                ["inputSchema"] = new JsonObject
                                {
                                    ["type"] = "object",
                                    ["properties"] = new JsonObject
                                    {
                                        ["projectPath"] = new JsonObject
                                        {
                                            ["type"] = "string",
                                            ["description"] = "Ruta del proyecto donde se generara el PDF"
                                        }
                                    },
                                    ["required"] = new JsonArray { "projectPath" }
                                }
                            }
                        }
                    }
                };
                break;

            case "tools/call":
                var toolName = paramsNode?["name"]?.GetValue<string>();
                var arguments = paramsNode?["arguments"]?.AsObject();
                
                await Console.Error.WriteLineAsync($"→ Ejecutando herramienta: {toolName}");
                
                string result = "";
                try
                {
                    result = toolName switch
                    {
                        "diagnose_tools" => await ToolDiagnosticService.GenerateDiagnosticReport(
                            new[] { "semgrep", "dependency-check", "docker" }),
                        
                        "run_sast" => await orchestrator.RunSastAsync(
                            arguments?["projectPath"]?.GetValue<string>() ?? "/code"),
                        
                        "run_sca" => await orchestrator.RunScaAsync(
                            arguments?["projectPath"]?.GetValue<string>() ?? "/code"),
                        
                        "run_dast" => await orchestrator.RunDastAsync(
                            arguments?["targetUrl"]?.GetValue<string>() ?? "http://localhost",
                            arguments?["projectPath"]?.GetValue<string>() ?? "/code"),
                        
                        "run_iast" => await orchestrator.RunIastAsync(
                            arguments?["projectPath"]?.GetValue<string>() ?? "/code"),
                        
                        "consolidate_report" => orchestrator.ConsolidateReport(
                            arguments?["projectPath"]?.GetValue<string>() ?? "/code"),
                        
                        _ => "❌ Herramienta no encontrada"
                    };

                    await Console.Error.WriteLineAsync($"✓ Herramienta completada: {toolName}");
                }
                catch (Exception ex)
                {
                    result = $"❌ Error ejecutando {toolName}: {ex.Message}";
                    await Console.Error.WriteLineAsync($"❌ Error: {ex.Message}");
                }

                response = new JsonObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id?.DeepClone(),
                    ["result"] = new JsonObject
                    {
                        ["content"] = new JsonArray
                        {
                            new JsonObject
                            {
                                ["type"] = "text",
                                ["text"] = result
                            }
                        }
                    }
                };
                break;

            default:
                await Console.Error.WriteLineAsync($"⚠ Metodo no encontrado: {method}");
                response = new JsonObject
                {
                    ["jsonrpc"] = "2.0",
                    ["id"] = id?.DeepClone(),
                    ["error"] = new JsonObject
                    {
                        ["code"] = -32601,
                        ["message"] = $"Metodo no encontrado: {method}"
                    }
                };
                break;
        }

        await Console.Out.WriteLineAsync(response.ToJsonString());
        await Console.Out.FlushAsync();
    }
    catch (Exception ex)
    {
        await Console.Error.WriteLineAsync($"❌ Error en el servidor: {ex.Message}");
        await Console.Error.WriteLineAsync(ex.StackTrace ?? "");
    }
}
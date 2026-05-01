using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.IO;
using System.Collections.Generic;

namespace SecurityMCP.Server.Infrastructure.Diagnostics;

public class ToolDiagnosticService
{
    public static async Task<ToolDiagnosticResult> CheckToolAsync(string toolName, string testCommand = "--version")
    {
        var result = new ToolDiagnosticResult { ToolName = toolName };
        var startTime = DateTime.UtcNow;

        try
        {
            // Intentar crear proceso para el tool
            var startInfo = new ProcessStartInfo
            {
                FileName = toolName,
                Arguments = testCommand,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null)
            {
                result.IsAvailable = false;
                result.ErrorMessage = $"No se pudo iniciar el proceso para {toolName}";
                result.DiagnosticTime = DateTime.UtcNow - startTime;
                return result;
            }

            // Esperar a que termine con timeout
            using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                process.Kill();
                result.IsAvailable = false;
                result.ErrorMessage = $"El comando timeout después de 5 segundos";
                result.DiagnosticTime = DateTime.UtcNow - startTime;
                return result;
            }
            
            var stdout = await process.StandardOutput.ReadToEndAsync();
            var stderr = await process.StandardError.ReadToEndAsync();

            result.IsAvailable = process.ExitCode == 0 || !string.IsNullOrEmpty(stdout);
            result.ExitCode = process.ExitCode;
            result.StandardOutput = stdout.Length > 500 ? stdout.Substring(0, 500) : stdout;
            result.StandardError = stderr.Length > 500 ? stderr.Substring(0, 500) : stderr;
            result.DiagnosticTime = DateTime.UtcNow - startTime;
        }
        catch (Exception ex)
        {
            result.IsAvailable = false;
            result.ErrorMessage = $"Excepción: {ex.GetType().Name} - {ex.Message}";
            result.DiagnosticTime = DateTime.UtcNow - startTime;
        }

        return result;
    }

    public static async Task<string> GenerateDiagnosticReport(string[] toolNames)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("╔════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║         REPORTE DE DIAGNÓSTICO DE HERRAMIENTAS                  ║");
        sb.AppendLine("╚════════════════════════════════════════════════════════════════╝");
        sb.AppendLine();
        sb.AppendLine($"Fecha: {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"Sistema Operativo: {System.Runtime.InteropServices.RuntimeInformation.OSDescription}");
        sb.AppendLine();

        var toolConfigs = new Dictionary<string, (string command, string alternativeTest)>
        {
            { "semgrep", ("--version", "scan --help") },
            { "dependency-check", ("--version", "--help") },
            { "docker", ("--version", "ps") },
            { "java", ("-version", "-h") }
        };

        foreach (var toolName in toolNames)
        {
            sb.AppendLine($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            
            var testCommand = toolConfigs.ContainsKey(toolName) 
                ? toolConfigs[toolName].command 
                : "--version";
            
            var toolResult = await CheckToolAsync(toolName, testCommand);
            
            string status = toolResult.IsAvailable ? "✓ DISPONIBLE" : "✗ NO DISPONIBLE";
            string statusIcon = toolResult.IsAvailable ? "🟢" : "🔴";
            
            sb.AppendLine($"{statusIcon} {toolName.ToUpper()}: {status}");
            sb.AppendLine($"   Tiempo de diagnóstico: {toolResult.DiagnosticTime.TotalMilliseconds:F2}ms");
            
            if (!toolResult.IsAvailable)
            {
                sb.AppendLine($"   Error: {toolResult.ErrorMessage}");
                sb.AppendLine();
                sb.AppendLine($"   🔧 Soluciones posibles:");
                sb.AppendLine($"      1. Verificar que {toolName} esté instalado");
                sb.AppendLine($"      2. Verificar que está en el PATH del sistema");
                sb.AppendLine($"      3. Reiniciar la terminal después de instalar");
                
                if (toolName == "docker")
                {
                    sb.AppendLine($"      4. Asegurarse de que Docker Desktop está ejecutándose");
                    sb.AppendLine($"      5. Verificar permisos: 'docker ps' debe funcionar sin sudo");
                }
                if (toolName == "semgrep")
                {
                    sb.AppendLine($"      4. Instalar con: pip install semgrep");
                    sb.AppendLine($"      5. O descargar desde: https://semgrep.dev/docs/getting-started/");
                }
                if (toolName == "dependency-check")
                {
                    sb.AppendLine($"      4. Descargar desde: https://github.com/jeremylong/DependencyCheck_Jenkins");
                    sb.AppendLine($"      5. O instalar vía package manager");
                }
            }
            else
            {
                sb.AppendLine($"   Código de salida: {toolResult.ExitCode}");
                if (!string.IsNullOrEmpty(toolResult.StandardOutput))
                {
                    var firstLine = toolResult.StandardOutput.Split('\n')[0];
                    sb.AppendLine($"   Versión: {firstLine.Substring(0, Math.Min(60, firstLine.Length))}");
                }
                sb.AppendLine($"   ✅ Estado: Lista para usar");
            }
            
            sb.AppendLine();
        }

        sb.AppendLine("╔════════════════════════════════════════════════════════════════╗");
        sb.AppendLine("║ RECOMENDACIONES:                                              ║");
        sb.AppendLine("║ - Si alguna herramienta no está disponible, instálala primero   ║");
        sb.AppendLine("║ - Las herramientas requieren estar en el PATH del sistema       ║");
        sb.AppendLine("║ - Docker debe estar ejecutándose para los análisis DAST        ║");
        sb.AppendLine("╚════════════════════════════════════════════════════════════════╝");

        return sb.ToString();
    }
}

public class ToolDiagnosticResult
{
    public required string ToolName { get; set; }
    public bool IsAvailable { get; set; }
    public int? ExitCode { get; set; }
    public string? StandardOutput { get; set; }
    public string? StandardError { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan DiagnosticTime { get; set; }
}

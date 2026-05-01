using System.Diagnostics;
using SecurityMCP.Server.Core.Models;
using SecurityMCP.Server.Core.Ports;

namespace SecurityMCP.Server.Infrastructure.Adapters;

public class SastScanner : ISecurityScanner
{
    public string Type => "SAST";

    public async Task<SecurityReport> ScanAsync(string projectPath)
    {
        // Normalizar la ruta del proyecto
        projectPath = Path.GetFullPath(projectPath);
        var executionLog = new System.Collections.Generic.List<string>();
        var startTime = DateTime.UtcNow;
        
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] INICIO: SAST Scanner");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Ruta del proyecto: {projectPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio existe: {Directory.Exists(projectPath)}");
        
        string proofPath = Path.Combine(projectPath, "proof");
        string fileName = "sast_result.md";
        string fullPath = Path.Combine(proofPath, fileName);

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ProofPath: {proofPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] FullPath: {fullPath}");
        
        if (!Directory.Exists(proofPath))
        {
            Directory.CreateDirectory(proofPath);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio creado: {proofPath}");
        }

        // Verificar archivos en el directorio a escanear
        try
        {
            var files = Directory.GetFiles(projectPath, "*.*", SearchOption.TopDirectoryOnly).Take(10).ToList();
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivos encontrados en proyecto (máx 10): {files.Count}");
            foreach (var file in files)
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}]   - {Path.GetFileName(file)}");
            }
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR al listar archivos: {ex.Message}");
        }
        
        var startInfo = new ProcessStartInfo
        {
            FileName = "semgrep",
            Arguments = $"scan --config=auto \"{projectPath}\" --json",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Comando a ejecutar: {startInfo.FileName} {startInfo.Arguments}");

        string output = "";
        string errorOutput = "";
        int exitCode = -1;
        
        try
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Iniciando proceso Semgrep...");
            using var process = Process.Start(startInfo);
            if (process != null)
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Proceso iniciado. PID: {process.Id}");
                
                var stdOutTask = process.StandardOutput.ReadToEndAsync();
                var stdErrTask = process.StandardError.ReadToEndAsync();
                
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Aguardando salida del proceso...");
                await Task.WhenAll(stdOutTask, stdErrTask, process.WaitForExitAsync());

                output = stdOutTask.Result ?? "";
                errorOutput = stdErrTask.Result ?? "";
                exitCode = process.ExitCode;

                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Proceso finalizado. Exit code: {exitCode}");
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Bytes de stdout: {output.Length}");
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Bytes de stderr: {errorOutput.Length}");
                
                if (!string.IsNullOrEmpty(errorOutput))
                {
                    var errLines = errorOutput.Split('\n').Take(5);
                    foreach (var line in errLines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] STDERR: {line}");
                    }
                }
            }
            else
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR: Process.Start retornó null");
                errorOutput = "No se pudo iniciar el proceso semgrep.";
            }
        }
        catch (Exception ex) 
        { 
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] EXCEPCIÓN: {ex.GetType().Name} - {ex.Message}");
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] StackTrace: {ex.StackTrace}");
            errorOutput = $"Excepción: {ex.GetType().Name} - {ex.Message}";
        }

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Tiempo total: {(DateTime.UtcNow - startTime).TotalSeconds:F2}s");

        // Parsear JSON y generar markdown detallado
        string markdownContent = GenerateDetailedMarkdown(output, errorOutput, projectPath, executionLog);
        
        try
        {
            await File.WriteAllTextAsync(fullPath, markdownContent);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivo escrito: {fullPath}");
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR al escribir archivo: {ex.Message}");
        }

        foreach (var logLine in executionLog)
        {
            await Console.Error.WriteLineAsync(logLine);
        }

        return new SecurityReport(
            ToolName: "Semgrep",
            ScannerType: "SAST",
            MarkdownContent: markdownContent,
            FileName: fileName,
            GeneratedAt: DateTime.UtcNow
        );
    }

    private string GenerateDetailedMarkdown(string jsonOutput, string errorOutput, string projectPath, System.Collections.Generic.List<string> executionLog)
    {
        var sb = new System.Text.StringBuilder();
        
        sb.AppendLine("# REPORTE DE ANALISIS ESTATICO (SAST)");
        sb.AppendLine("---");
        sb.AppendLine($"**Herramienta:** Semgrep");
        sb.AppendLine($"**Fecha:** {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"**Proyecto:** {projectPath}");
        sb.AppendLine();
        
        // Incluir logs de diagnóstico
        sb.AppendLine("## 🔍 Registro de Ejecución (Diagnóstico)");
        sb.AppendLine();
        sb.AppendLine("```");
        foreach (var logLine in executionLog)
        {
            sb.AppendLine(logLine);
        }
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine();
        
        sb.AppendLine("## Resumen Ejecutivo");
        sb.AppendLine();

        if (string.IsNullOrWhiteSpace(jsonOutput))
        {
            sb.AppendLine("⚠️ No se obtuvieron resultados del análisis.");
            sb.AppendLine();
            sb.AppendLine("**Posibles causas:**");
            sb.AppendLine("- Semgrep no está instalado o no está en el PATH");
            sb.AppendLine("- La herramienta se ejecutó pero no encontró vulnerabilidades");
            sb.AppendLine("- Hubo un error durante la ejecución");
            sb.AppendLine();
            
            if (!string.IsNullOrEmpty(errorOutput))
            {
                sb.AppendLine("### Mensajes de Error");
                sb.AppendLine("```");
                sb.AppendLine(errorOutput);
                sb.AppendLine("```");
            }
            return sb.ToString();
        }

        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(jsonOutput);
            var root = doc.RootElement;

            // Extraer resultados
            if (root.TryGetProperty("results", out var results))
            {
                var resultArray = results.EnumerateArray().ToList();
                
                sb.AppendLine($"**Total de vulnerabilidades encontradas:** {resultArray.Count}");
                sb.AppendLine();

                // Agrupar por severidad
                var bySeverity = resultArray.GroupBy(r => 
                    r.TryGetProperty("extra", out var extra) && 
                    extra.TryGetProperty("severity", out var sev) 
                    ? sev.GetString() ?? "UNKNOWN" 
                    : "UNKNOWN");

                foreach (var group in bySeverity.OrderByDescending(g => SeverityOrder(g.Key)))
                {
                    sb.AppendLine($"- **{group.Key.ToUpper()}:** {group.Count()}");
                }

                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
                sb.AppendLine("## Vulnerabilidades Detalladas");
                sb.AppendLine();

                int counter = 1;
                foreach (var result in resultArray)
                {
                    sb.AppendLine($"### {counter}. Vulnerabilidad Detectada");
                    sb.AppendLine();

                    // Severidad
                    if (result.TryGetProperty("extra", out var extra))
                    {
                        if (extra.TryGetProperty("severity", out var severity))
                        {
                            var sev = severity.GetString()?.ToUpper() ?? "UNKNOWN";
                            var icon = sev switch
                            {
                                "ERROR" => "🔴",
                                "WARNING" => "🟡",
                                "INFO" => "🔵",
                                _ => "⚪"
                            };
                            sb.AppendLine($"**Severidad:** {icon} {sev}");
                        }

                        // Mensaje
                        if (extra.TryGetProperty("message", out var message))
                        {
                            sb.AppendLine($"**Descripcion:** {message.GetString()}");
                        }

                        // Metadata adicional
                        if (extra.TryGetProperty("metadata", out var metadata))
                        {
                            if (metadata.TryGetProperty("cwe", out var cwe))
                            {
                                sb.AppendLine($"**CWE:** {string.Join(", ", cwe.EnumerateArray().Select(c => c.GetString()))}");
                            }
                            if (metadata.TryGetProperty("owasp", out var owasp))
                            {
                                sb.AppendLine($"**OWASP:** {string.Join(", ", owasp.EnumerateArray().Select(o => o.GetString()))}");
                            }
                        }
                    }

                    // Ubicacion
                    if (result.TryGetProperty("path", out var path))
                    {
                        sb.AppendLine($"**Archivo:** `{path.GetString()}`");
                    }

                    if (result.TryGetProperty("start", out var start))
                    {
                        if (start.TryGetProperty("line", out var line))
                        {
                            sb.AppendLine($"**Linea:** {line.GetInt32()}");
                        }
                    }

                    // Codigo vulnerable
                    if (result.TryGetProperty("extra", out var extraCode) && 
                        extraCode.TryGetProperty("lines", out var lines))
                    {
                        sb.AppendLine();
                        sb.AppendLine("**Codigo vulnerable:**");
                        sb.AppendLine("```");
                        sb.AppendLine(lines.GetString());
                        sb.AppendLine("```");
                    }

                    // Recomendacion
                    if (result.TryGetProperty("extra", out var extraFix) && 
                        extraFix.TryGetProperty("metadata", out var metadataFix) &&
                        metadataFix.TryGetProperty("fix", out var fix))
                    {
                        sb.AppendLine();
                        sb.AppendLine("**Recomendacion:**");
                        sb.AppendLine(fix.GetString());
                    }

                    sb.AppendLine();
                    sb.AppendLine("---");
                    sb.AppendLine();
                    counter++;
                }
            }
            else
            {
                sb.AppendLine("✅ No se detectaron vulnerabilidades.");
            }
        }
        catch (Exception ex)
        {
            sb.AppendLine($"⚠️ Error al parsear resultados: {ex.Message}");
            sb.AppendLine();
            sb.AppendLine("### Salida raw:");
            sb.AppendLine("```");
            sb.AppendLine(jsonOutput[..Math.Min(2000, jsonOutput.Length)]);
            sb.AppendLine("```");
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine("*Fin del reporte SAST*");

        return sb.ToString();
    }

    private int SeverityOrder(string severity)
    {
        return severity?.ToUpper() switch
        {
            "ERROR" => 3,
            "WARNING" => 2,
            "INFO" => 1,
            _ => 0
        };
    }
}       
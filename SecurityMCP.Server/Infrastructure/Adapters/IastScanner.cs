using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using SecurityMCP.Server.Core.Models;
using SecurityMCP.Server.Core.Ports;

namespace SecurityMCP.Server.Infrastructure.Adapters;

public class IastScanner : ISecurityScanner
{
    public string Type => "IAST";

    public async Task<SecurityReport> ScanAsync(string projectPath)
    {
        projectPath = Path.GetFullPath(projectPath);
        var executionLog = new List<string>();
        var startTime = DateTime.UtcNow;
        
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] INICIO: IAST Scanner");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Ruta del proyecto: {projectPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio existe: {Directory.Exists(projectPath)}");
        
        string proofPath = Path.Combine(projectPath, "proof");
        string fileName = $"iast_result_{DateTime.UtcNow:yyyyMMdd_HHmmss}.md";
        string fullPath = Path.Combine(proofPath, fileName);

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ProofPath: {proofPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] FullPath: {fullPath}");

        if (!Directory.Exists(proofPath))
        {
            Directory.CreateDirectory(proofPath);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio creado: {proofPath}");
        }

        // Verificar archivos en el directorio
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
            Arguments = $"scan --config=\"p/taint\" \"{projectPath}\" --json",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Comando: {startInfo.FileName} {startInfo.Arguments}");

        string output = "";
        string errorOutput = "";
        bool executedSuccessfully = false;
        int exitCode = -1;
                                
        try
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Iniciando proceso Semgrep (Taint Analysis)...");
            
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
                executedSuccessfully = exitCode == 0 || exitCode == 1;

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

        string contenido = GenerateDetailedIastMarkdown(output, errorOutput, projectPath, executedSuccessfully, executionLog);

        try
        {
            await File.WriteAllTextAsync(fullPath, contenido, Encoding.UTF8);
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

        return new SecurityReport("Semgrep Taint Analysis", "IAST", contenido, fileName, DateTime.UtcNow);
    }

    private string GenerateDetailedIastMarkdown(string jsonOutput, string errorOutput, string projectPath, bool executedSuccessfully, List<string> executionLog)
    {
        var sb = new StringBuilder();
        
        sb.AppendLine("# REPORTE DE ANÁLISIS INTERACTIVO (IAST)");
        sb.AppendLine("═══════════════════════════════════════════════════════════════");
        sb.AppendLine();
        sb.AppendLine("**Herramienta:** Semgrep Taint Analysis");
        sb.AppendLine($"**Fecha:** {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"**Proyecto:** {projectPath}");
        sb.AppendLine($"**Estado:** {(executedSuccessfully ? "✓ Completado" : "⚠ Con advertencias")}");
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
        
        sb.AppendLine("## 📊 Descripción del Análisis");
        sb.AppendLine();
        sb.AppendLine("Este escaneo rastrea cómo los datos externos fluyen a través de la aplicación,");
        sb.AppendLine("detectando rutas de datos inseguros (taint flows) que podrían llevar a vulnerabilidades.");
        sb.AppendLine();
        sb.AppendLine("**Vulnerabilidades detectadas:**");
        sb.AppendLine("  • Inyecciones (SQL, XSS, Command Injection)");
        sb.AppendLine("  • Path Traversal");
        sb.AppendLine("  • Expresiones Regulares Inseguras");
        sb.AppendLine("  • Flujos de datos peligrosos no validados");
        sb.AppendLine();
        sb.AppendLine("───────────────────────────────────────────────────────────────");
        sb.AppendLine();

        if (string.IsNullOrWhiteSpace(jsonOutput))
        {
            sb.AppendLine("## ⚠️ Resultado del Análisis");
            sb.AppendLine();
            sb.AppendLine("No se obtuvieron resultados JSON del análisis.");
            sb.AppendLine();
            sb.AppendLine("**Posibles causas:**");
            sb.AppendLine("- Semgrep no está instalado o no está en el PATH del sistema");
            sb.AppendLine("- La herramienta se ejecutó pero no encontró flujos inseguros (resultado vacío)");
            sb.AppendLine("- Hubo un error durante la ejecución del escaneo");
            sb.AppendLine();
            
            if (!string.IsNullOrEmpty(errorOutput))
            {
                sb.AppendLine("### 📋 Salida de Error/Diagnóstico");
                sb.AppendLine();
                sb.AppendLine("```");
                var truncated = errorOutput.Length > 2000 ? errorOutput.Substring(0, 2000) + "\n... (truncado)" : errorOutput;
                sb.AppendLine(truncated);
                sb.AppendLine("```");
                sb.AppendLine();
            }
            
            sb.AppendLine("**Pasos para resolver:**");
            sb.AppendLine("1. Verificar que Semgrep está instalado: `semgrep --version`");
            sb.AppendLine("2. Verificar que está en el PATH: `which semgrep`");
            sb.AppendLine("3. Revisar el registro de diagnóstico arriba para más detalles");
            sb.AppendLine();
            sb.AppendLine("───────────────────────────────────────────────────────────────");
            sb.AppendLine("*Fin del reporte IAST*");
            return sb.ToString();
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonOutput);
            var root = doc.RootElement;

            if (root.TryGetProperty("results", out var results))
            {
                var resultArray = results.EnumerateArray().ToList();
                
                sb.AppendLine("## 📈 Resumen");
                sb.AppendLine();
                sb.AppendLine($"**Total de flujos inseguros detectados:** {resultArray.Count}");
                sb.AppendLine();

                if (resultArray.Count == 0)
                {
                    sb.AppendLine("✓ No se detectaron flujos de datos inseguros.");
                }
                else
                {
                    var bySeverity = resultArray
                        .GroupBy(r => r.TryGetProperty("extra", out var e) && e.TryGetProperty("severity", out var s) 
                            ? s.GetString() ?? "UNKNOWN" 
                            : "UNKNOWN")
                        .ToList();

                    foreach (var group in bySeverity)
                    {
                        sb.AppendLine($"  • {group.Key}: {group.Count()}");
                    }

                    sb.AppendLine();
                    sb.AppendLine("## 🔍 Flujos Detectados");
                    sb.AppendLine();

                    int counter = 1;
                    foreach (var result in resultArray)
                    {
                        sb.AppendLine($"### {counter}. Flujo de Datos Inseguro");
                        sb.AppendLine();

                        if (result.TryGetProperty("extra", out var extra))
                        {
                            if (extra.TryGetProperty("message", out var message))
                            {
                                sb.AppendLine($"**Mensaje:** {message.GetString()}");
                                sb.AppendLine();
                            }

                            if (extra.TryGetProperty("severity", out var severity))
                            {
                                var sevStr = severity.GetString() ?? "UNKNOWN";
                                sb.AppendLine($"**Severidad:** {FormatSeverity(sevStr)}");
                                sb.AppendLine();
                            }
                        }

                        if (result.TryGetProperty("path", out var path))
                        {
                            sb.AppendLine($"**Archivo:** `{path.GetString()}`");
                        }

                        if (result.TryGetProperty("start", out var start))
                        {
                            if (start.TryGetProperty("line", out var line))
                            {
                                sb.AppendLine($"**Línea:** {line.GetInt32()}");
                            }
                            if (start.TryGetProperty("col", out var col))
                            {
                                sb.AppendLine($"**Columna:** {col.GetInt32()}");
                            }
                        }

                        if (result.TryGetProperty("extra", out var extraCode))
                        {
                            if (extraCode.TryGetProperty("lines", out var lines))
                            {
                                sb.AppendLine();
                                sb.AppendLine("**Código Vulnerable:**");
                                sb.AppendLine("```");
                                sb.AppendLine(lines.GetString());
                                sb.AppendLine("```");
                            }
                        }

                        sb.AppendLine();
                        sb.AppendLine("───────────────────────────────────────────────────────────────");
                        sb.AppendLine();
                        counter++;
                    }
                }
            }
            else
            {
                sb.AppendLine("⚠ Formato JSON inesperado.");
                sb.AppendLine();
                sb.AppendLine("```json");
                sb.AppendLine(jsonOutput[..Math.Min(1000, jsonOutput.Length)]);
                sb.AppendLine("```");
            }
        }
        catch (JsonException jex)
        {
            sb.AppendLine("❌ Error al parsear JSON:");
            sb.AppendLine($"**Mensaje:** {jex.Message}");
            sb.AppendLine();
            sb.AppendLine("**Salida recibida:**");
            sb.AppendLine("```");
            sb.AppendLine(jsonOutput[..Math.Min(1000, jsonOutput.Length)]);
            sb.AppendLine("```");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"❌ Error inesperado: {ex.GetType().Name}");
            sb.AppendLine($"**Mensaje:** {ex.Message}");
        }

        sb.AppendLine();
        sb.AppendLine("───────────────────────────────────────────────────────────────");
        sb.AppendLine("*Fin del reporte IAST*");
        return sb.ToString();
    }

    private string FormatSeverity(string severity)
    {
        return severity?.ToUpper() switch
        {
            "CRITICAL" => "🔴 CRÍTICA",
            "HIGH" => "🟠 ALTA",
            "MEDIUM" => "🟡 MEDIA",
            "LOW" => "🟢 BAJA",
            "INFO" => "ℹ️ INFORMATIVO",
            _ => severity ?? "DESCONOCIDA"
        };
    }
}
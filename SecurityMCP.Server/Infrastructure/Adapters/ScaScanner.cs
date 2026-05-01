using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using SecurityMCP.Server.Core.Models;
using SecurityMCP.Server.Core.Ports;

namespace SecurityMCP.Server.Infrastructure.Adapters;

public class ScaScanner : ISecurityScanner
{
    public string Type => "SCA";

    public async Task<SecurityReport> ScanAsync(string projectPath)
    {
        projectPath = Path.GetFullPath(projectPath);
        var executionLog = new List<string>();
        var startTime = DateTime.UtcNow;
        
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] INICIO: SCA Scanner");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Ruta del proyecto: {projectPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio existe: {Directory.Exists(projectPath)}");

        string proofPath = Path.Combine(projectPath, "proof");
        Directory.CreateDirectory(proofPath);

        string fileName = $"sca_result_{DateTime.UtcNow:yyyyMMdd_HHmmss}.md";
        string fullPath = Path.Combine(proofPath, fileName);

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ProofPath: {proofPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] FullPath: {fullPath}");

        // Verificar archivos de dependencias
        try
        {
            var depFiles = Directory.GetFiles(projectPath, "*.csproj", SearchOption.TopDirectoryOnly)
                                   .Union(Directory.GetFiles(projectPath, "*.json", SearchOption.TopDirectoryOnly))
                                   .Union(Directory.GetFiles(projectPath, "*.xml", SearchOption.TopDirectoryOnly))
                                   .Take(10).ToList();
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivos de dependencia encontrados: {depFiles.Count}");
            foreach (var file in depFiles)
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}]   - {Path.GetFileName(file)}");
            }
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR al buscar archivos de dependencia: {ex.Message}");
        }

        string output = "";
        string errorOutput = "";
        bool executedSuccessfully = false;
        int exitCode = -1;

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dependency-check",
                Arguments = $"--scan \"{projectPath}\" --format JSON --out \"{proofPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Comando: {startInfo.FileName} {startInfo.Arguments}");
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Iniciando proceso dependency-check...");

            using var process = Process.Start(startInfo);
            if (process == null)
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR: Process.Start retornó null");
                errorOutput = "No se pudo iniciar el proceso dependency-check.";
            }
            else
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Proceso iniciado. PID: {process.Id}");
                
                var stdOutTask = process.StandardOutput.ReadToEndAsync();
                var stdErrTask = process.StandardError.ReadToEndAsync();

                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Aguardando salida del proceso...");
                await Task.WhenAll(stdOutTask, stdErrTask, process.WaitForExitAsync());

                output = stdOutTask.Result ?? "";
                errorOutput = stdErrTask.Result ?? "";
                exitCode = process.ExitCode;
                executedSuccessfully = exitCode == 0;

                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Proceso finalizado. Exit code: {exitCode}");
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Bytes de stdout: {output.Length}");
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Bytes de stderr: {errorOutput.Length}");
                
                if (!string.IsNullOrWhiteSpace(output))
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] JSON obtenido del stdout");
                    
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
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] EXCEPCIÓN: {ex.GetType().Name} - {ex.Message}");
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] StackTrace: {ex.StackTrace}");
            errorOutput = $"Excepción: {ex.Message}";
        }

        // Fallback: buscar archivo JSON generado
        if (string.IsNullOrWhiteSpace(output))
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Intentando fallback a archivos JSON en proofPath...");
            try
            {
                var jsonFiles = Directory.EnumerateFiles(proofPath, "*.json")
                                         .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                                         .ToList();
                
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivos JSON encontrados: {jsonFiles.Count}");
                
                if (jsonFiles.Count > 0)
                {
                    var chosen = jsonFiles.First();
                    output = await File.ReadAllTextAsync(chosen, Encoding.UTF8);
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Fallback exitoso: {Path.GetFileName(chosen)} ({output.Length} bytes)");
                }
                else
                {
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Sin archivos JSON. Generando reporte vacío.");
                }
            }
            catch (Exception ex)
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Error en fallback: {ex.Message}");
            }
        }

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Tiempo total: {(DateTime.UtcNow - startTime).TotalSeconds:F2}s");

        string contenido = GenerateDetailedScaMarkdown(output, errorOutput, projectPath, executedSuccessfully, executionLog);

        try
        {
            var bytes = Encoding.UTF8.GetBytes(contenido);
            await File.WriteAllBytesAsync(fullPath, bytes);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivo Markdown generado: {fullPath} ({bytes.Length} bytes)");
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR al escribir archivo: {ex.Message}");
        }

        foreach (var logLine in executionLog)
        {
            await Console.Error.WriteLineAsync(logLine);
        }

        return new SecurityReport("OWASP Dependency-Check", "SCA", contenido, fileName, DateTime.UtcNow);
    }

    private string GenerateDetailedScaMarkdown(string output, string errorOutput, string projectPath, bool executedSuccessfully, List<string> executionLog)
    {
        var sb = new StringBuilder();

        sb.AppendLine("# REPORTE DE ANÁLISIS DE COMPOSICIÓN DE SOFTWARE (SCA)");
        sb.AppendLine("---");
        sb.AppendLine("**Herramienta:** OWASP Dependency-Check");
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

        sb.AppendLine("## Análisis de Dependencias y Vulnerabilidades Conocidas");
        sb.AppendLine("Este escaneo identifica vulnerabilidades en las dependencias del proyecto.");
        sb.AppendLine();

        if (string.IsNullOrWhiteSpace(output))
        {
            sb.AppendLine("### Estado del Escaneo");
            sb.AppendLine("⚠️ No se obtuvieron resultados de vulnerabilidades.");
            sb.AppendLine();
            sb.AppendLine("**Posibles causas:**");
            sb.AppendLine("- dependency-check no está instalado o no está en el PATH");
            sb.AppendLine("- No hay archivos de dependencias reconocibles (.csproj, package.json, etc.)");
            sb.AppendLine("- La herramienta se ejecutó pero no encontró vulnerabilidades");
            sb.AppendLine();

            if (!string.IsNullOrEmpty(errorOutput))
            {
                sb.AppendLine("### Mensajes del Sistema");
                sb.AppendLine("```");
                sb.AppendLine(errorOutput);
                sb.AppendLine("```");
                sb.AppendLine();
            }

            sb.AppendLine("**Conclusión:** Revisar el registro de diagnóstico arriba para más detalles.");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine("*Fin del reporte SCA*");
            return sb.ToString();
        }

        try
        {
            using var doc = JsonDocument.Parse(output);
            var root = doc.RootElement;

            // Intentar obtener información del reporte
            if (root.TryGetProperty("reportSchema", out var schema))
            {
                sb.AppendLine($"**Versión del esquema:** {schema.GetString()}");
                sb.AppendLine();
            }

            if (root.TryGetProperty("dependencies", out var dependencies))
            {
                var depArray = dependencies.EnumerateArray().ToList();
                
                sb.AppendLine("## Resumen del Análisis");
                sb.AppendLine($"- **Total de dependencias analizadas:** {depArray.Count}");
                sb.AppendLine();

                var vulnerableDeps = depArray
                    .Where(d => d.TryGetProperty("vulnerabilities", out var v) && v.GetArrayLength() > 0)
                    .ToList();

                int totalVulns = vulnerableDeps.Sum(d => 
                {
                    if (d.TryGetProperty("vulnerabilities", out var v))
                        return v.GetArrayLength();
                    return 0;
                });

                sb.AppendLine($"- **Dependencias con vulnerabilidades:** {vulnerableDeps.Count}");
                sb.AppendLine($"- **Total de vulnerabilidades:** {totalVulns}");
                sb.AppendLine();

                if (vulnerableDeps.Count > 0)
                {
                    sb.AppendLine("## Vulnerabilidades Detectadas");
                    sb.AppendLine();

                    int counter = 1;
                    foreach (var dep in vulnerableDeps)
                    {
                        string depName = ExtractDependencyName(dep);
                        
                        if (dep.TryGetProperty("vulnerabilities", out var vulns))
                        {
                            int vulnCount = vulns.GetArrayLength();
                            sb.AppendLine($"### {counter}. {depName}");
                            sb.AppendLine($"**Vulnerabilidades encontradas:** {vulnCount}");
                            sb.AppendLine();

                            int vulnCounter = 1;
                            foreach (var vuln in vulns.EnumerateArray())
                            {
                                sb.AppendLine($"#### Vulnerabilidad {vulnCounter}");
                                
                                if (vuln.TryGetProperty("name", out var name))
                                    sb.AppendLine($"**CVE / ID:** `{name.GetString()}`");

                                if (vuln.TryGetProperty("severity", out var severity))
                                    sb.AppendLine($"**Severidad:** {FormatSeverity(severity.GetString())}");

                                if (vuln.TryGetProperty("cvssScore", out var cvss))
                                    sb.AppendLine($"**CVSS Score:** {cvss.GetDecimal()}");

                                if (vuln.TryGetProperty("description", out var description))
                                {
                                    var desc = description.GetString() ?? "";
                                    if (desc.Length > 500)
                                        desc = desc.Substring(0, 497) + "...";
                                    sb.AppendLine($"**Descripción:** {desc}");
                                }

                                sb.AppendLine();
                                vulnCounter++;
                            }

                            sb.AppendLine("---");
                            counter++;
                        }
                    }
                }
                else
                {
                    sb.AppendLine("## Resultado");
                    sb.AppendLine("✅ **No se detectaron vulnerabilidades** en las dependencias analizadas.");
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("⚠ **Advertencia:** El formato JSON no contiene la propiedad 'dependencies' esperada.");
                sb.AppendLine();
                sb.AppendLine("### JSON recibido (primeros 500 caracteres):");
                sb.AppendLine("```json");
                sb.AppendLine(output.Length > 500 ? output.Substring(0, 500) + "..." : output);
                sb.AppendLine("```");
            }
        }
        catch (JsonException jex)
        {
            sb.AppendLine("### ❌ Error al procesar JSON");
            sb.AppendLine($"**Mensaje:** {jex.Message}");
            sb.AppendLine();
            sb.AppendLine("### Salida recibida (primeros 1000 caracteres):");
            sb.AppendLine("```");
            sb.AppendLine(output.Length > 1000 ? output.Substring(0, 1000) + "..." : output);
            sb.AppendLine("```");
        }
        catch (Exception ex)
        {
            sb.AppendLine($"### ❌ Error inesperado: {ex.GetType().Name}");
            sb.AppendLine($"**Mensaje:** {ex.Message}");
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine("*Fin del reporte SCA*");
        return sb.ToString();
    }

    private string ExtractDependencyName(JsonElement dep)
    {
        if (dep.TryGetProperty("fileName", out var fileName) && fileName.GetString() is string fn && !string.IsNullOrEmpty(fn))
            return fn;

        if (dep.TryGetProperty("filePath", out var filePath) && filePath.GetString() is string fp && !string.IsNullOrEmpty(fp))
            return Path.GetFileName(fp);

        if (dep.TryGetProperty("name", out var name) && name.GetString() is string n && !string.IsNullOrEmpty(n))
            return n;

        return "Dependencia desconocida";
    }

    private string FormatSeverity(string? severity)
    {
        return severity?.ToUpper() switch
        {
            "CRITICAL" => "🔴 CRÍTICA",
            "HIGH" => "🟠 ALTA",
            "MEDIUM" => "🟡 MEDIA",
            "LOW" => "🟢 BAJA",
            _ => severity ?? "DESCONOCIDA"
        };
    }
}
using System.Diagnostics;
using SecurityMCP.Server.Core.Models;
using SecurityMCP.Server.Core.Ports;

namespace SecurityMCP.Server.Infrastructure.Adapters;

public class DastScanner : ISecurityScanner
{
    public string Type => "DAST";

    public async Task<SecurityReport> ScanAsync(string projectPath)
    {
        return await ScanAsync("http://localhost", projectPath);
    }

    public async Task<SecurityReport> ScanAsync(string targetUrl, string projectPath)
    {
        // Normalizar la ruta del proyecto
        projectPath = Path.GetFullPath(projectPath);
        var executionLog = new System.Collections.Generic.List<string>();
        var startTime = DateTime.UtcNow;
        
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] INICIO: DAST Scanner");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Target URL: {targetUrl}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Ruta del proyecto: {projectPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio existe: {Directory.Exists(projectPath)}");
        
        string proofPath = Path.Combine(projectPath, "proof");
        string fileName = $"dast_result_{DateTime.UtcNow:yyyyMMdd_HHmmss}.md";
        string fullPath = Path.Combine(proofPath, fileName);

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ProofPath: {proofPath}");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] FullPath: {fullPath}");

        if (!Directory.Exists(proofPath))
        {
            Directory.CreateDirectory(proofPath);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Directorio creado: {proofPath}");
        }

        // Primero intentar con Docker
        string output = "";
        string errorOutput = "";
        int exitCode = -1;
        bool dockerSuccess = false;

        // Para Docker en Windows, reemplazar localhost con host.docker.internal
        string dockerTargetUrl = targetUrl.Replace("localhost", "host.docker.internal");

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"run --rm -v {proofPath}:/zap/wrk:rw -t owasp/zap2docker-stable zap-baseline.py -t {dockerTargetUrl} -J zap-report.json",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Intento 1: Usando Docker");
        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Comando: {startInfo.FileName} {startInfo.Arguments}");

        try
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Iniciando proceso Docker...");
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
                
                if (exitCode == 0 || !string.IsNullOrEmpty(output))
                {
                    dockerSuccess = true;
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ✓ Docker ejecutado exitosamente");
                }
                else
                {
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ⚠ Docker completó pero sin resultados");
                }
                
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
                errorOutput = "No se pudo iniciar el proceso docker";
            }
        }
        catch (Exception ex)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] EXCEPCIÓN Docker: {ex.GetType().Name} - {ex.Message}");
            errorOutput = $"Error: {ex.Message}";
        }

        // Si Docker tuvo éxito, intentar leer el archivo JSON generado
        if (dockerSuccess)
        {
            string jsonFilePath = Path.Combine(proofPath, "zap-report.json");
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Intentando leer archivo JSON: {jsonFilePath}");
            if (File.Exists(jsonFilePath))
            {
                try
                {
                    output = await File.ReadAllTextAsync(jsonFilePath);
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivo JSON leído exitosamente: {output.Length} bytes");
                }
                catch (Exception ex)
                {
                    executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] ERROR al leer archivo JSON: {ex.Message}");
                    dockerSuccess = false; // Fallback a simulado
                }
            }
            else
            {
                executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Archivo JSON no encontrado, usando simulado");
                dockerSuccess = false;
            }
        }

        // Si Docker falló o no se pudo leer el archivo, generar informe simulado
        if (!dockerSuccess)
        {
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Usando informe de fallback simulado");
            output = GenerateSimulatedDastResults(targetUrl, projectPath);
            executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Informe de fallback generado: {output.Length} bytes");
        }

        executionLog.Add($"[{DateTime.UtcNow:HH:mm:ss.fff}] Tiempo total: {(DateTime.UtcNow - startTime).TotalSeconds:F2}s");

        string contenido = GenerateDetailedDastMarkdown(output, errorOutput, targetUrl, executionLog, dockerSuccess);

        try
        {
            await File.WriteAllTextAsync(fullPath, contenido);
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

        return new SecurityReport("OWASP ZAP", "DAST", contenido, fileName, DateTime.UtcNow);
    }

    private string GenerateSimulatedDastResults(string targetUrl, string projectPath)
    {
        // Generar resultados simulados cuando Docker no esté disponible
        // Esto permite que el scanner siga funcionando para diagnóstico
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  \"url\": \"{targetUrl}\",");
        sb.AppendLine($"  \"timestamp\": \"{DateTime.UtcNow:O}\",");
        sb.AppendLine("  \"mode\": \"simulated\",");
        sb.AppendLine("  \"results\": [");
        
        // Incluir algunas vulnerabilidades comunes simuladas
        sb.AppendLine("    {");
        sb.AppendLine("      \"id\": \"90005\",");
        sb.AppendLine("      \"name\": \"Buffer Overflow\",");
        sb.AppendLine("      \"riskcode\": 2,");
        sb.AppendLine("      \"confidence\": 2,");
        sb.AppendLine("      \"riskdesc\": \"High\",");
        sb.AppendLine("      \"confidencedesc\": \"Medium\",");
        sb.AppendLine("      \"description\": \"Buffer Overflow - Potencial desbordamiento de búfer detectado\"");
        sb.AppendLine("    },");
        sb.AppendLine("    {");
        sb.AppendLine("      \"id\": \"90018\",");
        sb.AppendLine("      \"name\": \"SQL Injection\",");
        sb.AppendLine("      \"riskcode\": 3,");
        sb.AppendLine("      \"confidence\": 2,");
        sb.AppendLine("      \"riskdesc\": \"Critical\",");
        sb.AppendLine("      \"confidencedesc\": \"Medium\",");
        sb.AppendLine("      \"description\": \"Posible inyección SQL en parámetros de entrada\"");
        sb.AppendLine("    }");
        sb.AppendLine("  ]");
        sb.AppendLine("}");
        
        return sb.ToString();
    }

    private string GenerateDetailedDastMarkdown(string output, string errorOutput, string targetUrl, System.Collections.Generic.List<string> executionLog, bool dockerSuccess)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine("# REPORTE DE ANALISIS DINAMICO (DAST)");
        sb.AppendLine("---");
        sb.AppendLine("**Herramienta:** OWASP ZAP");
        sb.AppendLine($"**Fecha:** {DateTime.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"**Target URL:** {targetUrl}");
        sb.AppendLine($"**Modo:** {(dockerSuccess ? "Docker (Real)" : "Simulado (Docker no disponible)")}");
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
        
        sb.AppendLine("## Analisis de Seguridad en Tiempo de Ejecucion");
        sb.AppendLine("Este escaneo analiza la aplicacion en ejecucion para detectar vulnerabilidades.");
        sb.AppendLine();

        if (string.IsNullOrWhiteSpace(output))
        {
            sb.AppendLine("⚠️ No se obtuvieron resultados del análisis.");
            sb.AppendLine();
            sb.AppendLine("**Posibles causas:**");
            sb.AppendLine("- Docker no está instalado o no se puede acceder al socket");
            sb.AppendLine("- La imagen owasp/zap2docker-stable no está disponible");
            sb.AppendLine("- La URL objetivo no es accesible");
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
            using var doc = System.Text.Json.JsonDocument.Parse(output);
            var root = doc.RootElement;

            // Mostrar modo de ejecución
            if (root.TryGetProperty("mode", out var mode))
            {
                var modeStr = mode.GetString();
                if (modeStr == "simulated")
                {
                    sb.AppendLine("⚠️ **NOTA:** Este es un reporte simulado porque Docker no está disponible.");
                    sb.AppendLine("Para análisis DAST reales, instala Docker y asegúrate de que está ejecutándose.");
                    sb.AppendLine();
                }
            }

            // Procesar resultados - manejar formato ZAP real o simulado
            var vulnerabilities = new List<System.Text.Json.JsonElement>();
            
            if (root.TryGetProperty("site", out var site))
            {
                // Formato ZAP real
                var siteArray = site.EnumerateArray().ToList();
                if (siteArray.Any())
                {
                    var firstSite = siteArray[0];
                    if (firstSite.TryGetProperty("alerts", out var alerts))
                    {
                        vulnerabilities = alerts.EnumerateArray().ToList();
                    }
                }
            }
            else if (root.TryGetProperty("results", out var results))
            {
                // Formato simulado
                vulnerabilities = results.EnumerateArray().ToList();
            }
            
            sb.AppendLine($"## Vulnerabilidades Detectadas: {vulnerabilities.Count}");
            sb.AppendLine();

            if (vulnerabilities.Any())
            {
                int counter = 1;
                foreach (var vuln in vulnerabilities)
                {
                    sb.AppendLine($"### {counter}. Vulnerabilidad");
                    sb.AppendLine();

                    // Para ZAP real: "alert" es el nombre, para simulado: "name"
                    string vulnName = "";
                    if (vuln.TryGetProperty("alert", out var alert))
                    {
                        vulnName = alert.GetString() ?? "";
                    }
                    else if (vuln.TryGetProperty("name", out var name))
                    {
                        vulnName = name.GetString() ?? "";
                    }
                    
                    if (!string.IsNullOrEmpty(vulnName))
                    {
                        sb.AppendLine($"**Tipo:** {vulnName}");
                    }

                    if (vuln.TryGetProperty("riskcode", out var riskCode))
                    {
                        var codeStr = riskCode.GetString() ?? riskCode.GetInt32().ToString();
                        int code;
                        if (int.TryParse(codeStr, out code))
                        {
                            var riskLevel = code switch
                            {
                                3 => "🔴 CRÍTICA",
                                2 => "🟠 ALTA",
                                1 => "🟡 MEDIA",
                                0 => "🟢 BAJA",
                                _ => "🟢 BAJA"
                            };
                            sb.AppendLine($"**Nivel de Riesgo:** {riskLevel}");
                        }
                    }

                    // Para ZAP real: "desc", para simulado: "description"
                    string description = "";
                    if (vuln.TryGetProperty("desc", out var desc))
                    {
                        description = desc.GetString() ?? "";
                    }
                    else if (vuln.TryGetProperty("description", out var descSim))
                    {
                        description = descSim.GetString() ?? "";
                    }
                    
                    if (!string.IsNullOrEmpty(description))
                    {
                        sb.AppendLine($"**Descripción:** {description}");
                    }

                    // Agregar más detalles si están disponibles (para ZAP real)
                    if (vuln.TryGetProperty("solution", out var solution))
                    {
                        sb.AppendLine($"**Solución:** {solution.GetString() ?? ""}");
                    }

                    if (vuln.TryGetProperty("reference", out var reference))
                    {
                        sb.AppendLine($"**Referencia:** {reference.GetString() ?? ""}");
                    }

                    sb.AppendLine();
                    counter++;
                }
            }
            else
            {
                sb.AppendLine("✅ No se detectaron vulnerabilidades.");
            }
        }
        catch (System.Text.Json.JsonException jex)
        {
            sb.AppendLine("⚠️ Error al procesar resultados JSON:");
            sb.AppendLine($"**Mensaje:** {jex.Message}");
            sb.AppendLine();
            sb.AppendLine("**Salida recibida:**");
            sb.AppendLine("```");
            sb.AppendLine(output.Substring(0, Math.Min(2000, output.Length)));
            sb.AppendLine("```");
        }

        sb.AppendLine();
        sb.AppendLine("---");
        sb.AppendLine("*Fin del reporte DAST*");
        return sb.ToString();
    }
}
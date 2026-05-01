using SecurityMCP.Server.Core.Models;
using SecurityMCP.Server.Core.Ports;
using SecurityMCP.Server.Infrastructure.Reporting;
using SecurityMCP.Server.Infrastructure.Diagnostics;
using System.Text;

namespace SecurityMCP.Server.Application;

public class SecurityOrchestrator
{
    private readonly List<ISecurityScanner> _scanners;
    private readonly PdfGenerator _pdfGenerator;

    public SecurityOrchestrator(List<ISecurityScanner> scanners, PdfGenerator pdfGenerator)
    {
        _scanners = scanners;
        _pdfGenerator = pdfGenerator;
    }

    private void EnsureProofDirectory(string projectPath)
    {
        string proofPath = Path.Combine(projectPath, "proof");
        if (!Directory.Exists(proofPath))
        {
            Directory.CreateDirectory(proofPath);
        }
    }

    public async Task<string> RunSastAsync(string path)
    {
        EnsureProofDirectory(path);
        var result = await _scanners.First(s => s.Type == "SAST").ScanAsync(path);

        return FormatDetailedOutput("SAST - Análisis Estático de Código", result);
    }

    public async Task<string> RunScaAsync(string path)
    {
        EnsureProofDirectory(path);
        var result = await _scanners.First(s => s.Type == "SCA").ScanAsync(path);

        return FormatDetailedOutput("SCA - Análisis de Composición de Software", result);
    }

    public async Task<string> RunDastAsync(string targetUrl, string path)
    {
        EnsureProofDirectory(path);
        var result = await _scanners.First(s => s.Type == "DAST").ScanAsync(targetUrl);

        return FormatDetailedOutput("DAST - Análisis Dinámico", result);
    }

    public async Task<string> RunIastAsync(string path)
    {
        EnsureProofDirectory(path);
        var result = await _scanners.First(s => s.Type == "IAST").ScanAsync(path);

        return FormatDetailedOutput("IAST - Análisis Interactivo", result);
    }

    public string ConsolidateReport(string path)
    {
        _pdfGenerator.GenerateFinalPdf(path);

        var sb = new StringBuilder();
        sb.AppendLine("📄 REPORTE PDF CONSOLIDADO");
        sb.AppendLine("═══════════════════════════════════════");
        sb.AppendLine();
        sb.AppendLine("✓ Reporte PDF consolidado generado exitosamente.");
        sb.AppendLine();
        sb.AppendLine($"📍 Ubicación: {Path.Combine(path, "security_report.pdf")}");
        sb.AppendLine();
        sb.AppendLine("El PDF incluye:");
        sb.AppendLine("  • Análisis SAST (Semgrep)");
        sb.AppendLine("  • Análisis SCA (OWASP Dependency-Check)");
        sb.AppendLine("  • Análisis DAST (OWASP ZAP)");
        sb.AppendLine("  • Análisis IAST (Semgrep Taint)");
        sb.AppendLine("  • Resumen ejecutivo");
        sb.AppendLine("  • Recomendaciones");

        return sb.ToString();
    }

    public async Task<string> DiagnosticCheckAsync()
    {
        return await ToolDiagnosticService.GenerateDiagnosticReport(
            new[] { "semgrep", "dependency-check", "docker" });
    }

    private string FormatDetailedOutput(string toolName, SecurityReport report)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"╔═══════════════════════════════════════════════════════════════╗");
        sb.AppendLine($"║  ✓ {toolName,-58}║");
        sb.AppendLine($"╚═══════════════════════════════════════════════════════════════╝");
        sb.AppendLine();

        sb.AppendLine($"📋 Archivo Generado: {report.FileName}");
        sb.AppendLine($"📁 Carpeta: proof/");
        sb.AppendLine($"⏰ Fecha: {report.GeneratedAt:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"🔧 Herramienta: {report.ToolName}");
        sb.AppendLine();

        sb.AppendLine("─────────────────────────────────────────────────────────────────");
        sb.AppendLine("CONTENIDO DEL ANÁLISIS:");
        sb.AppendLine("─────────────────────────────────────────────────────────────────");
        sb.AppendLine();

        sb.AppendLine(report.MarkdownContent);

        sb.AppendLine();
        sb.AppendLine("─────────────────────────────────────────────────────────────────");
        sb.AppendLine($"✓ Análisis completado exitosamente.");

        return sb.ToString();
    }
}
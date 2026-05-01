namespace SecurityMCP.Server.Core.Models;

public record SecurityReport(
    string ToolName,
    string ScannerType,
    string MarkdownContent,
    string FileName, // Nuevo: para saber cómo se llama el archivo en la carpeta proof
    DateTime GeneratedAt
);
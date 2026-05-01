using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SecurityMCP.Server.Core.Models;

namespace SecurityMCP.Server.Infrastructure.Reporting;

public class PdfGenerator
{
    public void GenerateFinalPdf(string projectPath)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        string proofPath = Path.Combine(projectPath, "proof");
        string outputPath = Path.Combine(projectPath, "Reporte_Final_Seguridad.pdf");

        if (!Directory.Exists(proofPath))
            throw new DirectoryNotFoundException("No se encontró la carpeta 'proof'. Ejecuta los escaneos primero.");

        // Obtener todos los archivos Markdown generados
        var mdFiles = Directory.GetFiles(proofPath, "*.md");

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(50);
                page.Header().Text("Informe Consolidado de Ciberseguridad").FontSize(22).SemiBold().FontColor(Colors.Blue.Medium);

                page.Content().Column(col =>
                {
                    col.Item().PaddingVertical(10).Text($"Fecha de generación: {DateTime.Now:dd/MM/yyyy HH:mm}");

                    foreach (var file in mdFiles)
                    {
                        string content = File.ReadAllText(file);
                        col.Item().PaddingTop(15).LineHorizontal(1);
                        col.Item().PaddingVertical(10).Text(content).FontSize(11);
                    }
                });

                page.Footer().AlignCenter().Text(x => {
                    x.Span("Página ");
                    x.CurrentPageNumber();
                });
            });
        }).GeneratePdf(outputPath);
    }
}
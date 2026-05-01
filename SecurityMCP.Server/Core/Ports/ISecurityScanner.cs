using SecurityMCP.Server.Core.Models;

namespace SecurityMCP.Server.Core.Ports;

public interface ISecurityScanner
{
    string Type { get; }
    Task<SecurityReport> ScanAsync(string projectPath);
}
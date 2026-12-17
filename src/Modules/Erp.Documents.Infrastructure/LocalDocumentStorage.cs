using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Erp.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Erp.Infrastructure.Services;

public sealed class LocalDocumentStorage : IDocumentStorage
{
    private readonly string _root;
    public LocalDocumentStorage(IConfiguration configuration)
    {
        _root = configuration["Storage:LocalPath"] ?? Path.Combine(Path.GetTempPath(), "erpnet-documents");
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Guid tenantId, string category, string fileName, byte[] content, CancellationToken ct = default)
    {
        var safeCategory = Regex.Replace(string.IsNullOrWhiteSpace(category) ? "General" : category, "[^A-Za-z0-9_-]", "_");
        var safeName = Path.GetFileName(fileName);
        var relative = Path.Combine(tenantId.ToString("D"), safeCategory, $"{Guid.NewGuid():N}_{safeName}");
        var full = Path.Combine(_root, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, content, ct);
        return relative.Replace('\\', '/');
    }

    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken ct = default)
    {
        if (storageKey.Contains("..", StringComparison.Ordinal)) throw new ErpException(400, ErrorCodes.ValidationFailed, "Invalid storage key.");
        var full = Path.Combine(_root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(full)) throw new ErpException(404, ErrorCodes.NotFound, "Stored file not found.");
        return await File.ReadAllBytesAsync(full, ct);
    }

    public Task<bool> DeleteAsync(string storageKey, CancellationToken ct = default)
    {
        if (storageKey.Contains("..", StringComparison.Ordinal)) return Task.FromResult(false);
        var full = Path.Combine(_root, storageKey.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(full)) { File.Delete(full); return Task.FromResult(true); }
        return Task.FromResult(false);
    }
}

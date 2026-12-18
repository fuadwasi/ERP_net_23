using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Erp.Application;
using Erp.Domain.Entities;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Services;

public sealed class LocalizationXmlStore : ILocalizationXmlStore
{
    private readonly string _directory;
    private readonly object _gate = new();

    public LocalizationXmlStore(IConfiguration configuration)
    {
        var configured = configuration["Localization:XmlDirectory"] ?? configuration["Storage:LocalizationXmlDirectory"];
        _directory = !string.IsNullOrWhiteSpace(configured)
            ? configured!
            : Path.Combine(AppContext.BaseDirectory, "App_Data", "Localization");
    }

    public Task UpsertAsync(string locale, string module, string key, string text, Guid? tenantId, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(_directory);
            var path = Path.Combine(_directory, $"{locale}.xml");
            XDocument doc;
            if (File.Exists(path))
            {
                try { doc = XDocument.Load(path); } catch { doc = NewDocument(); }
            }
            else doc = NewDocument();
            var root = doc.Root ?? new XElement("resources");
            var entryKey = tenantId.HasValue ? $"{tenantId.Value:D}:{module}:{key}" : $"{module}:{key}";
            var element = root.Elements("string").FirstOrDefault(e => (string?)e.Attribute("key") == entryKey && (string?)e.Attribute("module") == module);
            if (element is null)
            {
                element = new XElement("string", new XAttribute("key", entryKey), new XAttribute("module", module));
                if (tenantId.HasValue) element.Add(new XAttribute("tenant", tenantId.Value.ToString("D")));
                root.Add(element);
            }
            element.Value = text ?? string.Empty;
            doc.Save(path);
        }
        return Task.CompletedTask;
    }

    private static XDocument NewDocument() => new(new XDeclaration("1.0", "utf-8", "yes"), new XElement("resources"));
}

public sealed class PlatformMfaCodeService : IPlatformMfaCodeService
{
    private readonly IPlatformMfaCodeRepository _codes;
    private readonly ITokenService _tokens;
    public PlatformMfaCodeService(IPlatformMfaCodeRepository codes, ITokenService tokens) { _codes = codes; _tokens = tokens; }

    public async Task<bool> HasActiveCodesAsync(CancellationToken ct = default) => await _codes.CountActiveAsync(ct) > 0;

    public async Task<bool> VerifyAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;
        var hash = _tokens.Sha256(code.Trim());
        var active = await _codes.ListAsync(ct);
        return active.Any(c => c.IsActive && FixedTimeEquals(c.CodeHash, hash));
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var a = Encoding.UTF8.GetBytes(left);
        var b = Encoding.UTF8.GetBytes(right);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}

public sealed class PlatformLoginPolicy : IPlatformLoginPolicy
{
    private readonly IConfiguration _configuration;
    private readonly IConfigurationRepository _configurationRepository;

    public PlatformLoginPolicy(IConfiguration configuration, IConfigurationRepository configurationRepository)
    { _configuration = configuration; _configurationRepository = configurationRepository; }

    public async Task<int> GetRememberMeDaysAsync(CancellationToken ct = default)
    {
        try
        {
            var values = await _configurationRepository.ListValuesAsync(null, "Auth:RememberMeDays", DateTime.MaxValue, ct);
            var platform = values.Where(v => string.Equals(v.Scope, "Platform", StringComparison.OrdinalIgnoreCase)).OrderByDescending(v => v.Version).FirstOrDefault();
            if (platform is not null && int.TryParse(platform.Value, out var parsed) && parsed > 0) return Math.Clamp(parsed, 1, 3650);
        }
        catch { }
        var fallback = _configuration.GetValue("Auth:RememberMeDays", 30);
        return Math.Clamp(fallback, 1, 3650);
    }
}

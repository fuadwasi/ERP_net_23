using System.Reflection;
using Erp.Application;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Persistence;

/// <summary>
/// Module-owned EF Core model configuration contract. Capability
/// infrastructure modules contribute their entity-specific indexes, keys and
/// concurrency tokens without Erp.Infrastructure referencing module
/// infrastructure projects directly.
/// </summary>
public interface IErpModelConfiguration
{
    void Configure(ModelBuilder modelBuilder, ITenantContext tenantContext);
}

/// <summary>
/// Design-time discovery helper used by ErpDbContextFactory. Runtime hosts use
/// DI registration from each capability infrastructure module instead.
/// </summary>
public static class ErpModelConfigurationDiscovery
{
    public static IReadOnlyList<IErpModelConfiguration> Discover()
    {
        var assemblies = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;
            if (name is not null && name.StartsWith("Erp.", StringComparison.OrdinalIgnoreCase))
                assemblies[name] = assembly;
        }
        try
        {
            if (Directory.Exists(AppContext.BaseDirectory))
            {
                foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory, "Erp.*.Infrastructure.dll"))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (assemblies.ContainsKey(name)) continue;
                    assemblies[name] = Assembly.LoadFrom(file);
                }
            }
        }
        catch
        {
            // Discovery is best-effort for design-time tooling; runtime uses DI.
        }
        try
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Erp.slnx"))) dir = dir.Parent;
            if (dir is not null)
            {
                foreach (var file in Directory.EnumerateFiles(dir.FullName, "Erp.*.Infrastructure.dll", SearchOption.AllDirectories)
                             .Where(f => f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (assemblies.ContainsKey(name)) continue;
                    try { assemblies[name] = Assembly.LoadFrom(file); } catch { }
                }
            }
        }
        catch
        {
            // Repo-relative discovery is only a design-time fallback.
        }

        var result = new List<IErpModelConfiguration>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var assembly in assemblies.Values)
        {
            Type[] types;
            try { types = assembly.GetTypes(); }
            catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray(); }
            foreach (var type in types)
            {
                if (type.IsAbstract || !typeof(IErpModelConfiguration).IsAssignableFrom(type)) continue;
                if (type.GetConstructor(Type.EmptyTypes) is null) continue;
                if (!seen.Add(type.FullName ?? type.Name)) continue;
                if (Activator.CreateInstance(type) is IErpModelConfiguration configuration)
                    result.Add(configuration);
            }
        }
        return result;
    }
}

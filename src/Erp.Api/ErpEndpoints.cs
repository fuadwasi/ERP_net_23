namespace Erp.Api;

public static class ErpEndpoints
{
    public static void MapAll(WebApplication app)
    {
        EndpointsCore.MapCore(app);
        EndpointsOrgAuthConfig.MapOrgAuthConfig(app);
        EndpointsOps.MapOps(app);
        EndpointsCrm.MapCrm(app);
        EndpointsAbp.MapAbp(app);
        EndpointsOpenIddict.MapOpenIddict(app);
        EndpointsPlatformAdmin.MapPlatformAdmin(app);
    }
}

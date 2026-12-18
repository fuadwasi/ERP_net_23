using System.Text;
using System.Threading.RateLimiting;
using Erp.Api;
using Erp.Application;
using Erp.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Volo.Abp.Autofac;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();
builder.Host.UseAutofac();

builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<ApiMetrics>();
builder.Services.AddOpenApi();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    var origins = ApiCorsConfig.AllowedOrigins(builder.Configuration);
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
}));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = "ERP_net_23",
        ValidateAudience = true,
        ValidAudience = "ERP_net_23",
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = JwtKeyProvider.GetKey(builder.Configuration),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1),
        NameClaimType = "sub",
        RoleClaimType = "role"
    };
});
builder.Services.AddAuthorization();
builder.Services.AddErpOpenIddictServer(builder.Configuration);
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
var permitLimit = Math.Max(1, builder.Configuration.GetValue("RateLimit:PermitLimit", 10000));
var windowSeconds = Math.Max(1, builder.Configuration.GetValue("RateLimit:WindowSeconds", 60));
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var key = context.User.Identity?.IsAuthenticated == true ? (context.User.FindFirst("sub")?.Value ?? "auth") : (context.Connection.RemoteIpAddress?.ToString() ?? "anon");
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
        });
    });
    options.OnRejected = async (ctx, token) =>
    {
        ctx.HttpContext.Response.StatusCode = 429;
        ctx.HttpContext.Response.Headers["Retry-After"] = windowSeconds.ToString();
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("{\"code\":\"RATE_LIMIT_EXCEEDED\",\"message\":\"Too many requests.\",\"details\":null,\"correlationId\":\"" + (ctx.HttpContext.Items["CorrelationId"] ?? "") + "\"}", token);
    };
});

await builder.AddApplicationAsync<ErpApiModule>();
var app = builder.Build();
await app.InitializeApplicationAsync();
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseMiddleware<RequestObservabilityMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseRateLimiter();
app.UseMiddleware<OAuthRequestNormalizationMiddleware>();
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseMiddleware<EntitlementGateMiddleware>();
app.UseAuthorization();
app.UseMiddleware<QueryPagingMiddleware>();
app.MapOpenApi();
ErpEndpoints.MapAll(app);

await app.Services.InitializeErpDatabaseAsync();

app.Run();

public partial class Program { }

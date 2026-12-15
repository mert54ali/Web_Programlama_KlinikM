using KlinikM.Data;
using KlinikM.Infrastructure;
using KlinikM.Mcp;
using KlinikM.Models;
using KlinikM.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// SQLite veritabanı bağlantısı ve EF Core yapılandırması
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi appsettings.json içinde bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// ASP.NET Core Identity ve Rol yapılandırması (özel AccountController ile)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Şifre politikası ("sau" başlangıç şifresini kabul edecek şekilde)
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireLowercase = true;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Kimlik doğrulama çerezi ve yönlendirme yolları (/api isteklerinde 302 yerine 401/403 döner)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Ortak iş mantığı servis katmanı (MVC, REST API ve MCP tarafından ortak kullanılır)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IClinicService, ClinicService>();
builder.Services.AddScoped<IVeterinarianService, KlinikM.Services.VeterinarianService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccineService, VaccineService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();

// MCP (Model Context Protocol) API anahtarı kimlik doğrulaması ve yetkilendirme politikası
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpApiKeyAuthenticationHandler>(
        McpApiKeyAuthenticationHandler.SchemeName,
        _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpApiKeyAuthenticationHandler.PolicyName, policy =>
    {
        policy.AddAuthenticationSchemes(McpApiKeyAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });

// Resmi ModelContextProtocol.AspNetCore MCP sunucusu (HTTP transport + assembly içi araçlar)
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleNumberModelBinderProvider());
});

// Geliştirme ortamı için OpenAPI / Swagger dokümantasyonu (/swagger — yalnızca /api/* uçları)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Klinik M REST API",
        Version = "v1",
        Description = "Klinik M Veteriner Kliniği hizmet, veteriner, randevu, aşı takvimi ve raporlama REST API uçları."
    });

    options.DocInclusionPredicate((_, apiDesc) =>
        apiDesc.RelativePath is not null &&
        apiDesc.RelativePath.StartsWith("api/", StringComparison.OrdinalIgnoreCase));
});

var app = builder.Build();

// Uygulama başlarken migration'ları uygula ve başlangıç verilerini (seed) yükle
if (!EF.IsDesignTime)
{
    await DbInitializer.InitializeAsync(app.Services);
}

// HTTP istek hattı (middleware pipeline)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Klinik M REST API v1");
        options.RoutePrefix = "swagger";
    });
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Yetkilendirme korumalı MCP uç noktası (/mcp — yalnızca McpPolicy / McpApiKey ile erişilebilir)
app.MapMcp("/mcp").RequireAuthorization(McpApiKeyAuthenticationHandler.PolicyName);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

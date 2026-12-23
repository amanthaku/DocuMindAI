using DocuMindAI.Data;
using DocuMindAI.Jobs;
using DocuMindAI.Models;
using DocuMindAI.Services;
using DocuMindAI.Services.Interfaces;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var configuration = builder.Configuration;

// Logging
builder.Host.UseSerilog((context, logger) =>
{
    logger.ReadFrom.Configuration(context.Configuration)
          .WriteTo.Console()
          .WriteTo.File(
              "Logs/documind-.log",
              rollingInterval: RollingInterval.Day);
});

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(
        configuration.GetConnectionString("DefaultConnection"));
});

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();

// Gemini
builder.Services.AddHttpClient<IGeminiService, GeminiService>(
    client =>
    {
        client.Timeout = TimeSpan.FromMinutes(3);
    });

// Local persistent vector store
builder.Services.AddSingleton<IVectorService, LocalVectorService>();

// Application services
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<RagService>();
builder.Services.AddSingleton<DocumentChunker>();

// Hangfire
builder.Services.AddHangfire(config =>
{
    config.UseSimpleAssemblyNameTypeSerializer()
          .UseRecommendedSerializerSettings()
          .UseSqlServerStorage(
              configuration.GetConnectionString("HangfireConnection"),
              new SqlServerStorageOptions
              {
                  CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                  SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                  QueuePollInterval = TimeSpan.FromSeconds(15),
                  UseRecommendedIsolationLevel = true
              });
});

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 2;
});

// Upload limits
builder.Services.Configure<Microsoft.AspNetCore.Http.Features
    .FormOptions>(options =>
    {
        options.MultipartBodyLengthLimit = 21 * 1024 * 1024;
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Initialize the local vector store
using (var scope = app.Services.CreateScope())
{
    var vectorService = scope.ServiceProvider
        .GetRequiredService<IVectorService>();

    await vectorService.InitializeAsync();
}

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[]
    {
        new DocuMindHangfireAuthorizationFilter()
    }
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
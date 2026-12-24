using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LetovoSchedule.Authorization;
using LetovoSchedule.Components;
using LetovoSchedule.Components.Account;
using LetovoSchedule.Data;
using LetovoSchedule.Endpoints;
using LetovoSchedule.Services;

var builder = WebApplication.CreateBuilder(args);

// Разрешаем приложению слушать все интерфейсы, чтобы сайт был доступен
// с удалённых компьютеров (адрес и порт можно переопределить через ASPNETCORE_URLS / --urls).
if (string.IsNullOrEmpty(builder.Configuration["urls"]))
{
    builder.WebHost.UseUrls("http://0.0.0.0:5102");
}

// Учитываем заголовки X-Forwarded-* от обратного прокси (IIS/Nginx/др.),
// чтобы редиректы и ссылки формировались с адресом, по которому открыт сайт,
// а не с localhost.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("0.0.0.0/0"));
    options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse("::/0"));
    options.AllowedHosts.Clear();
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(DbSeeder.AdminRole));
    options.AddPolicy(Policies.OwnerOrAdmin, policy =>
        policy.AddRequirements(new OwnerOrAdminRequirement()));
    options.AddPolicy(Policies.OwnerOnly, policy =>
        policy.AddRequirements(new OwnerOnlyRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, OwnerOrAdminHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, OwnerOnlyHandler>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
        options.User.RequireUniqueEmail = true;
        // Защита от перебора пароля: 5 неудачных попыток блокируют вход на 5 минут.
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<RussianIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

// Сервисы бизнес-логики (подключаются через DI).
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddSingleton<IMarkdownRenderer, MarkdownRenderer>();

var app = builder.Build();

// Применяем миграции и создаём начальные данные.
await DbSeeder.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
// UseForwardedHeaders должен выполняться до аутентификации, иначе редирект
// на страницу входа строится по исходному Host (localhost).
app.UseForwardedHeaders();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Minimal API поверх сервисов.
app.MapScheduleApi();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

app.Run();

/// <summary>Точка входа для интеграционных тестов (WebApplicationFactory).</summary>
public partial class Program;

using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// 1) Kültür: Türkçe tarih/gün adları, ama ondalık ayıracı nokta.
//    (Formlardaki "4.5" gibi kilo/ücret değerleri hem istemci hem sunucu tarafında aynı okunsun diye)
// ---------------------------------------------------------------
var kultur = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = " ";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
kultur.NumberFormat.CurrencyGroupSeparator = " ";
CultureInfo.DefaultThreadCurrentCulture = kultur;
CultureInfo.DefaultThreadCurrentUICulture = kultur;

// ---------------------------------------------------------------
// 2) Veritabanı (EF Core + SQLite, Code First)
// ---------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan")));

// ---------------------------------------------------------------
// 3) Identity (üyelik, şifre, roller)
// ---------------------------------------------------------------
builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredUniqueChars = 1;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);

    // API ve MCP isteklerinde login sayfasına yönlendirmek yerine 401/403 döndür
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ApiIstegiMi(ctx.Request)) { ctx.Response.StatusCode = 401; return Task.CompletedTask; }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ApiIstegiMi(ctx.Request)) { ctx.Response.StatusCode = 403; return Task.CompletedTask; }
        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// MCP / API için ikinci kimlik doğrulama şeması: "Authorization: Bearer <kişisel anahtar>"
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenAuthHandler>(McpTokenAuthHandler.SemaAdi, null);

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("McpPolitikasi", p => p
        .AddAuthenticationSchemes(McpTokenAuthHandler.SemaAdi)
        .RequireAuthenticatedUser());
});

// ---------------------------------------------------------------
// 4) Servis katmanı — İş kuralları TEK YERDE. MVC, REST API ve MCP aynı servisleri kullanır.
// ---------------------------------------------------------------
builder.Services.AddScoped<IErisimService, ErisimService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRaporService, RaporService>();

// ---------------------------------------------------------------
// 5) MVC + API
// ---------------------------------------------------------------
builder.Services.AddControllersWithViews(o =>
{
    // Nullable açıkken navigation property'lerin "zorunlu" sayılmasını engeller;
    // zorunlu alanları [Required] ile kendimiz belirtiyoruz.
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// ---------------------------------------------------------------
// 6) MCP sunucusu (Model Context Protocol) — Streamable HTTP
// ---------------------------------------------------------------
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<VetKlinikAraclari>();

var app = builder.Build();

// Migration + başlangıç verileri
using (var scope = app.Services.CreateScope())
{
    await SeedData.BaslatAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404/403 gibi durumlarda kullanıcı dostu sayfa (API ve MCP istekleri hariç; onlar JSON/durum kodu alır)
app.UseWhen(ctx => !ApiIstegiMi(ctx.Request),
    a => a.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// MCP ucu: /mcp — sadece geçerli kişisel anahtarla erişilebilir
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static bool ApiIstegiMi(HttpRequest r) =>
    r.Path.StartsWithSegments("/api") || r.Path.StartsWithSegments("/mcp");

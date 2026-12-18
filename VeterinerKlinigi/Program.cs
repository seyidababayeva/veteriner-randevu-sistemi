using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Servisler;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;



var uygulamaKulturu = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = uygulamaKulturu;
CultureInfo.DefaultThreadCurrentUICulture = uygulamaKulturu;
var builder = WebApplication.CreateBuilder(args);

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// Veritabanı bağlantısı icin
builder.Services.AddDbContext<VeterinerDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

//  kullanıcı ve rol yönetimi
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // Aynı e-postayla iki hesap açılamasın.
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<VeterinerDbContext>()
.AddDefaultTokenProviders();


builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.Events.OnRedirectToLogin = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api"))
        {
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api"))
        {
            baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
});


builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<HayvanServisi>();
builder.Services.AddScoped<IstatistikServisi>();
builder.Services.AddSingleton<McpAnahtarServisi>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews();


builder.Services.AddMcpServer()
    .WithHttpTransport(secenekler => secenekler.Stateless = true)
    .WithToolsFromAssembly();

var app = builder.Build();

using (var kapsam = app.Services.CreateScope())
{
    await VeriBaslatici.BaslatAsync(kapsam.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();


app.Use(async (baglam, sonraki) =>
{
    if (baglam.Request.Path.StartsWithSegments("/mcp"))
    {
        var anahtarServisi = baglam.RequestServices.GetRequiredService<McpAnahtarServisi>();
        string gelenBaslik = baglam.Request.Headers.Authorization.ToString();
        string gelenAnahtar = gelenBaslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? gelenBaslik.Substring("Bearer ".Length).Trim()
            : "";

        string? kullaniciId = anahtarServisi.KullaniciIdCoz(gelenAnahtar);
        Kullanici? mcpKullanicisi = null;

        if (kullaniciId != null)
        {
            var kullaniciYoneticisi = baglam.RequestServices.GetRequiredService<UserManager<Kullanici>>();
            mcpKullanicisi = await kullaniciYoneticisi.FindByIdAsync(kullaniciId);
        }

        if (mcpKullanicisi == null)
        {
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await baglam.Response.WriteAsJsonAsync(new { mesaj = "Geçersiz veya eksik MCP anahtarı." });
            return;
        }

        var girisYoneticisi = baglam.RequestServices.GetRequiredService<SignInManager<Kullanici>>();
        baglam.User = await girisYoneticisi.CreateUserPrincipalAsync(mcpKullanicisi);
    }

    await sonraki();
});

app.MapMcp("/mcp");

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
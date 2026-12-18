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

builder.Services.AddControllersWithViews();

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

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
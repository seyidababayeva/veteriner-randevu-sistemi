using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;


var uygulamaKulturu = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = uygulamaKulturu;
CultureInfo.DefaultThreadCurrentUICulture = uygulamaKulturu;
var builder = WebApplication.CreateBuilder(args);

// PostgreSQL'de DateTime alanlarıyla ilgili hata almamak için kullandim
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
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Roller ve admin hesabını oluştur (zaten varsa dokunmaz).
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
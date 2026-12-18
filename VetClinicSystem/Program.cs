using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;
using VetClinicSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı (SQLite)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity ve parola kuralları
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
    options.Password.RequiredUniqueChars = 1;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Çerez (Cookie) yönlendirme yolları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Ortak iş servisleri (Scoped)
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<VaccinationService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Türkçe kültür + HTML5 number input ondalık ayıracı koruması (".")
var trCulture = (CultureInfo)CultureInfo.GetCultureInfo("tr-TR").Clone();
trCulture.NumberFormat.NumberDecimalSeparator = ".";
trCulture.NumberFormat.NumberGroupSeparator = ",";
trCulture.NumberFormat.CurrencyDecimalSeparator = ".";
trCulture.NumberFormat.CurrencyGroupSeparator = ",";

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trCulture),
    SupportedCultures = new List<CultureInfo> { trCulture },
    SupportedUICultures = new List<CultureInfo> { trCulture }
};
app.UseRequestLocalization(localizationOptions);

// Başlangıçta migration ve örnek verileri uygula
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(services);
}

// HTTP istek hattı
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

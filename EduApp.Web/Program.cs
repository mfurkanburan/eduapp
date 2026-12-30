using EduApp.Web.Data;
using EduApp.Web.Models;
using EduApp.Web.Models.Identity;
using EduApp.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC yapısını ekler.
builder.Services.AddControllersWithViews();

// URL adreslerini küçük harfli yapar.
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// SQLite veri tabanı bağlantısını tanımlar.
string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=eduApp.db";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// Üyelik, parola ve hesap kilitleme kurallarını belirler.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(
    options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Oturum çerezini ve yönlendirme adreslerini ayarlar.
builder.Services.ConfigureApplicationCookie(
    options =>
    {
        options.LoginPath = "/giris";
        options.LogoutPath = "/cikis";
        options.AccessDeniedPath = "/erisim-engellendi";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    }
);

// Servis sınıflarını projeye tanıtır.
builder.Services.AddScoped<FileService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<CourseService>();
builder.Services.AddScoped<CurriculumService>();
builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<ProfileService>();

var app = builder.Build();

// Uygulama başlarken rolleri ve örnek verileri ekler.
using (IServiceScope scope = app.Services.CreateScope())
{
    await IdentitySeed.SeedAsync(scope.ServiceProvider, builder.Configuration);
    await AppDataSeed.SeedAsync(scope.ServiceProvider);
}

// Yayın ortamında hata sayfasını ve HSTS güvenliğini etkinleştirir.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
}

// HTTPS yönlendirmesini ve URL eşleştirmesini etkinleştirir.
app.UseHttpsRedirection();
app.UseRouting();

// Kimlik doğrulama ve yetki kontrolünü etkinleştirir.
app.UseAuthentication();
app.UseAuthorization();

// CSS, JavaScript ve görsel dosyalarını sunar.
app.UseStaticFiles();
app.MapStaticAssets();

// Varsayılan sayfa yönlendirmesini tanımlar.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
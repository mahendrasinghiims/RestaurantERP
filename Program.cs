using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using RestaurantERP.Data;
using RestaurantERP.Services;

var builder = WebApplication.CreateBuilder(args);
var pathBase = builder.Configuration["PathBase"];

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "RestaurantERP.Entry";
    options.Cookie.HttpOnly = true;
    options.Cookie.Path = "/";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromHours(12);
});
builder.Services.AddScoped<EntryDateSession>();
builder.Services.AddSingleton<SqlHelper>();
builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<StoreRepository>();
builder.Services.AddScoped<PayrollCompanyRepository>();
builder.Services.AddScoped<CommonMasterRepository>();
builder.Services.AddScoped<DailyReportRepository>();
builder.Services.AddScoped<DailySalesRepository>();
builder.Services.AddScoped<CashReconciliationRepository>();
builder.Services.AddScoped<AuditLogRepository>();
builder.Services.AddScoped<MenuRepository>();
builder.Services.AddScoped<EodRepository>();
builder.Services.AddScoped<DiscountSummaryRepository>();
builder.Services.AddScoped<SettlementRepository>();
builder.Services.AddScoped<CashManagementRepository>();
builder.Services.AddScoped<VendorRepository>();
builder.Services.AddScoped<InvoiceRepository>();
builder.Services.AddScoped<AttendanceRepository>();
builder.Services.AddScoped<UberRepository>();
builder.Services.AddScoped<SkipRepository>();
builder.Services.AddScoped<DoorDashRepository>();
builder.Services.AddScoped<EntryStartRepository>();
builder.Services.AddScoped<FormReviewRepository>();
builder.Services.AddScoped<EntryGate>();
builder.Services.AddScoped<EntryFormCheck>();
builder.Services.AddScoped<FormReviewWorkflow>();
builder.Services.AddHttpClient<OneDriveUploader>(client =>
{
    client.Timeout = TimeSpan.FromMinutes(10);
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 32 * 1024 * 1024;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Cookie.Name = "RestaurantERP.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.Path = "/";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

if (!string.IsNullOrWhiteSpace(pathBase))
{
    app.UsePathBase(pathBase);
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Index}/{id?}");

app.Run();

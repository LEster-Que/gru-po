using gru_po.Data;
using gru_po.Models;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);

        options.Events.OnValidatePrincipal = async context =>
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserStore>();
            var cookieUser = context.Principal?.ToCurrentUser();
            var cookieEmail = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            var user = cookieUser == null ? null : users.Get(cookieUser.UserId);

            if (user == null || !string.Equals(user.Email, cookieEmail, StringComparison.OrdinalIgnoreCase))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }
            context.ReplacePrincipal(user.ToPrincipal(CookieAuthenticationDefaults.AuthenticationScheme));
        };
    });
builder.Services.AddAuthorization();

builder.Services.Configure<AboutOptions>(builder.Configuration.GetSection("About"));

// Database connection + data stores (MySQL when DefaultConnection is set, in-memory fallback otherwise)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<ClinicDbContext>(options =>
        options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0))));
}
builder.Services.AddSingleton<ClinicDb>();
builder.Services.AddSingleton<UserStore>();
builder.Services.AddSingleton<PatientStore>();
builder.Services.AddSingleton<DoctorStore>();
builder.Services.AddSingleton<AppointmentStore>();
builder.Services.AddSingleton<ConsultationStore>();

// The business rules
builder.Services.AddSingleton<LoginThrottle>();
builder.Services.AddSingleton<AccountService>();
builder.Services.AddSingleton<PatientService>();
builder.Services.AddSingleton<DoctorService>();
builder.Services.AddSingleton<AppointmentService>();
builder.Services.AddSingleton<ConsultationService>();

var app = builder.Build();

SeedData.Load(app.Services);   // sample patients, doctors, appointments and demo accounts

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");   // friendly 404 etc.
app.UseHttpsRedirection();

app.UseRouting();
app.UseAuthentication();   // who are you?
app.UseAuthorization();    // are you allowed?

app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

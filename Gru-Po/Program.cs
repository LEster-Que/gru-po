using gru_po.Models;
using gru_po.Security;
using gru_po.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Controllers + Razor views (the web pages)
builder.Services.AddControllersWithViews(options =>
{
    // Every form POST must carry the hidden anti-forgery token the form tag helper adds
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// Login: the browser keeps a login cookie after you sign in
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);

        // On every request, re-check the account still exists and refresh what it contains.
        // This logs out deleted accounts, and stops an old cookie from matching a different
        // person after the app restarts (nothing is saved, so ids can be reused).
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

// The About / Contact text lives in appsettings.json
builder.Services.Configure<AboutOptions>(builder.Configuration.GetSection("About"));

// In-memory data (no database yet). One shared copy for the whole app.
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

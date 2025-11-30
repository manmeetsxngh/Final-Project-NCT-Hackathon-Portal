using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using NCTPortal;                          // IdentitySeed
using NCTPortal.Data;
using NCTPortal.Models;
using NCTPortal.Models.Options;          // EventSettings, EmailSettings
using NCTPortal.Services.Email;          // DevEmailSender
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---------- Logging ----------
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

// ---------- Database ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.")));

// ---------- Identity ----------
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    // allow immediate login without email confirmation
    options.SignIn.RequireConfirmedAccount = false;

    // password rules appropriate for demo/hackathon
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// ---------- MVC / Razor ----------
builder.Services.AddControllersWithViews();

// ---------- Options ----------
builder.Services.Configure<EventSettings>(builder.Configuration.GetSection("Event"));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));

// ---------- Email sender ----------
// DevEmailSender stops Gmail SMTP crashes
builder.Services.AddTransient<IEmailSender, DevEmailSender>();

var app = builder.Build();

// ---------- Seed roles & demo users ----------
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    await IdentitySeed.RunAsync(sp);
}

// ---------- Middleware ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

/*  ============================================================
    First-sign-in handling + role-based redirects, no scaffolding

    Flow:
    - If an authenticated user navigates to "/" or the Login page:
        1) Load the user and their roles.
        2) If they have no roles (freshly registered),
           - ensure "Student" role exists,
           - assign it,
           - SIGN THEM OUT,
           - redirect to Login (so they log in again with proper role).
        3) Otherwise, route to their role dashboard.
    ============================================================ */
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var isRoot = path == "/";
    var isLogin = path.StartsWithSegments("/Identity/Account/Login");

    if (context.User?.Identity?.IsAuthenticated == true && (isRoot || isLogin))
    {
        using var scopeInner = context.RequestServices.CreateScope();
        var userManager = scopeInner.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scopeInner.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var signInManager = scopeInner.ServiceProvider.GetRequiredService<SignInManager<ApplicationUser>>();

        var user = await userManager.GetUserAsync(context.User);
        if (user != null)
        {
            var roles = await userManager.GetRolesAsync(user);

            // 🚩 Fresh account: no roles yet
            if (roles == null || roles.Count == 0)
            {
                const string studentRole = "Student";

                // Ensure role exists
                if (!await roleManager.RoleExistsAsync(studentRole))
                    await roleManager.CreateAsync(new IdentityRole(studentRole));

                // Assign Student role now so next login has correct routing
                await userManager.AddToRoleAsync(user, studentRole);

                // Immediately sign out and send to Login
                await signInManager.SignOutAsync();

                // Choose where to send them: Login or Home
                context.Response.Redirect("/Identity/Account/Login");
                // or: context.Response.Redirect("/");
                return;
            }

            // ✅ User has a role: send to the right dashboard
            if (roles.Contains("Coordinator"))
            {
                context.Response.Redirect("/Dashboard/Coordinator");
                return;
            }
            if (roles.Contains("Judge"))
            {
                context.Response.Redirect("/Dashboard/Judge");
                return;
            }
            if (roles.Contains("Mentor"))
            {
                context.Response.Redirect("/Dashboard/Mentor");
                return;
            }
            if (roles.Contains("Student"))
            {
                context.Response.Redirect("/Dashboard/Student");
                return;
            }

            // Safety fallback (shouldn’t hit with logic above)
            context.Response.Redirect("/Dashboard/Student");
            return;
        }
    }

    await next();
});


// ---------- Routes ----------
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();

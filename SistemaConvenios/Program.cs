using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SistemaConvenios.Data;
using SistemaConvenios.Models;
using SistemaConvenios.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Base de datos PostgreSQL ──────────────────────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Identity (autenticación y usuarios) ──────────────────────────────────────
builder.Services.AddIdentity<Usuario, IdentityRole>(options =>
{
    // Requisitos de contraseña
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;

    // Bloqueo de cuenta tras intentos fallidos
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ── Configuración de cookies de sesión ───────────────────────────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccesoDenegado";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});

builder.Services.AddSingleton<IEmailSender, EmailSender>();
builder.Services.AddScoped<ConvenioEstadoService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ── Middleware ────────────────────────────────────────────────────────────────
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ── Seed: crear usuario admin inicial ────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await SeedAdminUsuario(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error al crear usuario administrador inicial.");
    }
}

app.Run();

// ── Función seed del admin ────────────────────────────────────────────────────
async Task SeedAdminUsuario(IServiceProvider services)
{
    var userManager = services.GetRequiredService<UserManager<Usuario>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    // Crear rol Admin si no existe
    if (!await roleManager.RoleExistsAsync("Admin"))
        await roleManager.CreateAsync(new IdentityRole("Admin"));

    if (!await roleManager.RoleExistsAsync("Secretaria"))
        await roleManager.CreateAsync(new IdentityRole("Secretaria"));

    if (!await roleManager.RoleExistsAsync("Visualizador"))
        await roleManager.CreateAsync(new IdentityRole("Visualizador"));

    // Crear usuario admin inicial
    var adminEmail = "admin@fcvt.edu.ec";
    if (await userManager.FindByEmailAsync(adminEmail) == null)
    {
        var admin = new Usuario
        {
            UserName = adminEmail,
            Email = adminEmail,
            NombreCompleto = "Administrador FCVT",
            Cargo = "Administrador del sistema",
            Activo = true,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(admin, "Admin@123456");
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }
}

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VogueVaultPOE.Data;
using VogueVaultPOE.Models;
using VogueVaultPOE.Services;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddScoped<OrderStatusService>();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole<int>>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddHttpClient<TableService>()
    .AddTypedClient((client, sp) => new TableService(client, sp.GetRequiredService<IConfiguration>()));

builder.Services.AddHttpClient<BlobService>()
    .AddTypedClient((client, sp) => new BlobService(client, sp.GetRequiredService<IConfiguration>()));

var connectionString = configuration["AzureStorage:ConnectionString"] ?? configuration["AzureStorageConnectionString"];
var fileShareName = configuration["AzureStorage:FileShareName"];
if (!string.IsNullOrWhiteSpace(connectionString) && !string.IsNullOrWhiteSpace(fileShareName))
{
    builder.Services.AddHttpClient<FileShareService>()
        .AddTypedClient((client, sp) => new FileShareService(client, sp.GetRequiredService<IConfiguration>()));
}

builder.Services.AddControllersWithViews();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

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
app.UseSession();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    var roles = new[] { "Customer", "Admin" };
    foreach (var roleName in roles)
    {
        if (!roleManager.RoleExistsAsync(roleName).GetAwaiter().GetResult())
            roleManager.CreateAsync(new IdentityRole<int>(roleName)).GetAwaiter().GetResult();
    }
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

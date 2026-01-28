using Microsoft.EntityFrameworkCore;
using P2WebMVC.Data;
using P2WebMVC.Interfaces;
using P2WebMVC.Services;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSession();
builder.Services.AddDistributedMemoryCache();

// dependency injection
builder.Services.AddSingleton<ITokenService , TokenService>();
builder.Services.AddSingleton<IMailService , EmailService>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// service injection 
builder.Services.AddDbContext<SqlDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("main")));

var app = builder.Build();


if (app.Environment.IsProduction())
{
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}



app.UseExceptionHandler("/Error");

app.UseSession();

app.UseHttpsRedirection();

app.UseStaticFiles();   // use static files present in wwwwroot 

app.UseRouting();

// app.UseAuthentication(); // before UseAuthorization

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Ensure admin user exists at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SqlDbContext>();
    await AdminSeeder.MakeAdminAsync(db);
}

app.Run();

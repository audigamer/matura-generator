using Microsoft.EntityFrameworkCore;
using MaturaGenerator.Data;
using MaturaGenerator.Evaluation;
using MaturaGenerator.Hubs;
using MaturaGenerator.Models;
using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<MaturaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IRuleEvaluator, NCalcRuleEvaluator>();
builder.Services.AddScoped<IProblemGeneratorService, ProblemGeneratorService>();
builder.Services.AddScoped<IPracticeService, PracticeService>();
builder.Services.AddScoped<ITestService, TestService>();
builder.Services.AddScoped<IProblemTemplateService, ProblemTemplateService>();
builder.Services.AddScoped<IProblemGroupService, ProblemGroupService>();
builder.Services.AddScoped<ITestTemplateService, TestTemplateService>();
builder.Services.AddSingleton<IMatchService, MatchService>();

builder.Services.AddSignalR();
builder.Services.AddControllersWithViews();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => 
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.SignIn.RequireConfirmedEmail = false;
        options.User.RequireUniqueEmail = false; // регистрация само с име и парола
        options.Password.RequireDigit = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<MaturaDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Error/{0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();

app.MapHub<MatchHub>("/matchHub");

app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await IdentitySeeder.SeedAsync(app.Services);
await DataSeeder.SeedAsync(app.Services);

app.Run();

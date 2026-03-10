using System.Text;
using AssetManagement.API.Middleware;
using Microsoft.EntityFrameworkCore;
using AssetManagement.Infrastructure;
using AssetManagement.Infrastructure.Data;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Infrastructure DI
builder.Services.AddInfrastructure(builder.Configuration);

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        b => b.WithOrigins("http://localhost:7777", "https://assetmg.conprgtech.com")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
});

// JWT Authentication
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey))
{
    throw new InvalidOperationException("JWT Key is not configured. Please ensure 'Jwt:Key' is set in appsettings.json");
}

var key = Encoding.ASCII.GetBytes(jwtKey);
builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = false;
    x.SaveToken = true;
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"]
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<LifecycleMiddleware>();

app.UseCors("CorsPolicy");

// app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Serve static files (for transfer condition images)
var wwwrootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
if (!Directory.Exists(wwwrootPath)) Directory.CreateDirectory(wwwrootPath);
app.UseStaticFiles();

app.MapControllers();

// Ensure DB Created and Seeded
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try 
    {
        var context = services.GetRequiredService<AssetManagement.Infrastructure.Data.AssetsContext>();
        Console.WriteLine($"[INFO] Connection String: {context.Database.GetDbConnection().ConnectionString}");
        // Console.WriteLine("[INFO] Step 0: Deleting existing DB (Fresh Start)...");
        // context.Database.EnsureDeleted();
        Console.WriteLine("[INFO] Step 1: Migration Started.");
        context.Database.Migrate();
        Console.WriteLine("[INFO] Step 2: Migration Finished.");
        Console.WriteLine("[INFO] Step 3: Initialization Started.");
        bool forceSeed = builder.Configuration["FORCE_SEED"] == "true";
        if (forceSeed) Console.WriteLine("[WARNING] FORCE_SEED is enabled. Re-seeding database...");
        AssetManagement.Infrastructure.Data.DbInitializer.Initialize(context, forceSeed);
        Console.WriteLine("[INFO] Step 4: Initialization Finished.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        Console.WriteLine($"[ERROR] DB Initialization failed: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();

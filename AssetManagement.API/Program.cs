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
        // Mark all pending migrations as applied since DB schema already exists
        var pendingMigrations = context.Database.GetPendingMigrations().ToList();
        if (pendingMigrations.Any())
        {
            Console.WriteLine($"[INFO] Found {pendingMigrations.Count} pending migrations. Marking as applied...");
            var conn = context.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) conn.Open();
            foreach (var migration in pendingMigrations)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"INSERT OR IGNORE INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('{migration}', '9.0.4')";
                cmd.ExecuteNonQuery();
                Console.WriteLine($"[INFO] Marked migration as applied: {migration}");
            }
            // Now run only the Technicians table creation (if not exists)
            using var createCmd = conn.CreateCommand();
            createCmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS ""Technicians"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Technicians"" PRIMARY KEY AUTOINCREMENT,
                    ""CompanyId"" INTEGER NOT NULL,
                    ""Name"" TEXT NOT NULL,
                    ""Phone"" TEXT NULL,
                    ""Email"" TEXT NULL,
                    ""Specialization"" TEXT NULL,
                    ""IsActive"" INTEGER NOT NULL DEFAULT 1,
                    ""CreatedAt"" TEXT NOT NULL DEFAULT '0001-01-01 00:00:00',
                    ""CreatedBy"" TEXT NULL,
                    ""LastModifiedAt"" TEXT NULL,
                    ""LastModifiedBy"" TEXT NULL,
                    ""IsDeleted"" INTEGER NOT NULL DEFAULT 0
                );
            ";
            createCmd.ExecuteNonQuery();
            Console.WriteLine("[INFO] Ensured Technicians table exists.");

            // Ensure BranchAudits tables exist
            using var auditCmd = conn.CreateCommand();
            auditCmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS ""BranchAudits"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_BranchAudits"" PRIMARY KEY AUTOINCREMENT,
                    ""CompanyId"" INTEGER NOT NULL,
                    ""BranchId"" INTEGER NOT NULL,
                    ""AuditedById"" INTEGER NOT NULL,
                    ""Month"" INTEGER NOT NULL,
                    ""Year"" INTEGER NOT NULL,
                    ""Status"" TEXT NOT NULL DEFAULT 'DRAFT',
                    ""Notes"" TEXT NULL,
                    ""ReviewedById"" INTEGER NULL,
                    ""ReviewedAt"" TEXT NULL,
                    ""ReviewRemarks"" TEXT NULL,
                    ""CreatedAt"" TEXT NOT NULL,
                    ""CreatedBy"" TEXT NULL,
                    ""LastModifiedAt"" TEXT NULL,
                    ""LastModifiedBy"" TEXT NULL,
                    ""IsDeleted"" INTEGER NOT NULL DEFAULT 0
                );
                CREATE TABLE IF NOT EXISTS ""BranchAuditItems"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_BranchAuditItems"" PRIMARY KEY AUTOINCREMENT,
                    ""CompanyId"" INTEGER NOT NULL,
                    ""BranchAuditId"" INTEGER NOT NULL,
                    ""AssetMasterId"" INTEGER NOT NULL,
                    ""SystemQuantity"" INTEGER NOT NULL,
                    ""ActualQuantity"" INTEGER NOT NULL,
                    ""Condition"" TEXT NOT NULL DEFAULT 'Good',
                    ""Remarks"" TEXT NULL,
                    ""CreatedAt"" TEXT NOT NULL,
                    ""CreatedBy"" TEXT NULL,
                    ""LastModifiedAt"" TEXT NULL,
                    ""LastModifiedBy"" TEXT NULL,
                    ""IsDeleted"" INTEGER NOT NULL DEFAULT 0,
                    CONSTRAINT ""FK_BranchAuditItems_BranchAudits"" FOREIGN KEY (""BranchAuditId"") REFERENCES ""BranchAudits"" (""Id"")
                );
            ";
            auditCmd.ExecuteNonQuery();
            Console.WriteLine("[INFO] Ensured BranchAudit tables exist.");
        }
        else
        {
            context.Database.Migrate();
        }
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

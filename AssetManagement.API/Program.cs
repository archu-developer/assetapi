using System.Text;
using AssetManagement.API.Middleware;
using AssetManagement.Infrastructure;
using AssetManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        b => b.WithOrigins("http://localhost:7777", "https://assetmg.conprgtech.com")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials());
});

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey))
    throw new InvalidOperationException("JWT Key is not configured. Please ensure 'Jwt:Key' is set in appsettings.json");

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseMiddleware<LifecycleMiddleware>();
app.UseCors("CorsPolicy");

var wwwrootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
if (!Directory.Exists(wwwrootPath)) Directory.CreateDirectory(wwwrootPath);
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AssetsContext>();
        var conn = context.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();

        // Mark all pending migrations as applied without running DDL
        // (live DB tables already exist from before EF migrations were set up)
        var pendingMigrations = context.Database.GetPendingMigrations().ToList();
        foreach (var migration in pendingMigrations)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"INSERT OR IGNORE INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('{migration}', '9.0.4')";
            cmd.ExecuteNonQuery();
        }

        // Ensure new tables that genuinely did not exist before
        ExecuteSafe(conn, @"CREATE TABLE IF NOT EXISTS ""Technicians"" (
            ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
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
        )");

        ExecuteSafe(conn, @"CREATE TABLE IF NOT EXISTS ""BranchAudits"" (
            ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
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
        )");

        ExecuteSafe(conn, @"CREATE TABLE IF NOT EXISTS ""BranchAuditItems"" (
            ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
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
            FOREIGN KEY (""BranchAuditId"") REFERENCES ""BranchAudits"" (""Id"")
        )");

        // Add new columns (safe — silently ignored if column already exists)
        ExecuteSafe(conn, "ALTER TABLE \"ServiceIntakeItems\" ADD COLUMN \"RecoveryRepairStatus\" TEXT NULL", ignoreDuplicate: true);
        ExecuteSafe(conn, "ALTER TABLE \"ServiceIntakeItems\" ADD COLUMN \"IsReturnedToInventory\" INTEGER NOT NULL DEFAULT 0", ignoreDuplicate: true);
        ExecuteSafe(conn, "ALTER TABLE \"ServiceIntakeItems\" ADD COLUMN \"RecoveryReturnedDate\" TEXT NULL", ignoreDuplicate: true);
        ExecuteSafe(conn, "ALTER TABLE \"ServiceIntakeItems\" ADD COLUMN \"RecoveryRepairNotes\" TEXT NULL", ignoreDuplicate: true);

        bool forceSeed = builder.Configuration["FORCE_SEED"] == "true";
        DbInitializer.Initialize(context, forceSeed);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while initializing the database.");
    }
}

app.Run();

static void ExecuteSafe(System.Data.Common.DbConnection conn, string sql, bool ignoreDuplicate = false)
{
    try
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
    catch (Exception ex) when (ignoreDuplicate && ex.Message.Contains("duplicate column"))
    {
        // Column already exists — safe to ignore
    }
}

using System.Text;
using AssetManagement.API.Middleware;
using Microsoft.EntityFrameworkCore;
using AssetManagement.Infrastructure;
using AssetManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Controllers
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

// Middleware pipeline (order matters)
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

// Database initialization
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<AssetsContext>();
        Console.WriteLine($"[INFO] Connection String: {context.Database.GetDbConnection().ConnectionString}");
        Console.WriteLine("[INFO] Step 1: Migration Started.");

        var pendingMigrations = context.Database.GetPendingMigrations().ToList();
        if (pendingMigrations.Any())
        {
            Console.WriteLine($"[INFO] Found {pendingMigrations.Count} pending migrations. Applying schema + marking as applied...");

            var conn = context.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) conn.Open();

            // Apply ALL schema changes for every pending migration
            foreach (var migration in pendingMigrations)
            {
                Console.WriteLine($"[INFO] Applying migration: {migration}");
                ApplyMigrationSchema(conn, migration);

                using var histCmd = conn.CreateCommand();
                histCmd.CommandText = $"INSERT OR IGNORE INTO \"__EFMigrationsHistory\" (\"MigrationId\", \"ProductVersion\") VALUES ('{migration}', '9.0.4')";
                histCmd.ExecuteNonQuery();
            }
        }
        else
        {
            context.Database.Migrate();
        }

        Console.WriteLine("[INFO] Step 2: Migration Finished.");
        Console.WriteLine("[INFO] Step 3: Initialization Started.");

        bool forceSeed = builder.Configuration["FORCE_SEED"] == "true";
        if (forceSeed) Console.WriteLine("[WARNING] FORCE_SEED is enabled. Re-seeding database...");
        DbInitializer.Initialize(context, forceSeed);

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

// ── Migration schema runner ──────────────────────────────────────────────────
static void ApplyMigrationSchema(System.Data.Common.DbConnection conn, string migrationId)
{
    var sql = migrationId switch
    {
        var m when m.Contains("Technician") => @"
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
            );",

        var m when m.Contains("BranchAudit") => @"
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
            );",

        var m when m.Contains("AddReplacedAssetRecovery") => @"
            ALTER TABLE ""ServiceIntakeItems"" ADD COLUMN IF NOT EXISTS ""RecoveryRepairStatus"" TEXT NULL;
            ALTER TABLE ""ServiceIntakeItems"" ADD COLUMN IF NOT EXISTS ""IsReturnedToInventory"" INTEGER NOT NULL DEFAULT 0;
            ALTER TABLE ""ServiceIntakeItems"" ADD COLUMN IF NOT EXISTS ""RecoveryReturnedDate"" TEXT NULL;
            ALTER TABLE ""ServiceIntakeItems"" ADD COLUMN IF NOT EXISTS ""RecoveryRepairNotes"" TEXT NULL;",

        _ => null
    };

    if (sql == null)
    {
        Console.WriteLine($"[INFO] No manual schema defined for {migrationId} — skipping DDL.");
        return;
    }

    // SQLite does not support IF NOT EXISTS on ALTER TABLE — run each statement safely
    foreach (var statement in sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        if (string.IsNullOrWhiteSpace(statement)) continue;

        // Rewrite "ALTER TABLE ... ADD COLUMN IF NOT EXISTS" for SQLite (unsupported syntax)
        var isSafeAlter = statement.Contains("ADD COLUMN IF NOT EXISTS", StringComparison.OrdinalIgnoreCase);
        var actualSql = isSafeAlter
            ? statement.Replace("ADD COLUMN IF NOT EXISTS", "ADD COLUMN", StringComparison.OrdinalIgnoreCase)
            : statement;

        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = actualSql;
            cmd.ExecuteNonQuery();
        }
        catch (Exception ex) when (isSafeAlter && ex.Message.Contains("duplicate column"))
        {
            // Column already exists — safe to ignore
            Console.WriteLine($"[INFO] Column already exists, skipping: {ex.Message}");
        }
    }
}

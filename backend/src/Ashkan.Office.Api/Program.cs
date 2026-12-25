using System.Text;
using System.Text.Json.Serialization;
using Ashkan.Office.Api.Data;
using Ashkan.Office.Api.Models;
using Ashkan.Office.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast when production is accidentally configured with the repository's development key.
var jwt = builder.Configuration.GetSection("Jwt");
var signingKey = jwt["Key"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 64)
    throw new InvalidOperationException("Jwt:Key must contain at least 64 UTF-8 bytes. Configure it through a secret store or environment variable.");
if (builder.Environment.IsProduction() && signingKey.Contains("LOCAL_DEVELOPMENT_ONLY", StringComparison.Ordinal))
    throw new InvalidOperationException("The development JWT key cannot be used in Production. Set Jwt__Key to a unique secret.");

var officeConnection = builder.Configuration.GetConnectionString("OfficeDb");
if (string.IsNullOrWhiteSpace(officeConnection))
    throw new InvalidOperationException("ConnectionStrings:OfficeDb is required.");

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<OfficeDbContext>(o => o.UseSqlite(officeConnection));
builder.Services.AddIdentityCore<AppUser>(o => {
    o.Password.RequiredLength = 10; o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true; o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = true; o.User.RequireUniqueEmail = true;
}).AddRoles<IdentityRole<Guid>>().AddDefaultTokenProviders().AddEntityFrameworkStores<OfficeDbContext>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<BackupService>();
builder.Services.AddHostedService<BackupScheduler>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o => {
    o.TokenValidationParameters = new TokenValidationParameters {
        ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = jwt["Issuer"], ValidAudience = jwt["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});
builder.Services.AddAuthorization(o => {
    o.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    o.AddPolicy("Reports.Read", p => p.RequireClaim("permission", "Reports.Read"));
    o.AddPolicy("Users.Manage", p => p.RequireClaim("permission", "Users.Manage"));
    o.AddPolicy("Departments.Manage", p => p.RequireClaim("permission", "Departments.Manage"));
    o.AddPolicy("Letters.Manage", p => p.RequireClaim("permission", "Letters.Manage"));
    o.AddPolicy("Tasks.Manage", p => p.RequireClaim("permission", "Tasks.Manage"));
});
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
using (var scope = app.Services.CreateScope()) {
    var db = scope.ServiceProvider.GetRequiredService<OfficeDbContext>();
    await db.Database.EnsureCreatedAsync();
    // Idempotent SQLite schema patch for installations created before workflow templates existed.
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS ApprovalWorkflowTemplates (
            Id TEXT NOT NULL CONSTRAINT PK_ApprovalWorkflowTemplates PRIMARY KEY,
            OwnerId TEXT NOT NULL,
            Name TEXT NOT NULL,
            ApproverIdsJson TEXT NOT NULL,
            WorkflowStagesJson TEXT NOT NULL DEFAULT '[]',
            Note TEXT NULL,
            CreatedAtUtc TEXT NOT NULL,
            CONSTRAINT FK_ApprovalWorkflowTemplates_AspNetUsers_OwnerId
                FOREIGN KEY (OwnerId) REFERENCES AspNetUsers (Id) ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_ApprovalWorkflowTemplates_OwnerId_Name
            ON ApprovalWorkflowTemplates (OwnerId, Name);
        DROP INDEX IF EXISTS IX_LetterApprovalSteps_LetterId_Sequence;
        CREATE UNIQUE INDEX IF NOT EXISTS IX_LetterApprovalSteps_LetterId_Sequence_ApproverId
            ON LetterApprovalSteps (LetterId, Sequence, ApproverId);
        """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS ApprovalWorkflowTemplateVersions (
            Id TEXT NOT NULL CONSTRAINT PK_ApprovalWorkflowTemplateVersions PRIMARY KEY,
            TemplateId TEXT NOT NULL, VersionNumber INTEGER NOT NULL, Name TEXT NOT NULL,
            ApproverIdsJson TEXT NOT NULL, WorkflowStagesJson TEXT NOT NULL, Note TEXT NULL,
            ChangedById TEXT NOT NULL, ChangeType TEXT NOT NULL, CreatedAtUtc TEXT NOT NULL,
            CONSTRAINT FK_ApprovalWorkflowTemplateVersions_ApprovalWorkflowTemplates_TemplateId
                FOREIGN KEY (TemplateId) REFERENCES ApprovalWorkflowTemplates (Id) ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_ApprovalWorkflowTemplateVersions_TemplateId_VersionNumber
            ON ApprovalWorkflowTemplateVersions (TemplateId, VersionNumber);
        """);
    // Additive, idempotent compatibility patch for reusable multi-stage templates.
    try { await db.Database.ExecuteSqlRawAsync("ALTER TABLE ApprovalWorkflowTemplates ADD COLUMN WorkflowStagesJson TEXT NOT NULL DEFAULT '[]'"); }
    catch (Exception ex) when (ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase)) { }
    // Additive, idempotent compatibility patch for databases created before parallel approvals.
    foreach (var patch in new[] {
        "ALTER TABLE LetterApprovalSteps ADD COLUMN Mode TEXT NOT NULL DEFAULT 'Sequential'",
        "ALTER TABLE LetterApprovalSteps ADD COLUMN RequiredApprovals INTEGER NOT NULL DEFAULT 1"
    }) {
        try { await db.Database.ExecuteSqlRawAsync(patch); }
        catch (Exception ex) when (ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase)) { }
    }
    await SeedData.InitializeAsync(scope.ServiceProvider);
}
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", async (OfficeDbContext db, CancellationToken cancellationToken) => {
    try {
        var databaseAvailable = await db.Database.CanConnectAsync(cancellationToken);
        if (!databaseAvailable)
            return Results.Problem(title: "Database unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        return Results.Ok(new {
            status = "Healthy",
            database = "Connected",
            name = "Ashkan Office API",
            environment = app.Environment.EnvironmentName
        });
    }
    catch {
        return Results.Problem(title: "Database health check failed", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});
app.MapGet("/ready", async (OfficeDbContext db, CancellationToken cancellationToken) => {
    try {
        if (!await db.Database.CanConnectAsync(cancellationToken))
            return Results.Problem(title: "Database unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        // Migrations are intentionally not applied automatically until the existing EnsureCreated
        // database has a reviewed baseline migration and a tested adoption plan.
        var allMigrations = db.Database.GetMigrations();
        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
            return Results.Problem(title: "Database migration required", detail: "A database upgrade is pending.", statusCode: StatusCodes.Status503ServiceUnavailable);
        return Results.Json(new {
            status = "Ready",
            database = "Connected",
            migrations = allMigrations.Any() ? "UpToDate" : "NotConfigured"
        });
    }
    catch {
        return Results.Problem(title: "Readiness check failed", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});
app.Run();
public partial class Program { }

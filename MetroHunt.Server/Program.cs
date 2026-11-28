using System.Globalization;
using System.Security.Claims;
using System.Text;
using MetroHunt.Server.Data;
using MetroHunt.Server.Hubs;
using MetroHunt.Server.Infrastructure;
using MetroHunt.Server.Models;
using MetroHunt.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

// Money is formatted into messages server-side; keep it "$1,234" regardless of the machine's locale.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// 1. Database: SQL Server by default, or a local SQLite file with Database:Provider=Sqlite.
// Read lazily from the service provider so test hosts can override the settings.
builder.Services.AddDbContext<MetroHuntDbContext>((services, options) =>
{
    var config = services.GetRequiredService<IConfiguration>();
    if (string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(config.GetConnectionString("Sqlite") ?? "Data Source=metrohunt.db");
    }
    else
    {
        options.UseSqlServer(config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."));
    }
});

// 2. Security & Identity
builder.Services.AddIdentity<PlayerUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 4;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.User.RequireUniqueEmail = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+ ";
})
.AddEntityFrameworkStores<MetroHuntDbContext>()
.AddDefaultTokenProviders();

// 3. JWT & External Authentication
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException("Jwt:Key must be configured and at least 32 characters long.");
}
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ClockSkew = TimeSpan.Zero
    };

    // Support SignalR token passing in query string
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        },

        // A token stays cryptographically valid for 7 days, but its career may be gone
        // (database reset, another database). Treat that as signed out, not as a 404.
        OnTokenValidated = async context =>
        {
            var playerId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var db = context.HttpContext.RequestServices.GetRequiredService<MetroHuntDbContext>();
            if (playerId == null || !await db.Users.AnyAsync(u => u.Id == playerId))
            {
                context.Fail("This career no longer exists.");
            }
        }
    };
});

builder.Services.AddAuthorization();

// 4. SignalR WebSockets
builder.Services.AddSignalR();

// 5. Simulation Engine
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<WorkDealThrottle>();
builder.Services.AddScoped<ISimulationEngine, SimulationEngine>();

// 6. Controllers (they only return DTOs, never EF entities)
builder.Services.AddControllers();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

// 7. OpenAPI / Swagger Documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var bearer = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Paste the token returned by /api/auth/register-investor or /api/auth/login-investor.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", bearer);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearer] = Array.Empty<string>() });
});

// 8. CORS Configuration for Decoupled Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("ClientCorsPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ClientCorsPolicy");

app.UseAuthentication();
app.UseAuthorization();

// Map SignalR Hub and API Controllers
app.MapHub<GameHub>("/hubs/game");
app.MapGet("/api/health", async (MetroHuntDbContext db) =>
    Results.Ok(new { status = "ok", database = await db.Database.CanConnectAsync() ? "ok" : "unreachable" }));
app.MapControllers();

// 9. Create / upgrade the database and seed listings
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await DatabaseInitializer.InitializeAsync(scope.ServiceProvider, logger);
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Could not reach or prepare the SQL Server database. Check ConnectionStrings:DefaultConnection.");
        throw;
    }
}

await app.RunAsync();

/// <summary>Exposed so integration tests can host the app with WebApplicationFactory.</summary>
public partial class Program;

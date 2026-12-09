using System.Text;
using FluentValidation;
using MessApp.Application.Auth;
using MessApp.Application.Members;      // NEW
using MessApp.Application.Months;       // NEW
using MessApp.Application.Meals;
using MessApp.Application.Finance;
using MessApp.Application.Notifications;
using MessApp.Domain.Entities;
using MessApp.Domain.Enums;
using MessApp.Infrastructure.Auth;
using MessApp.Infrastructure.Data;
using MessApp.Infrastructure.Members;   // NEW
using MessApp.Infrastructure.Months;    // NEW
using MessApp.Infrastructure.Meals;
using MessApp.Infrastructure.Finance;
using MessApp.Infrastructure.Notifications;
using MessApp.API.Middleware;
using MessApp.API.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Database (SQL Server). The connection string can be overridden with
// ConnectionStrings__DefaultConnection in the environment.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found. Configure ConnectionStrings:DefaultConnection.");
}

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(connectionString,
        sql => sql.MigrationsAssembly("MessApp.Infrastructure")));

// JWT settings
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT settings were not configured.");
if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException("Jwt:Key must contain at least 32 bytes.");
}

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IMemberService, MemberService>();   // NEW
builder.Services.AddScoped<IMonthService, MonthService>();     // NEW
builder.Services.AddScoped<ICalculationService, CalculationService>();
builder.Services.AddScoped<IMealService, MealService>();
builder.Services.AddScoped<IFinanceService, FinanceService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();
builder.Services.AddScoped<IMealRequestService, MealRequestService>();
builder.Services.AddScoped<IBazarReceiptService, BazarReceiptService>();
builder.Services.AddScoped<IPushNotificationService, PushNotificationService>();
builder.Services.AddValidatorsFromAssemblyContaining<MessApp.Application.Validation.CreateMealRequestValidator>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options => options.AddPolicy("ClientApp", policy =>
{
    if (allowedOrigins.Length > 0) policy.WithOrigins(allowedOrigins);
    policy.AllowAnyHeader().AllowAnyMethod();
}));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key))
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers(options => options.Filters.Add<FluentValidationActionFilter>());
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        var components = document.Components ??= new OpenApiComponents();
        components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste a Manager JWT returned by POST /api/auth/login."
        };
        return Task.CompletedTask;
    });
    options.AddOperationTransformer<BearerSecurityOperationTransformer>();
});

var app = builder.Build();

// Apply pending migrations before accessing tables, then seed the first Manager.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.Users.Any())
    {
        var seedPassword = builder.Configuration["SeedManager:Password"];
        if (string.IsNullOrWhiteSpace(seedPassword))
        {
            throw new InvalidOperationException(
                "No manager account exists. Configure SeedManager:Password to create the initial manager account.");
        }
        else
        {
            if (seedPassword.Length < 8 || !seedPassword.Any(char.IsUpper) || !seedPassword.Any(char.IsLower)
                || !seedPassword.Any(char.IsDigit) || Encoding.UTF8.GetByteCount(seedPassword) > 72)
                throw new InvalidOperationException("SeedManager:Password must be 8-72 UTF-8 bytes and include uppercase, lowercase, and numeric characters.");

            var seedPhone = builder.Configuration["SeedManager:Phone"] ?? "01700000000";
            var manager = new Member
            {
                Name = builder.Configuration["SeedManager:Name"] ?? "Manager",
                Phone = seedPhone,
                JoinDate = DateOnly.FromDateTime(DateTime.Today),
                IsActive = true
            };
            db.Users.Add(new User
            {
                Phone = seedPhone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(seedPassword),
                Role = UserRole.Manager,
                Member = manager
            });
            db.SaveChanges();
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    const string swaggerUi = """
        <!doctype html>
        <html>
        <head>
          <meta charset="utf-8" />
          <title>MessApp API - Swagger UI</title>
          <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
        </head>
        <body>
          <div id="swagger-ui"></div>
          <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
          <script>
            SwaggerUIBundle({ url: '/openapi/v1.json', dom_id: '#swagger-ui' });
          </script>
        </body>
        </html>
        """;
    app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html"));
    app.MapGet("/swagger/index.html", () => Results.Content(swaggerUi, "text/html"));
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseCors("ClientApp");
app.UseAuthentication();   // must come before UseAuthorization
app.UseAuthorization();
app.MapControllers();

app.Run();

sealed class BearerSecurityOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var requiresAuthorization = context.Description.ActionDescriptor.EndpointMetadata?
            .OfType<IAuthorizeData>()
            .Any() == true;

        if (requiresAuthorization)
        {
            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document, null)] = new List<string>()
            });
        }

        return Task.CompletedTask;
    }
}

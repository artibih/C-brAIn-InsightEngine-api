using Cbrain.Application.Config;
using Cbrain.Infrastructure.Middleware;
using Cbrain.Application.Interfaces;
using Cbrain.Application.Services;
using Cbrain.Config;
using Cbrain.Infrastructure.External.Python;
using Cbrain.Infrastructure.Persistence;
using Cbrain.Infrastructure.Storage;
using Cbrain.SignalR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Azure.Identity;
using Azure.Storage.Blobs;

var builder = WebApplication.CreateBuilder(args);

// ------------------- Logging -------------------
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

// ------------------- Database -------------------
var dbConn = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(dbConn))
    throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(dbConn));

// ------------------- Options binding -------------------
builder.Services.Configure<SummaryOptions>(builder.Configuration.GetSection("Summaries"));
builder.Services.Configure<PythonApiSettings>(builder.Configuration.GetSection("PythonApi"));
builder.Services.Configure<KnowledgeGraphApiSettings>(builder.Configuration.GetSection("KnowledgeGraphApi"));
builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection("FileStorage"));
builder.Services.Configure<AzureStorageOptions>(builder.Configuration.GetSection("AzureStorage"));
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection("Llm"));

// ------------------- Storage -------------------
builder.Services.AddSingleton<AzureBlobStorageService>();

// ------------------- Controllers + Swagger -------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "c-brAIn",
        Version = "v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer <token>'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new List<string>()
        }
    });
});

// ------------------- CORS (config-driven) -------------------
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        }
    });
});

// ------------------- Auth (config-driven) -------------------
var jwtSection = builder.Configuration.GetSection("Jwt");
var authority = jwtSection["Authority"];
var secondAuthority = jwtSection["Authority2"];

Log.Information("JWT Primary Authority: {Authority}", authority);
Log.Information("JWT Secondary Authority: {SecondAuthority}", secondAuthority);

var audience = jwtSection["Audience"] ?? "cbrain-api";
var clockSkewMinutes = jwtSection.GetValue("ClockSkewMinutes", 5);

if (string.IsNullOrWhiteSpace(authority))
    throw new InvalidOperationException("Jwt:Authority is required.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer("Primary", options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = authority,
            ValidAudience = audience,
            ClockSkew = TimeSpan.FromMinutes(clockSkewMinutes),
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/cbrain-chat"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    })
    .AddJwtBearer("Secondary", options =>
    {
        options.Authority = secondAuthority;
        options.Audience = audience;
        options.RequireHttpsMetadata = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = secondAuthority,
            ValidAudience = audience,
            ClockSkew = TimeSpan.FromMinutes(clockSkewMinutes),
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    path.StartsWithSegments("/hubs/cbrain-chat"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

var cs = builder.Configuration.GetConnectionString("DefaultConnection");
Log.Information("DB connection string configured: {HasConnectionString}", !string.IsNullOrWhiteSpace(cs));

builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder(
            "Primary", "Secondary")
        .RequireAuthenticatedUser()
        .Build();

    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder(
            "Primary", "Secondary")
        .RequireAuthenticatedUser()
        .Build();
});

// ------------------- SignalR -------------------
builder.Services.AddSignalR().AddAzureSignalR(o =>
{
    o.ConnectionString =
        builder.Configuration["Azure__SignalR__ConnectionString"]
        ?? builder.Configuration["Azure:SignalR:ConnectionString"]
        ?? builder.Configuration["AzureSignalRConnectionString"];

    o.ServerStickyMode = Microsoft.Azure.SignalR.ServerStickyMode.Required;
});

var cs1 =
    builder.Configuration["Azure__SignalR__ConnectionString"]
    ?? builder.Configuration["Azure:SignalR:ConnectionString"]
    ?? builder.Configuration["AzureSignalRConnectionString"];

Log.Information("Azure SignalR connection configured: {HasConnection}", !string.IsNullOrWhiteSpace(cs1));
Log.Information("Azure SignalR endpoint: {Endpoint}", cs1?.Split(';').FirstOrDefault()?.Split('=').LastOrDefault());

// ------------------- HTTP Clients -------------------
builder.Services.AddHttpClient<PythonAiClient>();
builder.Services.AddHttpClient<KnowledgeGraphClient>();

// ------------------- DI registrations -------------------
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddSingleton<ILlmSelectionResolver, LlmSelectionResolver>();
builder.Services.AddScoped<ISummaryProvider, PythonSummaryProvider>();
builder.Services.AddScoped<ISummaryService, SummaryService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

builder.Services.AddScoped<IUserPreferencesService, UserPreferencesService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IKnowledgeGraphService, KnowledgeGraphService>();
builder.Services.AddScoped<IPreBuiltWorkflowService, PreBuiltWorkflowService>();
builder.Services.Configure<AzureStorageOptions>(
    builder.Configuration.GetSection("AzureBlob"));


builder.Services.AddSingleton(
    _ =>
        new BlobServiceClient(
            new Uri(
                builder.Configuration["AzureBlob:Url"]),
            new DefaultAzureCredential()));

// ------------------- Build app -------------------
var app = builder.Build();

var hubMethods = typeof(Cbrain.SignalR.CbrainChatHub)
    .GetMethods(System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.DeclaredOnly)
    .Select(m => m.Name)
    .ToList();

var startupLogger = app.Services.GetRequiredService<ILogger<Program>>();

startupLogger.LogInformation("CbrainChatHub public methods detected: {Methods}",
    string.Join(", ", hubMethods));

// ------------------- Migrations -------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

// ------------------- Middleware -------------------
app.UseMiddleware<GlobalExceptionMiddleware>();

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("UserId",
            httpContext.User?.FindFirst("sub")?.Value ?? "anonymous");
        diagnosticContext.Set("OrganizationId",
            httpContext.User?.FindFirst("org_id")?.Value ?? "unknown");
    };
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

var logger = app.Services.GetRequiredService<ILogger<Program>>();

logger.LogInformation("Mapping CbrainChatHub to /hubs/cbrain-chat");
app.MapHub<CbrainChatHub>("/hubs/cbrain-chat");

app.Run();
using System.Text;
using System.Threading.RateLimiting;
using AiAssistant.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ===== JWT: only VALIDATES tokens issued by Identity; Issuer/Audience/Key must match Identity =====
var jwtKey = builder.Configuration["Jwt:Key"] ?? "";
if (jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 characters long (see appsettings.Development.json).");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });
builder.Services.AddAuthorization();

// ===== CORS: websites allowed to call the API (needed for the web app) =====
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("web", policy => policy
        .WithOrigins(corsOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// ===== Rate limit: at most N questions per user per minute (keeps AI API costs down) =====
var perMinute = builder.Configuration.GetValue("Ai:RequestsPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("chat", httpContext =>
    {
        var user = httpContext.User.FindFirst("sub")?.Value
                   ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? "anonymous";
        return RateLimitPartition.GetFixedWindowLimiter(user, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = perMinute,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        });
    });
});

// ===== AI: pick the provider with "Ai:Provider" = "gemini" (default, has a free tier) or "anthropic" =====
// The API key is set with dotnet user-secrets: "Gemini:ApiKey" or "Anthropic:ApiKey"
var provider = (builder.Configuration["Ai:Provider"] ?? "gemini").Trim().ToLowerInvariant();
if (provider == "anthropic")
{
    var anthropic = builder.Configuration.GetSection("Anthropic").Get<AnthropicSettings>() ?? new AnthropicSettings();
    builder.Services.AddSingleton(anthropic);
    builder.Services.AddHttpClient<IChatClient, AnthropicChatClient>(client =>
    {
        client.BaseAddress = new Uri(anthropic.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}
else
{
    var gemini = builder.Configuration.GetSection("Gemini").Get<GeminiSettings>() ?? new GeminiSettings();
    builder.Services.AddSingleton(gemini);
    builder.Services.AddHttpClient<IChatClient, GeminiChatClient>(client =>
    {
        client.BaseAddress = new Uri(gemini.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("web");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

// Quick check that the service is alive (no login needed)
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "ai-assistant" }));

app.Run();

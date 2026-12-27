using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Text.Json.Serialization;
using GameItemShopApi.Data;
using GameItemShopApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// Veritabanı (SQL Server + EF Core)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(config.GetConnectionString("SqlServer"), sql => sql.EnableRetryOnFailure()));

// Redis: hem mağaza cache'i hem oturumlar burada durur
builder.Services.AddStackExchangeRedisCache(options =>
    options.Configuration = config.GetConnectionString("Redis"));

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<ShopCacheService>();

// JWT ile kimlik doğrulama
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = config["Jwt:Issuer"],
            ValidAudience = config["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)),
            ClockSkew = TimeSpan.Zero
        };

        // İmza ve süre geçerli olsa bile oturum Redis'te yoksa (çıkış yapılmışsa) token reddedilir.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionService>();
                var user = context.Principal!;
                var sessionId = user.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

                if (!await sessions.IsActiveAsync(user.GetUserId(), sessionId))
                    context.Fail("Oturum sonlanmış.");
            }
        };
    });
builder.Services.AddAuthorization();

// Enum'lar JSON'da sayı yerine isim olarak görünür ("Epic")
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddProblemDetails();

// Swagger ve sağ üstteki "Authorize" düğmesi
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Oyun İçi Eşya Mağazası API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Login'den dönen token'ı yapıştır."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

await DbSeeder.InitializeAsync(app.Services, config);

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

// Sıra önemli: önce "kimsin?" (Authentication), sonra "yetkin var mı?" (Authorization)
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.Run();

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniMES_API.Entities;
using MiniMES_API.Infrastructure;
using MiniMES_API.Middleware;
using MiniMES_API.Services.Authentication;
using MiniMES_API.Services.Domain;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

// JWT ?¸ì¦
SetJwtAutentication(builder);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://localhost:5173")
              .AllowAnyMethod()     // GET, POST ??ëª¨ë“  ë©”ì„œ???ˆìš©
              .AllowAnyHeader()     // ëª¨ë“  ?¤ë” ?ˆìš©
              .AllowCredentials();  // ?ê²©ì¦ëª…???¬í•¨??CORS ?”ì²­ ?ˆìš©
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
                                            options.UseNpgsql(connectionString)
                                                   .UseSnakeCaseNamingConvention());

builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IAuthenticatedUserService, AuthenticatedUserService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IProductTypeService, ProductTypeService>();
builder.Services.AddScoped<ICommonCodeService, CommonCodeService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<ICompanyUserService, CompanyUserService>();
builder.Services.AddScoped<IProcessService, ProcessService>();
builder.Services.AddScoped<IMasterDataChangeHistoryService, MasterDataChangeHistoryService>();
builder.Services.AddScoped<IPasswordHasher<CompanyUser>, PasswordHasher<CompanyUser>>();

builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<AuthenticatedUserMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

void SetJwtAutentication(WebApplicationBuilder builder)
{
    if (builder is null)
        return;

    var jwtSection = builder.Configuration.GetSection("Jwt");
    var secretKey = builder.Configuration["Jwt:SecretKey"];

    if (string.IsNullOrWhiteSpace(secretKey))
    {
        throw new InvalidOperationException("?±ë¡??Jwt ë¹„ë??¤ê? ì¡´ì¬?˜ì? ?Šê±°???¬ë°”ë¥´ì? ?ŠìŠµ?ˆë‹¤.");
    }

    // ê¸°ë³¸ ?¸ì¦ ë°©ì‹?¼ë¡œ JWT Bearer ?¸ì¦???¬ìš©?˜ë„ë¡??¤ì •
    // ?´ë¼?´ì–¸?¸ëŠ” API ?”ì²­ ??Authorization ?¤ë”??Bearer ? í°???„ë‹¬?´ì•¼ ??
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                    .AddJwtBearer(options => 
                    {
                        options.TokenValidationParameters = new TokenValidationParameters {
                        
                            ValidateIssuerSigningKey = true, // ? í°???•ìƒ?ì¸ ë°œê¸‰?ì— ?˜í•´ ?ì„±?˜ì—ˆ?”ì? ?œëª…??ê²€ì¦?
                            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)), // ?œëª… ê²€ì¦ì— ?¬ìš©??ë¹„ë???
                            ValidateIssuer = true, // ? í°??ë°œê¸‰??ì£¼ì²´ê°€ ? ë¢°?????ˆëŠ” ë°œê¸‰?ì¸ì§€ ?•ì¸
                            ValidIssuer = jwtSection["Issuer"],  // JWT???¬í•¨??iss(issuer) ê°’ê³¼ ë¹„êµ

                            ValidateAudience = true, // ?´ë‹¹ ? í°???„ì¬ APIë¥??€?ìœ¼ë¡?ë°œê¸‰??ê²ƒì¸ì§€ ?•ì¸
                            ValidAudience = jwtSection["Audience"], // ê²€ì¦????ˆìš©???€?ì, JWT???¬í•¨??aud(audience) ê°’ê³¼ ë¹„êµ

                            ValidateLifetime = true, // ? í°??ë§Œë£Œ ?œê°„(exp)??ì§€?¬ëŠ”ì§€ ?•ì¸, ?„ì§ ? íš¨ ê¸°ê°„???œì‘?˜ì? ?Šì? ê²½ìš°(nbf)???•ì¸
                            ClockSkew = TimeSpan.Zero // ë§Œë£Œ ?œê°„ ê²€ì¦????ˆìš©???œê°„ ?¤ì°¨, 0?¼ë¡œ ?¤ì •?˜ë©´ ë³„ë„???œê°„ ?¤ì°¨ë¥??ˆìš©?˜ì? ?ŠìŒ
                        };
                    });

    builder.Services.AddAuthorizationBuilder()
                    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build());
}

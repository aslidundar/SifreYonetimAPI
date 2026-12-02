using SifreYonetimAPI.Data;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using SifreYonetimAPI.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "JWT token'i 'Bearer {token}' seklinde giriniz"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IEncryptionService, EncryptionService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<ILogService, LogService>();

// JWT authentication yapilandirmasi
var jwtKey = builder.Configuration["Jwt:Key"]!;
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();

// Web panelinin API'ye tarayicidan erisebilmesi icin CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PanelPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();  // wwwroot/index.html'i otomatik bulur
app.UseStaticFiles();   // wwwroot altindaki html/css/js dosyalarini sunar

app.UseCors("PanelPolicy");

app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Roller
    if (!context.Roles.Any())
    {
        context.Roles.AddRange(
            new Role
            {
                RoleName = "SuperAdmin",
                Description = "Tam Yetkili Yönetici"
            },
            new Role
            {
                RoleName = "Supervisor",
                Description = "Yönetici"
            },
            new Role
            {
                RoleName = "Technician",
                Description = "Teknik Personel"
            }
        );

        context.SaveChanges();
    }

    // İlk admin kullanıcı
    if (!context.Users.Any())
    {
        context.Users.Add(new User
        {
            FullName = "Admin",
            Email = "admin@sifre.com",

            
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),

            RoleId = context.Roles.First(r => r.RoleName == "SuperAdmin").RoleId,

            IsActive = true,
            CreatedAt = DateTime.Now
        });

        context.SaveChanges();
    }
}
app.MapControllers();

app.Run();
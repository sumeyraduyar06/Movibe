using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddMemoryCache();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddHttpClient<Movibe.Api.TmdbService>(client =>
{
    var token = builder.Configuration["Tmdb:ReadAccessToken"];
    if (string.IsNullOrWhiteSpace(token))
    {
        throw new InvalidOperationException(
            "TMDB jetonu bulunamadı. Movibe.Api için kullanıcı gizli dizilerini kontrol et.");
    }

    client.BaseAddress = new Uri("https://api.themoviedb.org/3/");
    client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
});


//verilen puanın hangi veritabanına bağlanacağı
var connectionString = builder.Configuration.GetConnectionString("MovibeDb") ?? throw new InvalidOperationException("MovibeDb bağlantı bilgisi bulunamadı.");

builder.Services.AddDbContext<Movibe.Api.AppDbContext>(options => options.UseNpgsql(connectionString));


builder.Services.AddScoped<Movibe.Api.RatingService>();
builder.Services.AddScoped<Movibe.Api.WatchlistService>();
builder.Services.AddScoped<Movibe.Api.AuthService>();
builder.Services.AddScoped<Movibe.Api.UserService>();
builder.Services.AddScoped<Movibe.Api.FriendService>();
builder.Services.AddScoped<Movibe.Api.SuggestionService>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT anahtarı bulunamadı. Movibe.Api için kullanıcı gizli dizilerini kontrol et.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Movibe.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "Movibe.Mobile";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

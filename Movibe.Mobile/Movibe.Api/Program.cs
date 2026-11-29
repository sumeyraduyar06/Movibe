using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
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



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

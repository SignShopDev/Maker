using Vinyl.Maker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Vinyl Maker API", Version = "v1" });
});

// CORS pour React
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() 
            ?? ["http://localhost:3000", "http://localhost:5173"];
        
        policy.WithOrigins(origins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Service de fichiers temporaires (Singleton car il maintient un état)
builder.Services.AddSingleton<TempFileService>();

// Service de nettoyage automatique des fichiers expirés
builder.Services.AddHostedService<TempFileCleanupService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS doit être avant les autres middlewares
app.UseCors("ReactApp");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

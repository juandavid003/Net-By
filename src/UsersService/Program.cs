using System.Text.Json.Serialization;
using UsersService.Data;
using UsersService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Almacén en memoria (no hay base de datos real). Debe ser singleton para
// que los datos persistan entre requests mientras el proceso está corriendo.
builder.Services.AddSingleton<UsersDataStore>();

builder.Services.AddScoped<IUserService, UsersService.Services.UserService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

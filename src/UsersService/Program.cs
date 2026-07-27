using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.Models;
using UsersService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<UsersDbContext>(options =>
    options.UseInMemoryDatabase("UsersServiceDb"));

builder.Services.AddScoped<IUserService, UsersService.Services.UserService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

// Seed de usuarios de referencia para poder probar la distribución sin
// depender del sistema externo que realmente los administra.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
    if (!db.Users.Any())
    {
        db.Users.AddRange(
            new User { Username = "user.a" },
            new User { Username = "user.b" },
            new User { Username = "user.c" });
        db.SaveChanges();
    }
}

app.Run();

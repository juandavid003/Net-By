using System.Text.Json.Serialization;
using WorkItemsService.Data;
using WorkItemsService.Services;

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
builder.Services.AddSingleton<WorkItemsDataStore>();

var usersServiceBaseUrl = builder.Configuration["UsersService:BaseUrl"]
    ?? throw new InvalidOperationException("Falta configurar 'UsersService:BaseUrl'.");

builder.Services.AddHttpClient<IUsersApiClient, UsersApiClient>(client =>
{
    client.BaseAddress = new Uri(usersServiceBaseUrl);
});

builder.Services.AddScoped<IDistributionService, DistributionService>();
builder.Services.AddScoped<IWorkItemService, WorkItemService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

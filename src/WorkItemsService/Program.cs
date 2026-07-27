using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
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

builder.Services.AddDbContext<WorkItemsDbContext>(options =>
    options.UseInMemoryDatabase("WorkItemsServiceDb"));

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

using ChatApplication.Bot;
using ChatApplication.Core.Interfaces;
using ChatApplication.Infrastructure.Data;
using ChatApplication.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<ChatDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IMessageService, MessageService>();
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddSingleton<IMessageBrokerService, RabbitMQService>();
builder.Services.AddHttpClient<IStockService, StockService>();

builder.Services.AddHostedService<StockBotWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
    await context.Database.EnsureCreatedAsync();
}

host.Run();

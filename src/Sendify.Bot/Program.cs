using Sendify.Bot;
using Sendify.Infrastructure;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<BotWorker>();

IHost host = builder.Build();
host.Run();

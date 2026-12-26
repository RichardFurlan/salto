using Salto.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqSettings>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<WorkerOptions>(builder.Configuration.GetSection("Worker"));
builder.Services.AddHostedService<ClickWorker>();
builder.Services.AddHostedService<LinkCreationWorker>();

var host = builder.Build();
await host.RunAsync();

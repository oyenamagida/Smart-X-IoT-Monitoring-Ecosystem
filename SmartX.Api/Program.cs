using System.Text.Json.Serialization;
using SmartX.Api.Configuration;
using SmartX.Api.Hubs;
using SmartX.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
.AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// SignalR payloads use string enums too, matching the REST API.
builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// configuration (thresholds, simulator, cors)
builder.Services.Configure<SmartXOptions>(builder.Configuration.GetSection(SmartXOptions.SectionName));
builder.Services.Configure<SimulatorOptions>(builder.Configuration.GetSection(SimulatorOptions.SectionName));

var allowedOrigins = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>()?.AllowedOrigins
                     ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        // SignalR needs AllowCredentials, which cannot be combined with AllowAnyOrigin, so origins are explicit:
        // the configured list plus any localhost port (handy for whichever dev server the frontend runs on).
        .SetIsOriginAllowed(origin =>
            allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
            (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback))
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

// Stateful structures hold their data in private collections, so they MUST be singletons.
builder.Services.AddSingleton<IInMemorySensorStore, InMemorySensorStore>();
builder.Services.AddSingleton<ITelemetryStore, InMemoryTelemetryStore>();
builder.Services.AddSingleton<IDeviceRegistry, DeviceRegistry>();         // Dictionary<string, DeviceState>
builder.Services.AddSingleton<ITimelineStore, TimelineStore>();           // SortedDictionary<DateTime, SensorReading>
builder.Services.AddSingleton<ITelemetryQueue, TelemetryQueue>();         // Queue<T> + PriorityQueue<,>
builder.Services.AddSingleton<IActiveAlertStore, ActiveAlertStore>();     // HashSet<string>
builder.Services.AddSingleton<ICommandStack, CommandStack>();             // Stack<Command>
builder.Services.AddSingleton<IActivityLog, ActivityLog>();
builder.Services.AddSingleton<IPatternEngine, PatternEngine>();
builder.Services.AddSingleton<IRealtimeNotifier, RealtimeNotifier>();
// Stateless, but used by the singleton worker / monitor, so they are singletons as well.
builder.Services.AddSingleton<IInsightService, InsightService>();
builder.Services.AddSingleton<ITelemetryProcessor, TelemetryProcessor>();

// Part 3: AVL tree (one per sensor) and the mesh topology (nodes/edges set once at startup by the seeder).
builder.Services.AddSingleton<ITelemetryTreeStore, TelemetryTreeStore>();
builder.Services.AddSingleton<IMeshGraphStore, MeshGraphStore>();

builder.Services.AddScoped<ISensorService, SensorService>();
builder.Services.AddScoped<ITelemetryService, TelemetryService>();
builder.Services.AddScoped<IDeviceService, DeviceService>();
builder.Services.AddScoped<ICommandService, CommandService>();
builder.Services.AddScoped<ISimulationService, SimulationService>();
builder.Services.AddScoped<IMeshService, MeshService>();

// background work
builder.Services.AddHostedService<TelemetryProcessingWorker>();
builder.Services.AddHostedService<DisconnectMonitor>();
builder.Services.AddHostedService<TelemetrySimulatorService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = new DataSeeder(
        scope.ServiceProvider.GetRequiredService<ISensorService>(),
        scope.ServiceProvider.GetRequiredService<ITelemetryService>(),
        scope.ServiceProvider.GetRequiredService<IActivityLog>(),
        scope.ServiceProvider.GetRequiredService<ITelemetryStore>(),
        scope.ServiceProvider.GetRequiredService<ITimelineStore>(),
        scope.ServiceProvider.GetRequiredService<ITelemetryTreeStore>(),
        scope.ServiceProvider.GetRequiredService<IMeshGraphStore>());

    await seeder.SeedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.MapControllers();
app.MapHub<TelemetryHub>("/hubs/telemetry");
app.Run();

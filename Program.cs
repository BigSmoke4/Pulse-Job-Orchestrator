using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pulse.Modules.Identity;
using Pulse.Modules.Identity.Domain;
using Pulse.Modules.JobManagement;
using Pulse.Modules.Monitoring;
using Pulse.Modules.QueueManagement;
using Pulse.Modules.Scheduling;
using Pulse.Modules.WorkerManagement;
using Pulse.Shared.Data;
using Pulse.Shared.Infrastructure;
using Pulse.Shared.Kernel;
using Serilog;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// ---------- Logging ----------
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// ---------- Database ----------
// Defaults to SQLite for zero-friction local development; docker-compose
// / production sets Pulse:UseSqlServer=true to target the SQL Server
// container instead. Either way, exactly one PulseDbContext, one schema.
var useSqlServer = builder.Configuration.GetValue<bool>("Pulse:UseSqlServer");
builder.Services.AddDbContext<PulseDbContext>(options =>
{
    if (useSqlServer)
        options.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer"));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite") ?? "Data Source=pulse.db");
});

// ---------- Identity ----------
builder.Services
    .AddIdentity<PulseUser, PulseRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<PulseDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});

builder.Services.AddAuthorization();

// ---------- RabbitMQ ----------
var rabbitOptions = new RabbitMqOptions
{
    HostName = builder.Configuration["RabbitMq:HostName"] ?? "localhost",
    Port = builder.Configuration.GetValue<int>("RabbitMq:Port", 5672),
    UserName = builder.Configuration["RabbitMq:UserName"] ?? "guest",
    Password = builder.Configuration["RabbitMq:Password"] ?? "guest",
    VirtualHost = builder.Configuration["RabbitMq:VirtualHost"] ?? "/"
};
builder.Services.AddSingleton(rabbitOptions);
builder.Services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();
builder.Services.AddScoped<IJobQueuePublisher, RabbitMqJobQueuePublisher>();

// ---------- Redis ----------
var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnectionString));
builder.Services.AddScoped<IDistributedLockService, RedisDistributedLockService>();
builder.Services.AddScoped<IIdempotencyService, RedisIdempotencyService>();
builder.Services.AddScoped<IWorkerHeartbeatCache, RedisWorkerHeartbeatCache>();

// ---------- MVC / API ----------
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ---------- Modules ----------
// Every module registers its own services here through the same
// IPulseModule contract - Program.cs never reaches into a module's
// internals directly.
var modules = new IPulseModule[]
{
    new JobManagementModule(),
    new QueueManagementModule(),
    new WorkerManagementModule(),
    new SchedulingModule(),
    new MonitoringModule(),
    new IdentityModule()
};
foreach (var module in modules)
    module.RegisterServices(builder.Services, builder.Configuration);

var app = builder.Build();

// ---------- Migrate + Seed ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PulseDbContext>();

    // The committed Migrations/InitialCreate migration was generated against
    // the SQLite provider (column types "TEXT"/"INTEGER"), so it only applies
    // cleanly when Pulse:UseSqlServer=false. Calling Migrate() against a
    // different provider than the one a migration set was authored for makes
    // EF Core see the live model as "changed" (different column-type
    // annotations) and throw PendingModelChangesWarning, even though nothing
    // in the C# model actually changed.
    //
    // - SQLite (dev/default): use EnsureCreated, same as the integration
    //   tests already do for this provider - no migration history needed
    //   for a disposable local/dev database.
    // - SQL Server (Pulse:UseSqlServer=true): use the real migration set.
    //   NOTE: if you haven't already, generate a SQL Server-specific
    //   migration before relying on this path:
    //     dotnet ef migrations add InitialCreateSqlServer
    //   run with Pulse:UseSqlServer=true (and a reachable SQL Server) so the
    //   generated column types match what will run in production.
    if (useSqlServer)
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

// ---------- Pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();

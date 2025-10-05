using CircuitCentralPOE.Services;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Register typed HttpClient-backed services that require HttpClient + IConfiguration
builder.Services.AddHttpClient<TableService>()
    .AddTypedClient((client, sp) => new TableService(client, sp.GetRequiredService<IConfiguration>()));

builder.Services.AddHttpClient<BlobService>()
    .AddTypedClient((client, sp) => new BlobService(client, sp.GetRequiredService<IConfiguration>()));

// FileShareService registration - only if configuration present
var connectionString = configuration["AzureStorage:ConnectionString"] ?? configuration["AzureStorageConnectionString"];
var fileShareName = configuration["AzureStorage:FileShareName"];
if (!string.IsNullOrWhiteSpace(connectionString) && !string.IsNullOrWhiteSpace(fileShareName))
{
    // Assumes FileShareService exists in your solution - register if you have it.
    builder.Services.AddSingleton<FileShareService>(sp => new FileShareService(connectionString, fileShareName));
}

// Add MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Middleware
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();   // serve wwwroot
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

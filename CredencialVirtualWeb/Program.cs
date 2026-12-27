using CredencialVirtualWeb;
using CredencialVirtualWeb.Services;
using CredencialVirtualWeb.Shared;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

ExcelSheetReader.EnsureEncodingProvider();

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

var clubCfg = builder.Configuration.GetSection("ClubConfig");
var seteos = new Seteos
{
    ClubNombre = clubCfg["ClubNombre"] ?? "Mi Club",
    Base = clubCfg["Base"] ?? string.Empty,
    Auth = clubCfg["Auth"] ?? string.Empty,
    PublicUrl = clubCfg["PublicUrl"] ?? builder.HostEnvironment.BaseAddress,
    MailApiDirectUrl = clubCfg["MailApiDirectUrl"] ?? string.Empty,
    StorageApiKey = clubCfg["StorageApiKey"] ?? string.Empty,
    StorageBucket = clubCfg["StorageBucket"] ?? string.Empty,
    StorageEmail = clubCfg["StorageEmail"] ?? string.Empty,
    StoragePassword = clubCfg["StoragePassword"] ?? string.Empty,
    AdminSeedEmail = clubCfg["AdminSeedEmail"] ?? string.Empty,
    AdminSeedPassword = clubCfg["AdminSeedPassword"] ?? string.Empty
};

builder.Services.AddSingleton(seteos);
builder.Services.AddSingleton<IActividadesServicio, ActividadesServicio>();
builder.Services.AddSingleton<ICategoriasServicio, CategoriasServicio>();
builder.Services.AddSingleton<IEstacionamientosServicio, EstacionamientosServicio>();
builder.Services.AddSingleton<ISociosServicio, SociosServicio>();
builder.Services.AddSingleton<ITokenServicio, TokenServicio>();
builder.Services.AddSingleton<IUsuariosServicio, UsuariosServicio>();
builder.Services.AddSingleton<IVariablesServicio, VariablesServicio>();
builder.Services.AddScoped<IBackupServicio, BackupServicio>();
builder.Services.AddScoped<IMailServicio, MailServicio>();

await builder.Build().RunAsync();

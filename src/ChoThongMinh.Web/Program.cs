using ChoThongMinh.Ui;
using ChoThongMinh.Ui.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress), Timeout = TimeSpan.FromMinutes(5) });
builder.Services.AddScoped<LocalStore>().AddScoped<Api>().AddScoped<Outbox>().AddScoped<Printer>().AddScoped<Toasts>().AddScoped<Cart>().AddScoped<Speaker>().AddScoped<ScaleSwitch>().AddScoped<IScale>(s => s.GetRequiredService<ScaleSwitch>());
await builder.Build().RunAsync();

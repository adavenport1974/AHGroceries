using AHGroceries.Web;
using AHGroceries.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ =>
{
    var client = new HttpClient
    {
        BaseAddress = new Uri(
            "https://luksliystpmrfijqjvfy.supabase.co/rest/v1/")
    };

    client.DefaultRequestHeaders.Add(
        "apikey",
        "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Imx1a3NsaXlzdHBtcmZpanFqdmZ5Iiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTM5MTgyOTIsImV4cCI6MjEwOTQ5NDI5Mn0.pxO6P0ce1IpFbrVpSAAYbwGeivVKMSWPgs9tj9q_xs4");

    client.DefaultRequestHeaders.Add(
        "Authorization",
        "Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Imx1a3NsaXlzdHBtcmZpanFqdmZ5Iiwicm9sZSI6ImFub24iLCJpYXQiOjE3OTM5MTgyOTIsImV4cCI6MjEwOTQ5NDI5Mn0.pxO6P0ce1IpFbrVpSAAYbwGeivVKMSWPgs9tj9q_xs4");

    return client;
});

builder.Services.AddScoped<GroceryService>();
builder.Services.AddScoped<StoreSelectionState>();

await builder.Build().RunAsync();
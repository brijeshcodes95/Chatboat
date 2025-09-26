using Amazon.BedrockRuntime;
using Amazon.BedrockAgentRuntime;
using BedrockMvcApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Register AWS clients
builder.Services.AddSingleton<AmazonBedrockRuntimeClient>();
builder.Services.AddSingleton<AmazonBedrockAgentRuntimeClient>();

// Register service
builder.Services.AddTransient<TheAutoBotService>();

// Add MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TheAutoBot}/{action=Index}/{id?}");

app.Run();

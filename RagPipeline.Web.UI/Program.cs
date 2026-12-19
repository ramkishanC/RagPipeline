using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using RagPipeline.Web.UI.Components;
using RagPipeline.Web.UI.Services;

namespace RagPipeline.Web.UI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

            builder.Services.AddHttpClient("RagApi", client =>
            {
                var baseUrl = builder.Configuration["Api:BaseUrl"]
                    ?? throw new InvalidOperationException("Api:BaseUrl is missing.");

                client.BaseAddress = new Uri(baseUrl);
            });
            builder.Services.AddHttpClient("Keycloak");

            builder.Services.AddAuthorization();
            builder.Services.AddCascadingAuthenticationState();
            builder.Services.AddScoped<ProtectedSessionStorage>();
            builder.Services.AddScoped<ProtectedLocalStorage>();
            builder.Services.AddScoped<TokenAuthenticationStateProvider>();
            builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<TokenAuthenticationStateProvider>());
            builder.Services.AddScoped<KeycloakAuthService>();
            builder.Services.AddScoped<SidebarState>();
            builder.Services.AddScoped<WorkspaceShellState>();
            builder.Services.AddScoped<KnowledgeBaseApiClient>();
            builder.Services.AddScoped<DocumentApiClient>();
            builder.Services.AddScoped<ChatApiClient>();
            builder.Services.AddScoped<ObservabilityApiClient>();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
            app.UseHttpsRedirection();

            app.UseAntiforgery();

            app.MapStaticAssets();
            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            app.Run();
        }
    }
}

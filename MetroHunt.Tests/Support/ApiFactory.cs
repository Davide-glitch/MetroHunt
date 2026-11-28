using System.Net.Http.Headers;
using System.Net.Http.Json;
using MetroHunt.Server.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace MetroHunt.Tests.Support
{
    /// <summary>Hosts the real API in memory, backed by a throwaway SQLite file.</summary>
    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath =
            Path.Combine(Path.GetTempPath(), $"metrohunt-tests-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:Sqlite", $"Data Source={_databasePath}");
        }

        /// <summary>Registers a new career and returns a client that sends its token.</summary>
        public async Task<HttpClient> CreatePlayerClientAsync(string? name = null, string password = "pass1")
        {
            var client = CreateClient();
            var response = await client.PostAsJsonAsync("/api/auth/register-investor", new
            {
                userName = name ?? $"p{Guid.NewGuid():N}"[..12],
                password
            });
            response.EnsureSuccessStatusCode();
            var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
            return client;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            SqliteConnection.ClearAllPools();
            try
            {
                File.Delete(_databasePath);
            }
            catch (IOException)
            {
                // Best effort; it lives in the temp folder.
            }
        }
    }
}

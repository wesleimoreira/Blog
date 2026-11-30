using Blog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Blog.IntegrationTests.Infrastructure
{
    public sealed class IntegrationTestFixture : IAsyncLifetime
    {
        private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
                 .WithPassword("YourStrong@Password")
                 .Build();

        public CustomWebApplicationFactory Factory { get; private set; } = null!;

        public HttpClient Client { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            await _sqlContainer.StartAsync();

            Factory = new CustomWebApplicationFactory(_sqlContainer.GetConnectionString());

            using var scope = Factory.Services.CreateScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<BlogDbContext>();

            await dbContext.Database.MigrateAsync();

            Client = Factory.CreateClient();
        }

        public async Task DisposeAsync()
        {
            Client?.Dispose();

            if (Factory is not null)
                await Factory.DisposeAsync();

            await _sqlContainer.DisposeAsync();
        }
    }
}

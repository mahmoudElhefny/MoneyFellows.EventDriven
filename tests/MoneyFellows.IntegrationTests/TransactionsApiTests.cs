using System.Net;
using System.Net.Http.Json;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MoneyFellows.Transactions.Application.DTOs;
using MoneyFellows.Transactions.Infrastructure.Persistence;

namespace MoneyFellows.IntegrationTests;

public class TransactionsApiTests : IClassFixture<TransactionsWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TransactionsApiTests(TransactionsWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task FullHappyPath_CreateAddItemsSubmit_ShouldSucceed()
    {
        // Step 1: Create transaction
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", new
        {
            Reference = "TXN-HAPPY-001",
            Currency = "EGP"
        });

        var createBody = await createResponse.Content.ReadAsStringAsync();
        Assert.True(createResponse.IsSuccessStatusCode,
            $"Create failed with {createResponse.StatusCode}: {createBody}");

        var transaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);
        Assert.Equal("Draft", transaction.Status);

        // Step 2: Add first item
        var addItemResponse = await _client.PostAsJsonAsync(
            $"/api/transactions/{transaction.Id}/items",
            new { Description = "Monthly Subscription", Amount = 150.00, Quantity = 2 });

        var addBody = await addItemResponse.Content.ReadAsStringAsync();
        Assert.True(addItemResponse.IsSuccessStatusCode,
            $"AddItem failed with {addItemResponse.StatusCode}: {addBody}");

        // Step 3: Add second item
        var addItem2Response = await _client.PostAsJsonAsync(
            $"/api/transactions/{transaction.Id}/items",
            new { Description = "Processing Fee", Amount = 25.00, Quantity = 1 });

        Assert.True(addItem2Response.IsSuccessStatusCode);

        // Step 4: Submit transaction
        var submitResponse = await _client.PostAsync(
            $"/api/transactions/{transaction.Id}/submit", null);

        var submitBody = await submitResponse.Content.ReadAsStringAsync();
        Assert.True(submitResponse.IsSuccessStatusCode,
            $"Submit failed with {submitResponse.StatusCode}: {submitBody}");

        var submittedTransaction = System.Text.Json.JsonSerializer.Deserialize<TransactionDto>(
            submitBody, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(submittedTransaction);
        Assert.Equal("Submitted", submittedTransaction.Status);

        // Step 5: Verify via GET
        var getResponse = await _client.GetAsync($"/api/transactions/{transaction.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task CreateTransaction_WithInvalidData_ShouldReturnBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/transactions", new
        {
            Reference = "",
            Currency = "EGP"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SubmitTransaction_WithNoItems_ShouldReturnBadRequest()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", new
        {
            Reference = "TXN-NO-ITEMS-TEST",
            Currency = "EGP"
        });

        Assert.True(createResponse.IsSuccessStatusCode);
        var transaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);

        var submitResponse = await _client.PostAsync(
            $"/api/transactions/{transaction.Id}/submit", null);
        Assert.Equal(HttpStatusCode.BadRequest, submitResponse.StatusCode);
    }

    [Fact]
    public async Task CancelTransaction_WhenDraft_ShouldSucceed()
    {
        var createResponse = await _client.PostAsJsonAsync("/api/transactions", new
        {
            Reference = "TXN-CANCEL-TEST",
            Currency = "EGP"
        });

        Assert.True(createResponse.IsSuccessStatusCode);
        var transaction = await createResponse.Content.ReadFromJsonAsync<TransactionDto>();
        Assert.NotNull(transaction);

        var cancelResponse = await _client.PostAsJsonAsync(
            $"/api/transactions/{transaction.Id}/cancel",
            new { Reason = "Changed my mind" });

        var cancelBody = await cancelResponse.Content.ReadAsStringAsync();
        Assert.True(cancelResponse.IsSuccessStatusCode,
            $"Cancel failed with {cancelResponse.StatusCode}: {cancelBody}");
    }

    [Fact]
    public async Task GetTransaction_WithNonExistentId_ShouldReturnNotFound()
    {
        var response = await _client.GetAsync($"/api/transactions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnHealthy()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public class TransactionsWebApplicationFactory : WebApplicationFactory<MoneyFellows.Transactions.Api.Program>
{
    private static readonly string DbName = $"TransactionsTestDb_{Guid.NewGuid()}";
    private static readonly InMemoryDatabaseRoot DatabaseRoot = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove all registrations that reference TransactionsDbContext,
            // including internal IDbContextOptionsConfiguration<T> delegates
            var descriptorsToRemove = services
                .Where(d =>
                    d.ServiceType.FullName?.Contains("TransactionsDbContext") == true ||
                    d.ServiceType.FullName?.Contains("DbContextOptions") == true ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ImplementationType?.FullName?.Contains("Interceptor") == true ||
                    d.ImplementationType?.FullName?.Contains("DomainEventDispatcher") == true ||
                    d.ImplementationType?.Name == "OutboxProcessor")
                .ToList();

            foreach (var d in descriptorsToRemove)
                services.Remove(d);

            // Register InMemory DbContext (no interceptors)
            services.AddScoped(_ =>
            {
                var optionsBuilder = new DbContextOptionsBuilder<TransactionsDbContext>();
                optionsBuilder.UseInMemoryDatabase(DbName, DatabaseRoot);
                return new TransactionsDbContext(optionsBuilder.Options);
            });

            services.RemoveAll<MoneyFellows.Shared.Kernel.IUnitOfWork>();
            services.AddScoped<MoneyFellows.Shared.Kernel.IUnitOfWork>(
                sp => sp.GetRequiredService<TransactionsDbContext>());

            services.AddMassTransitTestHarness();
        });

        builder.UseEnvironment("Testing");
    }
}

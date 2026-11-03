using Testcontainers.MySql;

namespace ExpenseClassifier.IntegrationTests;

[SetUpFixture]
public sealed class MySqlEnvironment
{
    private const string MySqlImage = "mysql:8.4";

    private static MySqlContainer? _container;

    public static string ConnectionString =>
        _container?.GetConnectionString() ?? throw new InvalidOperationException("The MySQL container has not been started.");

    [OneTimeSetUp]
    public async Task StartContainerAsync()
    {
        _container = new MySqlBuilder(MySqlImage)
            .WithDatabase("expense_classifier")
            .WithUsername("expense_app")
            .WithPassword("expense_app")
            .Build();

        await _container.StartAsync();
    }

    [OneTimeTearDown]
    public async Task StopContainerAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

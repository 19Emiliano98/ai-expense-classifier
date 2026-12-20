using ExpenseClassifier.Web.Api;
using Microsoft.Extensions.DependencyInjection;

namespace ExpenseClassifier.Web.Tests;

public abstract class ComponentTestBase
{
    protected BunitContext Context { get; private set; } = null!;

    protected IExpenseApiClient Api { get; private set; } = null!;

    [SetUp]
    public void SetUpContext()
    {
        Context = new BunitContext();
        Context.JSInterop.Mode = JSRuntimeMode.Loose;
        Api = Substitute.For<IExpenseApiClient>();
        Context.Services.AddSingleton(Api);
    }

    [TearDown]
    public async Task TearDownContextAsync() => await Context.DisposeAsync();
}

using ExpenseClassifier.Web.Api;
using Microsoft.AspNetCore.Components;

namespace ExpenseClassifier.Web.Components;

public abstract class ApiComponentBase : ComponentBase, IDisposable
{
    private readonly CancellationTokenSource _disposal = new();

    [Inject]
    protected IExpenseApiClient Api { get; set; } = null!;

    protected ApiError? Error { get; private set; }

    protected bool IsBusy { get; private set; }

    protected async Task RunAsync(Func<CancellationToken, Task> action)
    {
        Error = null;
        IsBusy = true;

        try
        {
            await action(_disposal.Token);
        }
        catch (Exception exception) when (!_disposal.IsCancellationRequested)
        {
            Error = ApiError.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _disposal.Cancel();
            _disposal.Dispose();
        }
    }
}

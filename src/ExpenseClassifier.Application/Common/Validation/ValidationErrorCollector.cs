using ExpenseClassifier.Application.Common.Exceptions;

namespace ExpenseClassifier.Application.Common.Validation;

internal sealed class ValidationErrorCollector
{
    private readonly Dictionary<string, List<string>> _errors = [];

    public ValidationErrorCollector AddIf(bool condition, string propertyName, string errorMessage)
    {
        if (condition)
        {
            Add(propertyName, errorMessage);
        }

        return this;
    }

    public void ThrowIfAny()
    {
        if (_errors.Count > 0)
        {
            throw new RequestValidationException(_errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray()));
        }
    }

    private void Add(string propertyName, string errorMessage)
    {
        if (!_errors.TryGetValue(propertyName, out var messages))
        {
            messages = [];
            _errors[propertyName] = messages;
        }

        messages.Add(errorMessage);
    }
}

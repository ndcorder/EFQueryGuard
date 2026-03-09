using Microsoft.CodeAnalysis.Testing;

namespace EFQueryGuard.Tests.Verifiers;

public sealed class CustomVerifier : IVerifier
{
    public CustomVerifier() { }

    public IVerifier PushContext(string context) => this;

    public void CreateMessage(string message) { }

    public void Equal<T>(T expected, T actual, string? message = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Xunit.Sdk.XunitException(
                $"Expected: {expected}\nActual: {actual}" +
                (message != null ? $"\n{message}" : ""));
        }
    }

    public void True(
        [System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool assert,
        string? message = null)
    {
        if (!assert)
        {
            throw new Xunit.Sdk.XunitException(message ?? "Expected true but was false");
        }
    }

    public void False(
        [System.Diagnostics.CodeAnalysis.DoesNotReturnIf(true)] bool assert,
        string? message = null)
    {
        if (assert)
        {
            throw new Xunit.Sdk.XunitException(message ?? "Expected false but was true");
        }
    }

    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    public void Fail(string? message = null)
    {
        throw new Xunit.Sdk.XunitException(message ?? "Test failed");
    }

    public void LanguageIsSupported(string language) { }

    public void NotEmpty<T>(string collectionName, IEnumerable<T> collection)
    {
        using var enumerator = collection.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            throw new Xunit.Sdk.XunitException($"Expected '{collectionName}' to be non-empty");
        }
    }

    public void SequenceEqual<T>(IEnumerable<T> expected, IEnumerable<T> actual, IEqualityComparer<T>? equalityComparer = null, string? message = null)
    {
        var comparer = equalityComparer ?? EqualityComparer<T>.Default;
        var expectedList = expected.ToList();
        var actualList = actual.ToList();

        if (expectedList.Count != actualList.Count || !expectedList.Zip(actualList).All(pair => comparer.Equals(pair.First, pair.Second)))
        {
            throw new Xunit.Sdk.XunitException(
                $"Sequence not equal.\nExpected: [{string.Join(", ", expectedList)}]\nActual: [{string.Join(", ", actualList)}]" +
                (message != null ? $"\n{message}" : ""));
        }
    }

    public void Empty<T>(string collectionName, IEnumerable<T> collection)
    {
        using var enumerator = collection.GetEnumerator();
        if (enumerator.MoveNext())
        {
            throw new Xunit.Sdk.XunitException($"Expected '{collectionName}' to be empty");
        }
    }
}

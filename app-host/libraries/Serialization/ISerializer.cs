namespace Serialization;

using Messages.Contracts;

public interface ISerializer {
    Result<T> From<T, TFormat>(object? content, Func<Type, bool>? accepts = null) where TFormat : IFormat;

    object To<T, TFormat>(T value) where TFormat : IFormat;

    Result<Type> Find<T>(string? key, Func<Type, bool>? accepts = null);
}

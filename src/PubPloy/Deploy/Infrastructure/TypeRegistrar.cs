using Spectre.Console.Cli;

namespace Deploy.Infrastructure;

public sealed class TypeRegistrar(IServiceProvider provider) : ITypeRegistrar
{
    public ITypeResolver Build()
    {
        return new TypeResolver(provider);
    }

    public void Register(Type service, Type implementation)
    {
        // Not needed when using existing DI container
    }

    public void RegisterInstance(Type service, object implementation)
    {
        // Not needed when using existing DI container
    }

    public void RegisterLazy(Type service, Func<object> factory)
    {
        // Not needed when using existing DI container
    }
}

public sealed class TypeResolver : ITypeResolver
{
    private readonly IServiceProvider _provider;

    public TypeResolver(IServiceProvider provider)
    {
        _provider = provider;
    }

    public object? Resolve(Type? type)
    {
        if (type == null)
        {
            return null;
        }

        return _provider.GetService(type);
    }

    public void Dispose()
    {
        // IServiceProvider disposal is handled by the host
    }
}

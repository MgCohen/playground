using BlockStore.Features.Collections.Domain;
using BlockStore.Features.Collections.PropertyTypes;
using BlockStore.Features.Documents.BlockTypes;
using BlockStore.Features.Documents.Domain;
using BlockStore.Features.Templates.Domain;
using BlockStore.Plugins.Messages;
using BlockStore.Plugins.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace BlockStore.App;

public static class BlockStoreServices
{
    /// <summary>
    /// Adds the store with the in-memory backend and all built-in types.
    /// To extend it, add more <see cref="IBlockType"/>, <see cref="IPropertyType"/>, <see cref="ITemplateFunction"/>
    /// or <see cref="IChangeObserver"/> services. To change the backend, replace <c>IRepository&lt;&gt;</c>.
    /// </summary>
    public static IServiceCollection AddBlockStore(this IServiceCollection services)
    {
        services.AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>));
        services.AddSingleton(TimeProvider.System);

        foreach (var type in TextBlockType.Builtin)
        {
            services.AddSingleton<IBlockType>(new TextBlockType(type));
        }

        services.AddSingleton<IBlockType, ViewBlockType>();

        services.AddSingleton<IPropertyType, TextPropertyType>();
        services.AddSingleton<IPropertyType, NumberPropertyType>();
        services.AddSingleton<IPropertyType, CheckboxPropertyType>();
        services.AddSingleton<IPropertyType, SelectPropertyType>();
        services.AddSingleton<IPropertyType, RelationPropertyType>();

        services.AddSingleton<ITemplateFunction, TitleFunction>();
        services.AddSingleton<ITemplateFunction, TodayFunction>();
        services.AddSingleton<ITemplateFunction, InputFunction>();

        services.AddSingleton<ChangeLog>();
        services.AddSingleton<IChangeObserver>(s => s.GetRequiredService<ChangeLog>());

        services.AddSingleton<BlockTypeRegistry>();
        services.AddSingleton<PropertyTypeRegistry>();
        services.AddSingleton<Placeholders>();
        services.AddSingleton<ChangeFeed>();
        services.AddSingleton<KeyAllocator>();
        services.AddTransient<BlockTree>();
        services.AddTransient<DocumentResolver>();

        return services.AddHandlers(typeof(BlockStoreServices).Assembly);
    }
}

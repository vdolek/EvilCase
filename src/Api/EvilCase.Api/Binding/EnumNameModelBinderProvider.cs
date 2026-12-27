using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilCase.Api.Binding;

/// <summary>
/// Binds an enum outside the body by its member name; the wrapped framework binder takes its number too.
/// </summary>
internal sealed class EnumNameModelBinderProvider(IModelBinderProvider enums) : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var binder = enums.GetBinder(context);

        return binder is null ? null : new EnumNameModelBinder(context.Metadata.UnderlyingOrModelType, binder);
    }
}

using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilCase.Api.Binding;

internal sealed class EnumNameModelBinder(Type enumType, IModelBinder enumBinder) : IModelBinder
{
    private readonly string[] names = Enum.GetNames(enumType);

    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrEmpty(value) || this.names.Contains(value, StringComparer.Ordinal))
        {
            await enumBinder.BindModelAsync(bindingContext);
            return;
        }

        var metadata = bindingContext.ModelMetadata;
        var message = metadata.ModelBindingMessageProvider.AttemptedValueIsInvalidAccessor(value, metadata.GetDisplayName());
        bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, message);
    }
}

using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Ai;

namespace EvilBrains.EvilCase.Business.Files.Text;

internal static class FileTextModels
{
    /// <summary>
    /// The item with the name of its model for the stored id; the id stays where the application offers the model no more.
    /// </summary>
    public static FileTextVersionItem WithModelName(this FileTextVersionItem item, IAiGateway gateway)
    {
        return item.Model is { } id && gateway.GetOffer(AiDefaults.Provider).FindModel(id) is { } model ? item with { Model = model.Name } : item;
    }
}

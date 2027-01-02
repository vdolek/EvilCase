using EvilBrains.EvilCase.Business.Files.Text;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Files.Text;

internal static class TestFileTextSettings
{
    public static readonly IOptions<FileTextSettings> Default = Options.Create(new FileTextSettings());
}

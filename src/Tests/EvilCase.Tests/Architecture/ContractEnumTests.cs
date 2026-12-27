using System.Text.Json;
using EvilBrains.EvilCase.Domain.Cases;

namespace EvilBrains.EvilCase.Tests.Architecture;

public class ContractEnumTests
{
    [Test]
    public void EveryContractAndDomainEnumTravelsInJsonByName()
    {
        var enums = WireEnums();

        Assert.That(enums, Is.Not.Empty, "the contract carries enums at all, or this test passes vacuously");

        using (Assert.EnterMultipleScope())
        {
            foreach (var type in enums)
            {
                var member = Enum.GetValues(type).GetValue(0);

                Assert.That(
                    JsonSerializer.Serialize(member, type, JsonSerializerOptions.Web),
                    Is.EqualTo($"\"{member}\""),
                    $"{type.Name}: an enum is written as its member name");
                Assert.That(
                    () => JsonSerializer.Deserialize("0", type, JsonSerializerOptions.Web),
                    Throws.TypeOf<JsonException>(),
                    $"{type.Name}: a number is not read as an enum");

                var names = Enum.GetNames(type);

                Assert.That(
                    () => JsonSerializer.Deserialize($"\"{names[0]},{names[^1]}\"", type, JsonSerializerOptions.Web),
                    Throws.TypeOf<JsonException>(),
                    $"{type.Name}: a list of names is not read as an enum");
                Assert.That(
                    () => JsonSerializer.Deserialize($"\"{names[0].ToUpperInvariant()}\"", type, JsonSerializerOptions.Web),
                    Throws.TypeOf<JsonException>(),
                    $"{type.Name}: a name in another letter case is not read as an enum");
                Assert.That(
                    () => JsonSerializer.Deserialize($"{{\"{names[0].ToUpperInvariant()}\":0}}", typeof(Dictionary<,>).MakeGenericType(type, typeof(int)), JsonSerializerOptions.Web),
                    Throws.TypeOf<JsonException>(),
                    $"{type.Name}: a property name in another letter case is not read as an enum");
            }
        }
    }

    private static IReadOnlyList<Type> WireEnums()
    {
        return
        [
            .. new[] { typeof(Api.Contract.Cases.CaseListItem).Assembly, typeof(CaseStatus).Assembly }
                .SelectMany(static assembly => assembly.GetExportedTypes())
                .Where(static type => type.IsEnum),
        ];
    }
}

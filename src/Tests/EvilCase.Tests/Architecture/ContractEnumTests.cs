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

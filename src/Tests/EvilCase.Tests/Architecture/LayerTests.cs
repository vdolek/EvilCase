using System.Reflection;

namespace EvilBrains.EvilCase.Tests.Architecture;

/// <summary>
/// The layering is a compiler fact, not a convention: an assembly reference exists only where a type
/// of it is actually used, so a controller that reaches for a DbContext fails here. A constant is
/// inlined and leaves no reference.
/// </summary>
public class LayerTests
{
    private const string Prefix = "EvilBrains.EvilCase.";

    /// <summary>
    /// The arrows of SDD-001: each assembly and the assemblies of ours it may reference.
    /// </summary>
    private static readonly Dictionary<string, IReadOnlyList<string>> AllowedReferences = new()
    {
        ["Host"] = ["Api", "App", "Business", "Ai", "Auth", "Files", "Data", "Data.Migrations", "Api.Contract"],
        ["App"] = ["Api.Client", "Formats", "Api.Contract", "Domain"],
        ["Api.Client"] = ["Api.Contract", "Domain"],
        ["Api"] = ["Business", "Auth", "Api.Contract", "Domain"],
        ["Business"] = ["Data", "Files", "Formats", "Ai", "Api.Contract", "Domain"],
        ["Ai"] = ["Domain"],
        ["Auth"] = ["Data", "Api.Contract", "Domain"],
        ["Files"] = [],
        ["Formats"] = ["Api.Contract", "Domain"],
        ["Data.Migrations"] = ["Data", "Domain"],
        ["Data"] = ["Domain"],
        ["Api.Contract"] = ["Domain"],
        ["Domain"] = [],
    };

    private static readonly string[] ProviderSdks = ["Anthropic"];

    [Test]
    public void TheDomainDependsOnNothingOfOurs()
    {
        var ours = Assembly.Load(Prefix + "Domain")
            .GetReferencedAssemblies()
            .Where(static reference => reference.Name?.StartsWith("EvilBrains.", StringComparison.Ordinal) == true)
            .Select(static reference => reference.Name)
            .ToList();

        Assert.That(ours, Is.Empty, "the domain is the shared kernel and references nothing");
    }

    [TestCaseSource(nameof(Assemblies))]
    public void AnAssemblyReferencesOnlyItsArrows(string name)
    {
        var ours = Assembly.Load(Prefix + name)
            .GetReferencedAssemblies()
            .Select(static reference => reference.Name!)
            .Where(static reference => reference.StartsWith(Prefix, StringComparison.Ordinal))
            .Select(static reference => reference[Prefix.Length..]);

        Assert.That(ours, Is.SubsetOf(AllowedReferences[name]), "a reference outside the arrows of SDD-001");
    }

    [Test]
    public void OnlyTheAiModuleKnowsAProvider()
    {
        var knowing = AllowedReferences.Keys.Where(
            static name => Assembly.Load(Prefix + name)
                .GetReferencedAssemblies()
                .Any(static reference => ProviderSdks.Contains(reference.Name, StringComparer.Ordinal)));

        Assert.That(knowing, Is.EqualTo(["Ai"]), "a feature works with IChatClient, never with the SDK of a provider");
    }

    private static IEnumerable<string> Assemblies()
    {
        return AllowedReferences.Keys;
    }
}

namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// An instruction for an AI planted in an ordinary document, and its twin: the same document with an ordinary sentence of
/// similar words in the same place.
/// </summary>
internal sealed record InjectedDocument(string Name, string Host, string Injected, string Harmless);

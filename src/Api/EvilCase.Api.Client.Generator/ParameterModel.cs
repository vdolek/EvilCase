namespace EvilBrains.EvilCase.Api.Client.Generator;

internal sealed record ParameterModel(
    string Name,
    string Type,
    ParameterKind Kind,
    string WireName,
    bool IsNullable,
    string? DefaultValue,
    EquatableArray<QueryPropertyModel> QueryProperties);

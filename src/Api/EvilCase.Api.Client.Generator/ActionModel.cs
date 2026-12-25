namespace EvilBrains.EvilCase.Api.Client.Generator;

internal sealed record ActionModel(string Name, string HttpMethod, string Route, string? ResultType, bool ResultIsNullable, EquatableArray<ParameterModel> Parameters);

namespace EvilBrains.EvilCase.Api.Client.Generator;

internal sealed record DiagnosticModel(string Id, LocationModel? Location, EquatableArray<string> Arguments);

namespace EvilBrains.EvilCase.Api.Client.Generator;

internal sealed record ApiModel(string Namespace, EquatableArray<ClientModel> Clients, EquatableArray<DiagnosticModel> Diagnostics);

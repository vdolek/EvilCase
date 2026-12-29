using EvilBrains.EvilCase.Api.Contract.Ai;

namespace EvilBrains.EvilCase.Business.Ai;

public readonly union AiConnectionTestResult(AiConnectionTestResponse, AiConnectionTestFailure);

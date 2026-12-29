namespace EvilBrains.EvilCase.Domain.Ai;

public static class AiCap
{
    private const decimal WarningShare = 0.8m;

    public static AiCapState State(decimal spent, decimal cap)
    {
        if (spent >= cap)
            return AiCapState.Reached;

        return spent >= cap * WarningShare ? AiCapState.Warning : AiCapState.Free;
    }
}

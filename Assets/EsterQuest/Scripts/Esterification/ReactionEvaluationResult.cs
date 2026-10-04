public enum ReactionEvaluationStatus
{
    InvalidSetup,
    Incomplete,
    Incorrect,
    Produced,
    AlreadyProduced,
    HeaterTurnedOff,
    Correct,
    AlreadySolved
}

public readonly struct ReactionEvaluationResult
{
    public ReactionEvaluationStatus Status { get; }
    public string MistakeKey { get; }
    public string Message { get; }

    public ReactionEvaluationResult(
        ReactionEvaluationStatus status,
        string message,
        string mistakeKey = "")
    {
        Status = status;
        Message = message ?? string.Empty;
        MistakeKey = mistakeKey ?? string.Empty;
    }
}

namespace LabLend2.BLL.Services;

public enum RuleError { Invalid, Missing, Conflict }
public sealed class RuleException(RuleError error, string message) : Exception(message)
{
    public RuleError Error { get; } = error;
}

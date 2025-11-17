namespace BuildingBlocks.Common.Exceptions;

/// <summary>
/// Exception thrown when a business rule is violated
/// </summary>
public class BusinessRuleException : DomainException
{
    public string RuleName { get; }

    public BusinessRuleException(string ruleName, string message)
        : base(message, "BUSINESS_RULE_VIOLATION")
    {
        RuleName = ruleName;
    }

    public BusinessRuleException(string ruleName, string message, Exception innerException)
        : base(message, innerException, "BUSINESS_RULE_VIOLATION")
    {
        RuleName = ruleName;
    }
}

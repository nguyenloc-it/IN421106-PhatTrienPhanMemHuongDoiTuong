namespace FreshFruitMS.Domain.Exceptions;

public sealed class NegativeMarginConfirmationRequiredException : DomainException
{
    public NegativeMarginConfirmationRequiredException(decimal averageCost)
        : base("The configured sale price is below the current weighted average cost. Confirm the negative margin to continue.")
    {
        AverageCost = averageCost;
    }

    public decimal AverageCost { get; }
}

namespace Expenses.Application.Features.Budget.Queries.GetBudget;

/// <summary>
/// One step of a limit's amounts: the amount that applies from <paramref name="From"/> (the first day of a month, or
/// of a quarter for a quarterly limit) until the next step.
/// </summary>
public sealed record AmountStepItem(DateOnly From, decimal Amount);

using Expenses.Contracts;
using Gifts.Contracts;
using Notifications.Domain.Deliveries;
using Notifications.Domain.Schedule;
using Shopping.Contracts;
using Todos.Contracts;

namespace Notifications.Application.Digests.Planning;

/// <summary>Reads, through the other modules' contracts, only what the due digests need.</summary>
public sealed class DigestInputsReader(ITodosDigest todos, IGiftsDigest gifts, IShoppingDigest shopping, IExpensesDigest expenses)
{
    /// <summary>A gift is reminded of from this many days before its buy-by date.</summary>
    public const int GiftReminderDays = 14;

    public async Task<DigestInputs> ReadAsync(IReadOnlyCollection<DueSlot> slots, DateOnly today, CancellationToken cancellationToken)
    {
        bool Due(DigestKind kind) => slots.Any(s => s.Kind == kind);
        var week = Slot(slots, DigestKind.ExpensesWeek);
        var month = Slot(slots, DigestKind.ExpensesMonth);

        return new DigestInputs(
            Todos: Due(DigestKind.TodosMorning) || Due(DigestKind.TodosCommon) ? await todos.ListActiveAsync(cancellationToken) : null,
            Gifts: Due(DigestKind.GiftReminder)
                ? await gifts.ListPurchasesDueAsync(today, today.AddDays(GiftReminderDays), cancellationToken)
                : null,
            Shopping: Due(DigestKind.ShoppingEvening) ? await shopping.ListNeededAsync(cancellationToken) : null,
            Week: week is { } w ? await expenses.GetPeriodAsync(w.From, w.To, cancellationToken) : null,
            WeekMonth: week is { } wm ? await expenses.GetMonthAsync(wm.To.Year, wm.To.Month, cancellationToken) : null,
            Month: month is { } m ? await expenses.GetMonthAsync(m.From.Year, m.From.Month, cancellationToken) : null);
    }

    /// <summary>The due slot of <paramref name="kind"/>, or null when it is not due.</summary>
    private static DueSlot? Slot(IEnumerable<DueSlot> slots, DigestKind kind) =>
        slots.Where(s => s.Kind == kind).Select(s => (DueSlot?)s).FirstOrDefault();
}

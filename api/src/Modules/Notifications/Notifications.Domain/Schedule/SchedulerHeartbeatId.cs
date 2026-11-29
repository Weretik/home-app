namespace Notifications.Domain.Schedule;

/// <summary>
/// The id of the one <see cref="SchedulerHeartbeat"/> row (<see cref="SchedulerHeartbeat.SingletonId"/>); stored as the
/// plain <c>uuid</c> column by <c>TypedIdConventions</c>.
/// </summary>
public readonly record struct SchedulerHeartbeatId(Guid Value) : IComparable<SchedulerHeartbeatId>
{
    public int CompareTo(SchedulerHeartbeatId other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString();
}

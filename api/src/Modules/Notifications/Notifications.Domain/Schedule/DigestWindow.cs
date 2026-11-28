using Notifications.Domain.Deliveries;

namespace Notifications.Domain.Schedule;

/// <summary>One line of the schedule as the site shows it: the kind, what it is and when it comes (Ukrainian).</summary>
public readonly record struct DigestWindow(DigestKind Kind, string Title, string When);

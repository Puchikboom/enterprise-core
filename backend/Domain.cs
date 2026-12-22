namespace EnterpriseCore;

public record CreateRequest(string Title, decimal Amount);
public record MoveRequest(string Target, int Version);
public record Purchase(Guid Id, string Title, decimal Amount, string Status, int Version);
public record AuditEvent(string FromStatus, string ToStatus, int Version, DateTime OccurredAt);

public static class Workflow
{
    public static bool Valid(CreateRequest? input) =>
        input is not null && !string.IsNullOrWhiteSpace(input.Title)
        && input.Title.Trim().Length <= 150 && input.Amount > 0 && input.Amount <= 1_000_000m
        && decimal.Round(input.Amount, 2) == input.Amount;
    public static bool CanMove(string from, string to) => (from, to) switch
    {
        ("draft", "submitted") => true,
        ("submitted", "approved") => true,
        ("submitted", "rejected") => true,
        _ => false
    };
}

namespace Platform.Domain.Enums;

public enum EmailOutboxStatus
{
    Queued,
    Sending,
    Sent,
    Failed
}

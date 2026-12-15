namespace Platform.Application.Common.Interfaces;

public interface IClock
{
    DateTime UtcNow { get; }
}

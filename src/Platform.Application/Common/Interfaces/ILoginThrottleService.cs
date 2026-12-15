namespace Platform.Application.Common.Interfaces;

public interface ILoginThrottleService
{
    bool IsBlocked(string ipAddress, string normalizedEmail);
    void RecordFailure(string ipAddress, string normalizedEmail);
    void Reset(string ipAddress, string normalizedEmail);
}

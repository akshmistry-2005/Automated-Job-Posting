namespace Platform.Application.Common.Interfaces;

public interface IApplyRateLimiter
{
    bool TryConsume(string ipAddress);
}

using System.Text.Json.Serialization;

namespace Platform.Application.Common.Models;

public sealed record ApiErrorResponse(ApiErrorDetail Error);

public sealed record ApiErrorDetail(
    string Code,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Fields = null);

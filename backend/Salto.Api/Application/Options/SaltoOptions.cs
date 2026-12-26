namespace Salto.Api.Application.Options;

public sealed class SaltoOptions
{
    public const string SectionName = "Salto";

    public string PublicBaseUrl { get; init; } = "http://localhost:8080";
    public int LinkTtlDays { get; init; } = 365;
}

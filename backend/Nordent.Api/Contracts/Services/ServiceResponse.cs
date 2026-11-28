namespace Nordent.Api.Contracts.Services;

// Сохраняет публичный контракт каталога независимым от структуры хранения услуги.
public sealed record ServiceResponse(
    Guid Id,
    string Name,
    decimal Price,
    bool IsStartingPrice,
    int DurationMinutes);

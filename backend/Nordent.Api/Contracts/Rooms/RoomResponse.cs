namespace Nordent.Api.Contracts.Rooms;

// Публичное представление активного кабинета клиники.
public sealed record RoomResponse(Guid Id, string Name);

namespace OnePortal.Contract.Services.V1.Travel.Catalog;

using OnePortal.Contract.Abstractions.Message;

public sealed record SearchToursQuery(string? Search, string? Region, string? Mode, DateOnly? From, DateOnly? To, int Guests, int Page, int Size) : IQuery<object>;
public sealed record GetTourQuery(string Slug) : IQuery<object>;
public sealed record GetAvailabilityQuery(Guid DepartureId, int Guests) : IQuery<object>;

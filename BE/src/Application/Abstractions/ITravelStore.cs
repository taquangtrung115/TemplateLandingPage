namespace OnePortal.Application.Abstractions;

using System.Text.Json;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Payments;
using OnePortal.Contract.Services.V1.Travel.Support;
using OnePortal.Contract.Services.V1.Travel.Operations;

public interface ITravelStore
{
    Task<Result<object>> SearchAsync(SearchToursQuery filter, CancellationToken cancellationToken);
    Task<Result<object>> GetTourAsync(string slug, CancellationToken cancellationToken);
    Task<Result<object>> GetAvailabilityAsync(Guid departureId, int guests, CancellationToken cancellationToken);
    Task<Result<object>> HoldAsync(HoldBookingInput input, CancellationToken cancellationToken);
    Task<Result<object>> CancelAsync(TravelAccess input, CancellationToken cancellationToken);
    Task<Result<object>> TrackAsync(TravelAccess input, CancellationToken cancellationToken);
    Task<Result<object>> StartPaymentAsync(TravelPaymentInput input, CancellationToken cancellationToken);
    Task<Result<object>> ReceivePaymentAsync(string provider, JsonElement payload, CancellationToken cancellationToken);
    Task<Result<object>> CreateTicketAsync(TravelTicketInput input, CancellationToken cancellationToken);
    Task<Result<object>> ReplyTicketAsync(Guid id, TravelTicketReply input, CancellationToken cancellationToken);
    Task<Result<object>> SaveSettingsAsync(TravelSettingsInput input, CancellationToken cancellationToken);
    Task<Result<object>> GetSettingsAsync(CancellationToken cancellationToken);
    Task<Result<object>> TrackTicketAsync(TravelAccess input, CancellationToken cancellationToken);
    Task<Result<object>> SaveTourAsync(Guid? id, TourInput input, CancellationToken cancellationToken);
    Task<Result<object>> SaveGuideAsync(Guid? id, TravelGuideInput input, CancellationToken cancellationToken);
    Task<Result<object>> SaveDepartureAsync(Guid? id, TravelDepartureInput input, CancellationToken cancellationToken);
    Task<Result<object>> SaveBlockAsync(TravelGuideBlockInput input, CancellationToken cancellationToken);
    Task<Result<object>> RemoveBlockAsync(Guid id, CancellationToken cancellationToken);
    Task<Result<object>> CancelConfirmedBookingAsync(Guid id, CancelConfirmedBookingInput input, CancellationToken ct);
    Task<Result<object>> ReviewPaymentAsync(Guid id, TravelPaymentReview input, CancellationToken cancellationToken);
    Task<Result<object>> GetOperationsAsync(string section, int page, bool includePageInfo, CancellationToken cancellationToken);
    Task<Result<object>> GetScheduleAsync(Guid guideId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
    Task<Result<object>> GetDepartureReadinessAsync(int days, int page, CancellationToken cancellationToken);
    Task<Result<object>> GetManifestAsync(Guid departureId, CancellationToken cancellationToken);
}

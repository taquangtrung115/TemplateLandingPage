namespace OnePortal.Contract.Services.V1.Travel.Payments;

using OnePortal.Contract.Abstractions.Message;
using System.Text.Json;

public sealed record StartTravelPaymentCommand(TravelPaymentInput Input) : ICommand<object>;
public sealed record ReceiveTravelPaymentCommand(string Provider, JsonElement Payload) : ICommand<object>;

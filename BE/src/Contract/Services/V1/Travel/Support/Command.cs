namespace OnePortal.Contract.Services.V1.Travel.Support;

using OnePortal.Contract.Abstractions.Message;

public sealed record CreateTravelTicketCommand(TravelTicketInput Input) : ICommand<object>;
public sealed record ReplyTravelTicketCommand(Guid Id, TravelTicketReply Input) : ICommand<object>;
public sealed record SaveTravelSettingsCommand(TravelSettingsInput Input) : ICommand<object>;

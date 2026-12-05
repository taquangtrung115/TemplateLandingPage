namespace OnePortal.Contract.Services.V1.Reelmark.Content;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetReelmarkContentQuery(bool Admin) : IQuery<ReelmarkContentView>;

namespace OnePortal.Contract.Services.V1.Reelmark.Content;

using OnePortal.Contract.Abstractions.Message;

public sealed record SaveReelmarkContentCommand(IReadOnlyList<RecipeContent> Recipes, IReadOnlyList<PartnerContent> Partners,
    IReadOnlyDictionary<Guid, string> ProductImages, int ExpectedRevision,
    ReelmarkContactChannelsDto? ContactChannels = null) : ICommand<ReelmarkContentView>;

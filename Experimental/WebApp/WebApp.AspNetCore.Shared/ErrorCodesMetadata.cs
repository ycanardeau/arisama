namespace WebApp.AspNetCore.Shared;

/// The codes an endpoint's own errors can have, by HTTP status.
public sealed record ErrorCodesMetadata(ILookup<int, string> CodesByStatus);

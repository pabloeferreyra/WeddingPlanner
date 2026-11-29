namespace WeddingPlanner.Application.Abstractions.Services;

public sealed class DocumentAuthorizationOptions
{
    public bool RequireCoordinatorAuthorization { get; set; } = true;
}

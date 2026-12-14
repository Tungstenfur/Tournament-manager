using TournamentManager.Enums;

namespace TournamentManager;

public sealed record RoleOption(Permission Value)
{
    public string DisplayName => Localization.GetRole(Value);
}
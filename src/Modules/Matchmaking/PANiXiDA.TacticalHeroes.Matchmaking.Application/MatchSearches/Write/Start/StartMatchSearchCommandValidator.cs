using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Builds;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;

public sealed class StartMatchSearchCommandValidator : AbstractValidator<StartMatchSearchCommand>
{
    public StartMatchSearchCommandValidator()
    {
        RuleFor(command => command.BuildId).MustBeValidDomainValue(BuildId.Create);
        RuleFor(command => command.Mode).IsInEnum();
    }
}

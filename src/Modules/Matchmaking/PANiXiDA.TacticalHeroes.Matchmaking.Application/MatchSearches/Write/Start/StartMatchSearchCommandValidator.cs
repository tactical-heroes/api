using PANiXiDA.TacticalHeroes.Matchmaking.Domain.Builds;
using PANiXiDA.TacticalHeroes.Matchmaking.Domain.MatchSearches.Enumerations;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Application.MatchSearches.Write.Start;

public sealed class StartMatchSearchCommandValidator : AbstractValidator<StartMatchSearchCommand>
{
    public StartMatchSearchCommandValidator()
    {
        RuleFor(command => command.BuildId).MustBeValidDomainValue(BuildId.Create);
        RuleFor(command => command.Mode).MustBeValidDomainValue(value => MatchmakingMode.Create(value.ToString()));
    }
}

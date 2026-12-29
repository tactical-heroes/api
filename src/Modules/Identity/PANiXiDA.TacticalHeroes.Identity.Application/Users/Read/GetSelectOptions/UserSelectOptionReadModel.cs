namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Read.GetSelectOptions;

public sealed record UserSelectOptionReadModel(Guid Id, string UserName) : IReadModel;

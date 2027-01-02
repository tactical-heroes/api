namespace PANiXiDA.TacticalHeroes.Identity.Application.Users.Common.Filters;

public sealed record UsersFilter(string? Search = null, string? Email = null) : IFilter;

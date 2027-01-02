using System.Reflection;

using PANiXiDA.TacticalHeroes.Matchmaking.Presentation.Features.MatchSearches.Streaming.State.Notifications
    .StateChanged;

using PolyType;

namespace PANiXiDA.TacticalHeroes.Matchmaking.Presentation;

public static partial class PresentationAssembly
{
    public static Assembly Instance { get; } = typeof(PresentationAssembly).Assembly;

    public static ITypeShapeProvider SignalRMessagePackTypeShapes => SignalRMessagePackTypes.GeneratedTypeShapeProvider;

    [GenerateShapeFor<MatchSearchStateResponse>]
    private sealed partial class SignalRMessagePackTypes;
}

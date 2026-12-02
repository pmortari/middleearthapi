#nullable enable

using System.Collections.Immutable;

namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public sealed record Event(
        int EventId,
        string Name,
        string Description,
        string Age,
        int PlaceId,
        ImmutableArray<int> CharacterIds,
        LiterarySource Source,
        ImmutableArray<int> FilmIds,
        int? StartYear = null,
        int? EndYear = null);
}

#nullable enable

using System.Collections.Immutable;

namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public sealed record Character(
        int CharacterId,
        string Name,
        string Description,
        LiterarySource Source,
        ImmutableArray<int> FilmIds,
        int? PlaceId = null);
}

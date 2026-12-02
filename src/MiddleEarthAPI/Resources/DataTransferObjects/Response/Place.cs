#nullable enable

using System.Collections.Immutable;

namespace MiddleEarthAPI.Resources.DataTransferObjects.Response
{
    public sealed record Place(
        int PlaceId,
        string Name,
        string Description,
        LiterarySource Source,
        ImmutableArray<int> FilmIds);
}

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MiddleEarthAPI.Data;
using MiddleEarthAPI.Resources.DataTransferObjects.Response;
using System.Collections.Generic;

namespace MiddleEarthAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Produces("application/json")]
    public class PlaceController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public PlaceController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the places in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Place>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Place>> GetPlaces() => Ok(_catalog.GetPlaces());

        /// <summary>Returns a place by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Place), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Place> GetPlaceById(int id)
        {
            var result = _catalog.GetPlaceById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

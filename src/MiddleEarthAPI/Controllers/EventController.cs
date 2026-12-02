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
    public class EventController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public EventController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the events in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Event>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Event>> GetEvents() => Ok(_catalog.GetEvents());

        /// <summary>Returns an event by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Event), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Event> GetEventById(int id)
        {
            var result = _catalog.GetEventById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

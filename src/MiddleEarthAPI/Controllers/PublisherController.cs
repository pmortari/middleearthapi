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
    public class PublisherController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public PublisherController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the publishers in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Publisher>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Publisher>> GetPublishers() => Ok(_catalog.GetPublishers());

        /// <summary>Returns a publisher by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(DetailedPublisher), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<DetailedPublisher> GetPublisherById(int id)
        {
            var result = _catalog.GetPublisherById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

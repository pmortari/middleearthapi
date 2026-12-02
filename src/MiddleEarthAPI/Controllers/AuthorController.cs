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
    public class AuthorController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public AuthorController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the authors in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Author>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Author>> GetAuthors() => Ok(_catalog.GetAuthors());

        /// <summary>Returns an author by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(DetailedAuthor), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<DetailedAuthor> GetAuthorById(int id)
        {
            var result = _catalog.GetAuthorById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

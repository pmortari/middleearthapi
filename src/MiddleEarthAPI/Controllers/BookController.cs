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
    public class BookController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public BookController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the books in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Book>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Book>> GetBooks() => Ok(_catalog.GetBooks());

        /// <summary>Returns a book by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(DetailedBook), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<DetailedBook> GetBookById(int id)
        {
            var result = _catalog.GetBookById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

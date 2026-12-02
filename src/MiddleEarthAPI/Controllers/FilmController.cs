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
    public class FilmController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public FilmController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the film adaptations in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Film>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Film>> GetFilms() => Ok(_catalog.GetFilms());

        /// <summary>Returns a film adaptation by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Film), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Film> GetFilmById(int id)
        {
            var film = _catalog.GetFilmById(id);
            return film is null ? NotFound() : Ok(film);
        }
    }
}

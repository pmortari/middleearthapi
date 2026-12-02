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
    public class CharacterController : ControllerBase
    {
        private readonly JsonCatalog _catalog;

        public CharacterController(JsonCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>Returns the characters in the catalog.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<Character>), StatusCodes.Status200OK)]
        public ActionResult<IReadOnlyList<Character>> GetCharacters() => Ok(_catalog.GetCharacters());

        /// <summary>Returns a character by its catalog ID.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Character), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Character> GetCharacterById(int id)
        {
            var result = _catalog.GetCharacterById(id);
            return result is null ? NotFound() : Ok(result);
        }
    }
}

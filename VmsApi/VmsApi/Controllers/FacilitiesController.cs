// VmsApi/Controllers/FacilitiesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vms.Models;
using Vms.Models; // Using shared models
using VmsApi.Repositories; // Using the repository directly

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FacilitiesController : ControllerBase
    {
        private readonly IFacilityRepository _facilityRepository;

        public FacilitiesController(IFacilityRepository facilityRepository)
        {
            _facilityRepository = facilityRepository;
        }

        /// <summary>
        /// Retrieves a list of all facilities.
        /// </summary>
        /// <returns>A list of Facility objects.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Facility>>> GetFacilities()
        {
            var facilities = await _facilityRepository.GetAllFacilitiesAsync();
            return Ok(facilities);
        }

        /// <summary>
        /// Retrieves a single facility by its ID.
        /// </summary>
        /// <param name="id">The ID of the facility.</param>
        /// <returns>A Facility object if found, otherwise NotFound.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<Facility>> GetFacilityById(int id)
        {
            var facility = await _facilityRepository.GetFacilityByIdAsync(id);
            if (facility == null)
            {
                return NotFound($"Facility with ID {id} not found.");
            }
            return Ok(facility);
        }

        // You can add more endpoints here for Create, Update, Delete if needed for facility management.
    }
}

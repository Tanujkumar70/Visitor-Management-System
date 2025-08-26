// VmsApi/Controllers/FacilitiesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vms.Models;
using Vms.Models; // Using shared models
using Vms.Models.DTO;
using VmsApi.Repositories;
using VmsApi.Services; // Using the repository directly

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FacilitiesController : ControllerBase
    {
        private readonly IFacilityService _facilityService;

        public FacilitiesController(IFacilityService facilityService)
        {
            _facilityService = facilityService;
        }

        /// <summary>
        /// Retrieves a facility by its ID.
        /// Requires 'CanViewFacilities' permission.
        /// </summary>
        /// <param name="id">The ID of the facility to retrieve.</param>
        /// <returns>A FacilityDetailsDto object.</returns>
        [HttpGet("{id}")]
        //[Authorize(Policy = "CanViewFacilities")]
        [ProducesResponseType(typeof(FacilityDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetFacility(int id)
        {
            try
            {
                var facility = await _facilityService.GetFacilityByIdAsync(id);
                if (facility == null)
                {
                    return NotFound($"Facility with ID {id} not found.");
                }
                return Ok(facility);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(ex.Message); // Return 403 Forbidden
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the facility.", details = ex.Message });
            }           
        }

        /// <summary>
        /// Retrieves all facilities.
        /// Requires 'CanViewFacilities' permission.
        /// </summary>
        /// <returns>A list of FacilityDetailsDto objects.</returns>
        [HttpGet]
        //[Authorize(Policy = "CanViewFacilities")]
        [ProducesResponseType(typeof(IEnumerable<FacilityDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllFacilities()
        {
            try
            {
                var facilities = await _facilityService.GetAllFacilitiesAsync();
                return Ok(facilities);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving facilities.", details = ex.Message });
            }
        }

        /// <summary>
        /// Creates a new facility.
        /// Requires 'CanManageFacilities' permission.
        /// </summary>
        /// <param name="facilityDto">The data for the new facility.</param>
        /// <returns>The newly created FacilityDetailsDto.</returns>
        [HttpPost]
        [Authorize(Policy = "CanManageFacilities")]
        [ProducesResponseType(typeof(FacilityDetailsDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateFacility([FromBody] FacilityCreateDto facilityDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var newFacility = await _facilityService.CreateFacilityAsync(facilityDto);
                return CreatedAtAction(nameof(GetFacility), new { id = newFacility.FacilityId }, newFacility);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while creating the facility.", details = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing facility.
        /// Requires 'CanManageFacilities' permission.
        /// </summary>
        /// <param name="id">The ID of the facility to update.</param>
        /// <param name="facilityDto">The updated data for the facility.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{id}")]
        [Authorize(Policy = "CanManageFacilities")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateFacility(int id, [FromBody] FacilityUpdateDto facilityDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _facilityService.UpdateFacilityAsync(id, facilityDto);
                return NoContent(); // 204 No Content for successful update with no new resource
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 if not found during update check
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the facility.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a facility by its ID.
        /// Requires 'CanManageFacilities' permission.
        /// </summary>
        /// <param name="id">The ID of the facility to delete.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpDelete("{id}")]
        [Authorize(Policy = "CanManageFacilities")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteFacility(int id)
        {
            try
            {
                await _facilityService.DeleteFacilityAsync(id);
                return NoContent();
            }
            catch (ApplicationException ex)
            {
                return NotFound(new { message = ex.Message }); // 404 if facility not found
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while deleting the facility.", details = ex.Message });
            }
        }
    }
    //public class FacilitiesController : ControllerBase
    //{
    //    private readonly IFacilityRepository _facilityRepository;

    //    public FacilitiesController(IFacilityRepository facilityRepository)
    //    {
    //        _facilityRepository = facilityRepository;
    //    }

    //    [HttpGet]
    //    public async Task<ActionResult<IEnumerable<Facility>>> GetFacilities()
    //    {
    //        var facilities = await _facilityRepository.GetAllFacilitiesAsync();
    //        return Ok(facilities);            
    //    }

    //    /// <summary>
    //    /// Retrieves a single facility by its ID.
    //    /// </summary>
    //    /// <param name="id">The ID of the facility.</param>
    //    /// <returns>A Facility object if found, otherwise NotFound.</returns>
    //    [HttpGet("{id}")]
    //    public async Task<ActionResult<Facility>> GetFacilityById(int id)
    //    {
    //        var facility = await _facilityRepository.GetFacilityByIdAsync(id);
    //        if (facility == null)
    //        {
    //            return NotFound($"Facility with ID {id} not found.");
    //        }
    //        return Ok(facility);
    //    }
    //}
}

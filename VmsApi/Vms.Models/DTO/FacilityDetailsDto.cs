using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{
    public class FacilityDetailsDto
    {
        public int FacilityId { get; set; }
        public string FacilityName { get; set; }
        public string FacilityAddress { get; set; }
    }
    /// <summary>
    /// DTO for creating a new facility.
    /// </summary>
    public class FacilityCreateDto
    {
        [Required(ErrorMessage = "Facility Name is required.")]
        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Facility Name cannot exceed 100 characters.")]
        public string FacilityName { get; set; }

        [WhitelistedInput]
        [StringLength(250, ErrorMessage = "Facility Address cannot exceed 250 characters.")]
        public string FacilityAddress { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing facility.
    /// </summary>
    public class FacilityUpdateDto
    {
        [Required(ErrorMessage = "Facility Name is required.")]
        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Facility Name cannot exceed 100 characters.")]
        public string FacilityName { get; set; }

        [WhitelistedInput]
        [StringLength(250, ErrorMessage = "Facility Address cannot exceed 250 characters.")]
        public string FacilityAddress { get; set; }
    }
}

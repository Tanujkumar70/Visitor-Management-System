using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{   

    /////
    ///
    /// <summary>
    /// DTO for visitor data received as input (e.g., during creation).
    /// </summary>
    public class VisitorInputDto
    {
        // Properties needed for creating/updating a visitor

        [Required(ErrorMessage = "visitorName is required.")]
        [WhitelistedInput]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "visitorName can contain only letters, or space.")]
        public string Name { get; set; }

        [WhitelistedInput]
        public string Gender { get; set; }

        [Required(ErrorMessage = "Visitor Address is required.")]
        [WhitelistedInput]
        //[RegularExpression(@"^[A-Za-z0-9\s,.\-]{3,150}$", ErrorMessage = "Visitor Address contains invalid characters.")]
        public string Address { get; set; }

        [Required(ErrorMessage = "Visitor Nationality  is required.")]
        [WhitelistedInput]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "Visitor Nationality can contain only letters, or space.")]
        public string Nationality { get; set; }

        [Required(ErrorMessage = "Visitor Contact  is required.")]
        [WhitelistedInput]
        [RegularExpression(@"^(?:\d{10})$", ErrorMessage = " visitorContact must be 10 digits only.")]
        public string ContactNumber { get; set; }

        [Required(ErrorMessage = "Visitor Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(254, ErrorMessage = "Email cannot exceed 254 characters.")]
        public string EmailAddress { get; set; } = string.Empty;


        //public string Photo { get; set; } // Base64 string or URL
        public bool IsIDProofProvided { get; set; }

        [WhitelistedInput]
        public string? IDCardType { get; set; }

        [WhitelistedInput]
        public string? IDNumber { get; set; }

        [LocalPathWhitelist]
        public string? IDPhotoPDF { get; set; } // Base64 string or URL
        //public bool IsPrimaryPassPhoto { get; set; }
        // Add validation attributes as needed
    }

    /// <summary>
    /// DTO for detailed visitor information sent as output.
    /// Includes system-generated IDs.
    /// </summary>
    public class VisitorDetailsDto : VisitorInputDto
    {
        public int VisitorId { get; set; }

        [LocalPathWhitelist]
        public string? VisitorPhotoUrl { get; set; }

    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "visitorName can contain only letters, or space.")]
        public string Name { get; set; }
        public string Gender { get; set; }
        [Required(ErrorMessage = "Visitor Address is required.")]
        [RegularExpression(@"^[A-Za-z0-9\s,.\-]{3,150}$", ErrorMessage = "Visitor Address contains invalid characters.")]
        public string Address { get; set; }
        [Required(ErrorMessage = "visitorNationality  is required.")]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "visitorNationality can contain only letters, or space.")]
        public string Nationality { get; set; }
        [Required(ErrorMessage = "visitorContact  is required.")]
        [RegularExpression(@"^(?:\d{10})$", ErrorMessage = " visitorContact must be 10 digits only.")]
        public string ContactNumber { get; set; }

        [Required(ErrorMessage = "visitorEmail is required.")]
        [RegularExpression(@"^[\w-\.]+@([\w-]+\.)+[\w-]{2,4}$", ErrorMessage = "Enter a valid email address.")]
        public string? EmailAddress { get; set; }

        //public string Photo { get; set; } // Base64 string or URL
        public bool IsIDProofProvided { get; set; }
        public string? IDCardType { get; set; }
        public string? IDNumber { get; set; }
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
        public string? VisitorPhotoUrl { get; set; }

    }
}

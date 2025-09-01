using System;
using System.Collections.Generic;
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
        public string Name { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public string Nationality { get; set; }
        public string ContactNumber { get; set; }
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

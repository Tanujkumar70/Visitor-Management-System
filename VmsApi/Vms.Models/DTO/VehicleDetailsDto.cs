using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{    

    public class VehicleDetailsDto
    {
        public int? VehicleID { get; set; } // Nullable if not always present

        [WhitelistedInput]
        public string VehicleType { get; set; }

        [WhitelistedInput]
        [RegularExpression(@"^[A-Za-z0-9_\/\\ ]+$", ErrorMessage = "VehicleNumber allows alphabets, numbers, underscore, slash, backslash and space.")]
        public string? VehicleNumber { get; set; }

        [WhitelistedInput]
        [RegularExpression(@"^[A-Za-z\s]+$",ErrorMessage = "driverName can contain only letters and spaces.")]
        public string? DriverName { get; set; }

        [WhitelistedInput]
        [RegularExpression(@"^\d{10}$",ErrorMessage = "driverContact must be 10 digits only.")]
        public string? DriverContactNumber { get; set; }

        [WhitelistedInput]
        public string? DrivingLicense { get; set; }

        [WhitelistedInput]
        public string? VehicleRC { get; set; }

        [WhitelistedInput]
        public string? OtherDocs { get; set; }

        [WhitelistedInput]
        public string? CompanyDriverName { get; set; }

        [WhitelistedInput]
        public string? TaxiCompanyName { get; set; }

        [WhitelistedInput]
        public string? TaxiDriverIDProof { get; set; }
        
        [WhitelistedInput]
        public string? TaxiDriverPhoto { get; set; }

        [WhitelistedInput]
        public string? CompanyVehicleOtherDetails { get; set; }
    }
}

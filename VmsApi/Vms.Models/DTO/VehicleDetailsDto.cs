using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{    

    public class VehicleDetailsDto
    {
        public int? VehicleID { get; set; } // Nullable if not always present
        public string VehicleType { get; set; }
        [RegularExpression(@"^[A-Za-z0-9_\/\\ ]+$", ErrorMessage = "VehicleNumber allows alphabets, numbers, underscore, slash, backslash and space.")]
        public string? VehicleNumber { get; set; }
        [RegularExpression(@"^[A-Za-z\s]+$",ErrorMessage = "driverName can contain only letters and spaces.")]
        public string? DriverName { get; set; }
        [RegularExpression(@"^\d{10}$",ErrorMessage = "driverContact must be 10 digits only.")]
        public string? DriverContactNumber { get; set; }
        public string? DrivingLicense { get; set; }
        public string? VehicleRC { get; set; }
        public string? OtherDocs { get; set; }
        public string? CompanyDriverName { get; set; }
        public string? TaxiCompanyName { get; set; }
        public string? TaxiDriverIDProof { get; set; }
        public string? TaxiDriverPhoto { get; set; }
        public string? CompanyVehicleOtherDetails { get; set; }
    }
}

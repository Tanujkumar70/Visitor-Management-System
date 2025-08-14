using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{    

    public class VehicleDetailsDto
    {
        public int? VehicleID { get; set; } // Nullable if not always present
        public string VehicleType { get; set; }
        public string? VehicleNumber { get; set; }
        public string? DriverName { get; set; }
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

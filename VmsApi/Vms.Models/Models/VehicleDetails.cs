using System;

namespace Vms.Models
{
    public class VehicleDetails
    {
        public int VehicleId { get; set; }
        public int VisitRequestId { get; set; }
        public string VehicleType { get; set; }
        public string VehicleNumber { get; set; }
        public string DriverName { get; set; }
        public string DriverContactNumber { get; set; }
        public string DrivingLicense { get; set; }
        public string VehicleRc { get; set; }
        public string OtherDocs { get; set; }
        public string CompanyDriverName { get; set; }
        public string TaxiCompanyName { get; set; }
        public string TaxiDriverIdProof { get; set; }
        public string TaxiDriverPhoto { get; set; }
        public string CompanyVehicleOtherDetails { get; set; }

        // Navigation property for the parent VisitRequest.
        public VisitRequest VisitRequest { get; set; }
    }
}
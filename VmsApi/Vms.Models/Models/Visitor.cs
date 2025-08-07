namespace Vms.Models
{
    public class Visitor
    {
        public int VisitorId { get; set; }
        public int VisitRequestId { get; set; }
        public string Name { get; set; }
        public string Gender { get; set; }
        public string Address { get; set; }
        public string Nationality { get; set; }
        public string ContactNumber { get; set; }
        public string EmailAddress { get; set; }
        public string Photo { get; set; }
        public bool IsIdProofProvided { get; set; }
        public string SystemGeneratedIdProofId { get; set; }
        public string IdCardType { get; set; }
        public string IdNumber { get; set; }
        public string IdPhotoPdf { get; set; }
        public bool IsPrimaryPassPhoto { get; set; }

        // Navigation property for the parent VisitRequest.
        public VisitRequest VisitRequest { get; set; }
    }
}
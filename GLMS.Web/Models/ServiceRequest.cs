using System.ComponentModel.DataAnnotations;

namespace GLMS.Web.Models
{
    public class ServiceRequest
    {
        public int ServiceRequestId { get; set; }

        [Required]
        public int ContractId { get; set; }

        [StringLength(255)]
        public string? Description { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostUSD { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostZAR { get; set; }

        [StringLength(50)]
        public string? Status { get; set; } // Pending, Approved, Completed

        // Navigation Property
        public Contract? Contract { get; set; }
    }
}
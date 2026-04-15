using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GLMS.Web.Models
{
    public class Contract
    {
        public int ContractId { get; set; }

        [Required]
        public int ClientId { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [StringLength(50)]
        public string? Status { get; set; } // Draft, Active, Expired, On Hold

        [StringLength(100)]
        public string? ServiceLevel { get; set; }

        public string? DocumentName { get; set; }

        public string? AgreementFilePath { get; set; }

        // Navigation Properties
        public Client? Client { get; set; }

        public ICollection<ServiceRequest>? ServiceRequests { get; set; }
    }
}
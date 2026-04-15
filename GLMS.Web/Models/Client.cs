using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Contracts;

namespace GLMS.Web.Models
{
    public class Client
    {
        public int ClientId { get; set; }

        [Required]
        [StringLength(100)]
        public string? Name { get; set; }

        [StringLength(255)]
        public string? ContactDetails { get; set; }

        [StringLength(100)]
        public string? Region { get; set; }

        // Navigation Property
        public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    }
}
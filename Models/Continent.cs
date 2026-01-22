using Basketball_WebApp.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Basketball_WebApp.Models
{
    public class Continent
    {
        [Key]
        public int ContinentId { get; set; }

        [Required]
        [StringLength(50)]
        public string Name { get; set; }

        [StringLength(10)]
        public string Code { get; set; }

        // Navigation property
        public virtual ICollection<Country> Countries { get; set; }
    }
}
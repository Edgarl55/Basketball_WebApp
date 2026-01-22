using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Basketball_WebApp.Models
{
    public class Season
    {
        [Key]
        public int SeasonId { get; set; }

        // REMOVED [Required] and made nullable to allow auto-generation
        [StringLength(20)]
        public string? Name { get; set; } // e.g., "2023-2024"

        [Required]
        public int StartYear { get; set; }

        public int EndYear { get; set; }

        public virtual ICollection<TeamStanding>? Standings { get; set; }
    }
}
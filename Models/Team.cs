using Basketball_WebApp.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Basketball_WebApp.Models
{
    public class Team
    {
        [Key]
        public int TeamId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(50)]
        public string? City { get; set; }

        [StringLength(10)]
        public string? Abbreviation { get; set; }

        [StringLength(100)]
        public string? Arena { get; set; }

        [StringLength(50)]
        public string? Conference { get; set; }

        [StringLength(50)]
        public string? Division { get; set; }

        [StringLength(500)]
        public string? LogoUrl { get; set; }

        [Required]
        public int LeagueId { get; set; }

        [ForeignKey("LeagueId")]
        public virtual League? League { get; set; }

        public virtual ICollection<TeamStanding>? Standings { get; set; }
    }
}
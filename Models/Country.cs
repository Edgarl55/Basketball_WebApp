using Basketball_WebApp.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Basketball_WebApp.Models
{
    public class Country
    {
        [Key]
        public int CountryId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [StringLength(3)]
        public string? Code { get; set; }

        [StringLength(2)]
        public string? Alpha2Code { get; set; }

        [StringLength(500)]
        public string? FlagUrl { get; set; }

        [Required]
        public int ContinentId { get; set; }

        [ForeignKey("ContinentId")]
        public virtual Continent Continent { get; set; }

        public virtual ICollection<League> Leagues { get; set; }
    }
}
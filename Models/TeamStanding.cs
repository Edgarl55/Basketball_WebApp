using Basketball_WebApp.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Basketball_WebApp.Models
{
    public class TeamStanding
    {
        [Key]
        public int StandingId { get; set; }

        [Required]
        public int TeamId { get; set; }

        [Required]
        public int SeasonId { get; set; }

        public int GamesPlayed { get; set; }

        public int Wins { get; set; }

        public int Losses { get; set; }

        public int? Draws { get; set; } // For leagues that have draws

        public int Points { get; set; } // Total points

        public int? GoalsFor { get; set; } // Optional: for some leagues

        public int? GoalsAgainst { get; set; } // Optional

        [ForeignKey("TeamId")]
        public virtual Team Team { get; set; }

        [ForeignKey("SeasonId")]
        public virtual Season Season { get; set; }

        [NotMapped]
        public double WinPercentage
        {
            get
            {
                if (GamesPlayed == 0) return 0;
                return (double)Wins / GamesPlayed;
            }
        }

        [NotMapped]
        public string WinPercentageFormatted => WinPercentage.ToString("0.000");
    }
}
using System.ComponentModel.DataAnnotations;

namespace NCTPortal.Models
{
    public class Challenge
    {
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string Title { get; set; } = "";

        [Required]
        public string Description { get; set; } = ""; // allow HTML

        [Range(0, 1000)]
        public int Points { get; set; } = 10;

        public DateTime? DueUtc { get; set; }
        public bool IsActive { get; set; } = true;

        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}

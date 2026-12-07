
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.Models
{
    public class ComplaintAssignment
    {
        [Key]
        public int AssignmentId { get; set; }

        public int ComplaintId { get; set; }

        [Required]
        public string WorkerId { get; set; } = string.Empty;

        [Required]
        public string AssignedById { get; set; } = string.Empty;

        public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Notes { get; set; }

        public Complaint Complaint { get; set; } = null!;

        public ApplicationUser Worker { get; set; } = null!;

        public ApplicationUser AssignedBy { get; set; } = null!;
    }
}

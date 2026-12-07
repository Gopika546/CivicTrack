
using CivicTrack.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.Models
{
    public class ComplaintStatusHistory
    {
        [Key]
        public int HistoryId { get; set; }

        public int ComplaintId { get; set; }

        public ComplaintStatus? OldStatus { get; set; }

        public ComplaintStatus NewStatus { get; set; }

        [Required]
        public string ChangedById { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Remarks { get; set; }

        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

        public Complaint Complaint { get; set; } = null!;

        public ApplicationUser ChangedBy { get; set; } = null!;
    }
}

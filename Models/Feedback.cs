
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.Models
{
    public class Feedback
    {
        [Key]
        public int FeedbackId { get; set; }

        public int ComplaintId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        [StringLength(1000)]
        public string? Comments { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public Complaint Complaint { get; set; } = null!;
    }
}

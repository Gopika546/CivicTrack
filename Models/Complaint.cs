
using CivicTrack.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CivicTrack.Models
{
    public class Complaint
    {
        [Key]
        public int ComplaintId { get; set; }

        [Required]
        [StringLength(30)]
        public string ComplaintNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        [Required]
        public string CitizenId { get; set; } = string.Empty;

        public string? AssignedWorkerId { get; set; }

        public ComplaintStatus Status { get; set; }
            = ComplaintStatus.Submitted;

        public ComplaintPriority Priority { get; set; }
            = ComplaintPriority.Medium;

        [Required]
        [StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [Column(TypeName = "decimal(9,6)")]
        public decimal? Latitude { get; set; }

        [Column(TypeName = "decimal(9,6)")]
        public decimal? Longitude { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Relationships
        public Category Category { get; set; } = null!;

        public ApplicationUser Citizen { get; set; } = null!;

        public ApplicationUser? AssignedWorker { get; set; }

        public ICollection<ComplaintImage> Images { get; set; }
            = new List<ComplaintImage>();

        public ICollection<ComplaintAssignment> Assignments { get; set; }
            = new List<ComplaintAssignment>();

        public ICollection<ComplaintStatusHistory> StatusHistory { get; set; }
            = new List<ComplaintStatusHistory>();

        public Feedback? Feedback { get; set; }
    }
}

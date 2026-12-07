
using CivicTrack.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.Models
{
    public class ComplaintImage
    {
        [Key]
        public int ImageId { get; set; }

        public int ComplaintId { get; set; }

        [Required]
        [StringLength(500)]
        public string ImagePath { get; set; } = string.Empty;

        public ComplaintImageType ImageType { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public Complaint Complaint { get; set; } = null!;
    }
}

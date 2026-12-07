
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.DTOs.Complaints
{
    public class UpdateComplaintStatusRequest
    {
        [Required]
        public string Status { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Remarks { get; set; }

        public List<IFormFile>? ResolutionImages { get; set; }
    }
}

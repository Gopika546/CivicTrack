
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.DTOs.Complaints
{
    public class AssignComplaintRequest
    {
        [Required]
        public string WorkerId { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}


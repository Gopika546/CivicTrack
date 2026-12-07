
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.DTOs.Complaints
{
    public class ReviewComplaintRequest
    {
        public bool Approved { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        public string? Priority { get; set; }
    }
}

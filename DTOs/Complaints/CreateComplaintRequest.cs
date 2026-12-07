
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CivicTrack.DTOs.Complaints
{
    public class CreateComplaintRequest
    {
        [Required]
        [StringLength(150, MinimumLength = 5)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000, MinimumLength = 10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [Required]
        [StringLength(300)]
        public string Address { get; set; } = string.Empty;

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public List<IFormFile>? Images { get; set; }
    }
}

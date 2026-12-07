
using CivicTrack.Models.Enums;

namespace CivicTrack.DTOs.Complaints
{
    public class ComplaintResponse
    {
        public int ComplaintId { get; set; }

        public string ComplaintNumber { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string CitizenName { get; set; } = string.Empty;

        public string? AssignedWorkerName { get; set; }

        public ComplaintStatus Status { get; set; }

        public ComplaintPriority Priority { get; set; }

        public string Address { get; set; } = string.Empty;

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<string> Images { get; set; } = new();

        public List<ComplaintHistoryResponse> StatusHistory { get; set; }
            = new();
    }

    public class ComplaintHistoryResponse
    {
        public string? OldStatus { get; set; }

        public string NewStatus { get; set; } = string.Empty;

        public string ChangedBy { get; set; } = string.Empty;

        public string? Remarks { get; set; }

        public DateTime ChangedAt { get; set; }
    }
}

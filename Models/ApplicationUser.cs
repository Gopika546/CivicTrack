
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace CivicTrack.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Address { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Navigation collections
        public ICollection<Complaint> CitizenComplaints { get; set; }
            = new List<Complaint>();

        public ICollection<Complaint> AssignedComplaints { get; set; }
            = new List<Complaint>();

        public ICollection<ComplaintAssignment> AssignmentsReceived { get; set; }
            = new List<ComplaintAssignment>();

        public ICollection<ComplaintAssignment> AssignmentsCreated { get; set; }
            = new List<ComplaintAssignment>();

        public ICollection<ComplaintStatusHistory> StatusChanges { get; set; }
            = new List<ComplaintStatusHistory>();

        public ICollection<Notification> Notifications { get; set; }
            = new List<Notification>();
    }
}


using CivicTrack.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CivicTrack.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }

        public DbSet<Complaint> Complaints { get; set; }

        public DbSet<ComplaintImage> ComplaintImages { get; set; }

        public DbSet<ComplaintAssignment> ComplaintAssignments { get; set; }

        public DbSet<ComplaintStatusHistory> ComplaintStatusHistories { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<Feedback> Feedbacks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Category relationship
            modelBuilder.Entity<Complaint>()
                .HasOne(c => c.Category)
                .WithMany(c => c.Complaints)
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Citizen relationship
            modelBuilder.Entity<Complaint>()
                .HasOne(c => c.Citizen)
                .WithMany(u => u.CitizenComplaints)
                .HasForeignKey(c => c.CitizenId)
                .OnDelete(DeleteBehavior.Restrict);

            // Assigned worker relationship
            modelBuilder.Entity<Complaint>()
                .HasOne(c => c.AssignedWorker)
                .WithMany(u => u.AssignedComplaints)
                .HasForeignKey(c => c.AssignedWorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Complaint images
            modelBuilder.Entity<Complaint>()
                .HasMany(c => c.Images)
                .WithOne(i => i.Complaint)
                .HasForeignKey(i => i.ComplaintId)
                .OnDelete(DeleteBehavior.Cascade);

            // Assignment history
            modelBuilder.Entity<ComplaintAssignment>()
                .HasOne(a => a.Worker)
                .WithMany(u => u.AssignmentsReceived)
                .HasForeignKey(a => a.WorkerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ComplaintAssignment>()
                .HasOne(a => a.AssignedBy)
                .WithMany(u => u.AssignmentsCreated)
                .HasForeignKey(a => a.AssignedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Status history
            modelBuilder.Entity<ComplaintStatusHistory>()
                .HasOne(h => h.ChangedBy)
                .WithMany(u => u.StatusChanges)
                .HasForeignKey(h => h.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Notifications
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Complaint)
                .WithMany()
                .HasForeignKey(n => n.ComplaintId)
                .OnDelete(DeleteBehavior.Restrict);

            // One feedback per complaint
            modelBuilder.Entity<Feedback>()
                .HasOne(f => f.Complaint)
                .WithOne(c => c.Feedback)
                .HasForeignKey<Feedback>(f => f.ComplaintId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Feedback>()
                .HasIndex(f => f.ComplaintId)
                .IsUnique();

            // Unique complaint number
            modelBuilder.Entity<Complaint>()
                .HasIndex(c => c.ComplaintNumber)
                .IsUnique();

            // Store enums as readable strings
            modelBuilder.Entity<Complaint>()
                .Property(c => c.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Complaint>()
                .Property(c => c.Priority)
                .HasConversion<string>();

            modelBuilder.Entity<ComplaintStatusHistory>()
                .Property(h => h.OldStatus)
                .HasConversion<string>();

            modelBuilder.Entity<ComplaintStatusHistory>()
                .Property(h => h.NewStatus)
                .HasConversion<string>();

            modelBuilder.Entity<ComplaintImage>()
                .Property(i => i.ImageType)
                .HasConversion<string>();
        }
    }
}

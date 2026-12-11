using Microsoft.EntityFrameworkCore;
using Oust.Api.Models;

namespace Oust.Api.Data;

/// <summary>
/// سياق قاعدة البيانات. الأسماء هنا هي نفس أسماء الجداول في database/01_schema.sql،
/// فأي من مساري التهيئة (EnsureCreated أو سكربتات SQL) بينتج نفس الشكل.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Level> Levels => Set<Level>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<GradeComponent> GradeComponents => Set<GradeComponent>();
    public DbSet<GradeEntry> GradeEntries => Set<GradeEntry>();
    public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ---------------- الكليات والفرق ----------------
        b.Entity<Faculty>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).IsRequired();
        });

        b.Entity<Level>(e =>
        {
            e.HasIndex(x => new { x.FacultyId, x.Number }).IsUnique();
            e.HasOne(x => x.Faculty).WithMany(f => f.Levels)
                .HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------------- المستخدمون ----------------
        b.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).IsRequired();
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Faculty).WithMany(f => f.Users)
                .HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Level).WithMany(l => l.Students)
                .HasForeignKey(x => x.LevelId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------------- المقررات ----------------
        b.Entity<Course>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).IsRequired();
            e.HasOne(x => x.Faculty).WithMany(f => f.Courses)
                .HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<GradeComponent>(e =>
        {
            e.Property(x => x.Weight).HasPrecision(5, 2);
            e.Property(x => x.MaxScore).HasPrecision(6, 2);
            e.HasOne(x => x.Course).WithMany(c => c.Components)
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------------- السكاشن ----------------
        b.Entity<Section>(e =>
        {
            e.HasOne(x => x.Course).WithMany(c => c.Sections)
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Doctor).WithMany()
                .HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TeachingAssistant).WithMany()
                .HasForeignKey(x => x.TaId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------------- التسجيل والدرجات ----------------
        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.StudentId, x.SectionId }).IsUnique();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Student).WithMany(u => u.Enrollments)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Section).WithMany(s => s.Enrollments)
                .HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Course).WithMany()
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<GradeEntry>(e =>
        {
            e.HasIndex(x => new { x.EnrollmentId, x.ComponentId }).IsUnique();
            e.Property(x => x.Score).HasPrecision(6, 2);
            e.HasOne(x => x.Enrollment).WithMany(en => en.GradeEntries)
                .HasForeignKey(x => x.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Component).WithMany(c => c.Entries)
                .HasForeignKey(x => x.ComponentId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------------- الشات ----------------
        b.Entity<ChatRoom>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.Faculty).WithMany(f => f.ChatRooms)
                .HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Level).WithMany(l => l.ChatRooms)
                .HasForeignKey(x => x.LevelId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ChatMessage>(e =>
        {
            e.HasOne(x => x.Room).WithMany(r => r.Messages)
                .HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Sender).WithMany(u => u.Messages)
                .HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}

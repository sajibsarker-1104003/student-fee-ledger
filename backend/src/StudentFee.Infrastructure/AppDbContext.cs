using Microsoft.EntityFrameworkCore;
using StudentFee.Application.Abstractions;
using StudentFee.Domain;

namespace StudentFee.Infrastructure;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Branch> Branches { get; set; } = null!;
    public DbSet<TrainingProgram> Programs { get; set; } = null!;
    public DbSet<Course> Courses { get; set; } = null!;
    public DbSet<Student> Students { get; set; } = null!;
    public DbSet<StudentCourse> StudentCourses { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<PaymentReversal> PaymentReversals { get; set; } = null!;
    public DbSet<BranchReceiptCounter> ReceiptCounters { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Branch>(e =>
        {
            e.ToTable("branches");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Code).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<TrainingProgram>(e =>
        {
            e.ToTable("programs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
        });

        b.Entity<Course>(e =>
        {
            e.ToTable("courses", t => t.HasCheckConstraint("ck_courses_fee_positive", "current_fee > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.HasOne(x => x.Program).WithMany(p => p.Courses).HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ProgramId);
        });

        b.Entity<Student>(e =>
        {
            e.ToTable("students");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Mobile).HasMaxLength(20).IsRequired();
            e.Property(x => x.DiscountPercent).HasPrecision(5, 2);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.Mobile, x.ProgramId }).IsUnique();
            e.HasIndex(x => x.BranchId);
        });

        b.Entity<StudentCourse>(e =>
        {
            e.ToTable("student_courses");
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Student).WithMany(s => s.StudentCourses).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
        });

        b.Entity<Payment>(e =>
        {
            e.ToTable("payments", t => t.HasCheckConstraint("ck_payments_amount_positive", "amount > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.ReceiptNumber).HasMaxLength(10).IsRequired();
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasOne(x => x.Student).WithMany(s => s.Payments).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            // 10-digit sequential number is unique PER BRANCH
            e.HasIndex(x => new { x.BranchId, x.ReceiptNumber }).IsUnique();
            e.HasIndex(x => x.StudentId);
            e.HasIndex(x => new { x.BranchId, x.ReceivedAt });
        });

        b.Entity<PaymentReversal>(e =>
        {
            e.ToTable("payment_reversals");
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            // one-to-one => unique index on payment_id => a payment can be reversed only once
            e.HasOne(x => x.Payment).WithOne(p => p.Reversal).HasForeignKey<PaymentReversal>(x => x.PaymentId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.ReversedAt);
        });

        b.Entity<BranchReceiptCounter>(e =>
        {
            e.ToTable("branch_receipt_counters");
            e.HasKey(x => x.BranchId);
        });
    }
}

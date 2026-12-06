using MaturaGenerator.Models;
using MaturaGenerator.Models.AnswerRules;
using MaturaGenerator.Models.DomainConstraints;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Data;

public class MaturaDbContext : IdentityDbContext<ApplicationUser>
{
    public MaturaDbContext(DbContextOptions<MaturaDbContext> options)
        : base(options)
    {
    }

    public DbSet<ProblemTemplate> ProblemTemplates { get; set; }
    public DbSet<TemplateRule> TemplateRules { get; set; }
    public DbSet<DomainConstraint> DomainConstraints { get; set; }
    public DbSet<IntDomain> IntDomains { get; set; }
    public DbSet<FractionDomain> FractionDomains { get; set; }
    public DbSet<AnswerRule> AnswerRules { get; set; }
    public DbSet<CustomAnswerRule> CustomAnswerRules { get; set; }
    public DbSet<MultiChoiceAnswerRule> MultiChoiceAnswerRules { get; set; }
    public DbSet<ProblemGroup> ProblemGroups { get; set; }
    public DbSet<TestTemplate> TestTemplates { get; set; }
    public DbSet<TestSlot> TestSlots { get; set; }
    public DbSet<TestSession> TestSessions { get; set; }
    public DbSet<TestSessionQuestion> TestSessionQuestions { get; set; }
    public DbSet<Match> Matches { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<TestSlot>()
            .HasOne(s => s.TestTemplate)
            .WithMany(t => t.Slots)
            .HasForeignKey(s => s.TestTemplateId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestSlot>()
            .HasOne(s => s.ProblemGroup)
            .WithMany()
            .HasForeignKey(s => s.ProblemGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestSession>()
            .HasOne(s => s.TestTemplate)
            .WithMany()
            .HasForeignKey(s => s.TestTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TestSessionQuestion>()
            .HasOne(q => q.TestSession)
            .WithMany(s => s.Questions)
            .HasForeignKey(q => q.TestSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<TestSessionQuestion>()
            .HasOne(q => q.ProblemTemplate)
            .WithMany()
            .HasForeignKey(q => q.ProblemTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TestSessionQuestion>(e =>
        {
            e.Property(q => q.ExpectedAnswer).HasPrecision(18, 4);
            e.Property(q => q.UserAnswer).HasPrecision(18, 4);
        });

        builder.Entity<Match>()
            .HasOne(m => m.TestTemplate)
            .WithMany()
            .HasForeignKey(m => m.TestTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Match>()
            .HasOne(m => m.Player1)
            .WithMany()
            .HasForeignKey(m => m.Player1Id)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Match>()
            .HasOne(m => m.Player2)
            .WithMany()
            .HasForeignKey(m => m.Player2Id)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

using Forum.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Forum.Api.Data;

public class ForumDbContext(DbContextOptions<ForumDbContext> options) : DbContext(options)
{
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<ForumUser> ForumUsers => Set<ForumUser>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Post>(e =>
        {
            e.Property(p => p.AuthorName).HasMaxLength(50);
            e.Property(p => p.AuthorRole).HasMaxLength(20);
            e.Property(p => p.Content).HasMaxLength(1000);
            e.HasIndex(p => p.CreatedAt);    // Fast lookup of the newest posts
            e.HasIndex(p => p.AuthorId);
        });

        modelBuilder.Entity<PostLike>(e =>
        {
            e.HasKey(l => new { l.PostId, l.UserId });
            e.HasOne(l => l.Post)
             .WithMany(p => p.Likes)
             .HasForeignKey(l => l.PostId)
             .OnDelete(DeleteBehavior.Cascade);   // Deleting a post also deletes its likes
        });

        modelBuilder.Entity<Follow>(e =>
        {
            e.HasKey(f => new { f.FollowerId, f.FolloweeId });
            e.HasIndex(f => f.FolloweeId);
        });

        modelBuilder.Entity<ForumUser>(e =>
        {
            e.Property(u => u.Id).ValueGeneratedNever();   // the id comes from Identity, not from this database
            e.Property(u => u.DisplayName).HasMaxLength(50);
            e.Property(u => u.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<DirectMessage>(e =>
        {
            e.Property(m => m.Content).HasMaxLength(1000);
            e.HasIndex(m => new { m.SenderId, m.RecipientId, m.CreatedAt });   // load one conversation fast
            e.HasIndex(m => new { m.RecipientId, m.ReadAt });                  // count unread messages fast
        });
    }
}

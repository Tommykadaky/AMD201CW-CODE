namespace Forum.Api.Models;

// A post in the community
public class Post
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Author details come from the token when posting (Forum does not read Identity's database)
    public Guid AuthorId { get; set; }
    public string AuthorName { get; set; } = "";
    public string AuthorRole { get; set; } = "User";   // "Expert" -> show the Verified Expert badge

    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<PostLike> Likes { get; set; } = [];
}

// One user's like on one post. A user can like a post only once (two-column primary key)
public class PostLike
{
    public Guid PostId { get; set; }
    public Post Post { get; set; } = null!;
    public Guid UserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// User A (Follower) follows user B (Followee)
public class Follow
{
    public Guid FollowerId { get; set; }
    public Guid FolloweeId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

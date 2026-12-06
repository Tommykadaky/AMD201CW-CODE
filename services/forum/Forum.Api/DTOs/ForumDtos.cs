using System.ComponentModel.DataAnnotations;

namespace Forum.Api.DTOs;

// Data sent by the app
public record CreatePostRequest([Required, StringLength(1000, MinimumLength = 1)] string Content);

// Data sent to the app (already worked out for the viewer)
public record PostDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    bool IsExpert,          // Author is an expert -> Verified Expert badge
    bool IsMine,            // Viewer's own post -> show Delete, hide Follow
    bool FollowingAuthor,   // Whether the viewer follows the author
    string Content,
    DateTime CreatedAt,
    int LikeCount,
    bool LikedByMe);

public record LikeResult(int LikeCount, bool LikedByMe);

// A user's public profile, as seen by the caller
public record ProfileDto(
    Guid UserId,
    string DisplayName,
    bool IsExpert,
    bool IsMe,
    bool FollowedByMe,
    int FollowerCount,      // how many people follow this user: a sign of how trusted they are
    int FollowingCount,
    int PostCount,
    int LikesReceived);     // total likes on all of this user's posts

// Private messages
public record SendMessageRequest([Required, StringLength(1000, MinimumLength = 1)] string Content);

public record MessageDto(Guid Id, bool FromMe, string Content, DateTime CreatedAt);

public record ConversationDto(
    Guid OtherUserId,
    string OtherName,
    bool OtherIsExpert,
    string LastMessage,
    DateTime LastAt,
    bool LastFromMe,
    int UnreadCount);

public record UnreadCountDto(int Count);

public record ErrorResponse(string Message);

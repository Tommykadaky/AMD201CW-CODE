using System.ComponentModel.DataAnnotations;

namespace Forum.Api.DTOs;

// Du lieu app gui len
public record CreatePostRequest([Required, StringLength(1000, MinimumLength = 1)] string Content);

// Du lieu tra ve cho app (da tinh san cho nguoi dang xem)
public record PostDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    bool IsExpert,          // Tac gia la chuyen gia -> huy hieu Verified Expert
    bool IsMine,            // Bai cua chinh minh -> hien nut xoa, an nut Follow
    bool FollowingAuthor,   // Minh dang theo doi tac gia chua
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

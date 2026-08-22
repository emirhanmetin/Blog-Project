using Blog.Application.DTOs;
using Blog.Domain.Entities;

namespace Blog.Application.Mapping;

public static class CommentMapper
{
    public static CommentDTO ToDto(this Comment comment, string authorName, bool canEdit) => new()
    {
        Id = comment.Id,
        Content = comment.Content,
        AuthorId = comment.AuthorId,
        AuthorName = authorName,
        PostId = comment.PostId,
        CreatedAt = comment.CreatedAt,
        UpdatedAt = comment.UpdatedAt,
        CanEdit = canEdit
    };
}

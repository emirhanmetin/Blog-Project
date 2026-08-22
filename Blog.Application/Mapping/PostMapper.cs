using Blog.Application.DTOs;
using Blog.Domain.Entities;

namespace Blog.Application.Mapping;

/// <summary>
/// Entity -> DTO donusumu. Onceki surumde bu is her controller'da ayri bir
/// private MapToDto metodunda tekrarlaniyordu; esleme bir sunum ayrintisi
/// degil, Application katmaninin dis dunyaya verdigi sozlesmenin parcasidir.
/// </summary>
public static class PostMapper
{
    public static PostDTO ToDto(
        this Post post,
        int commentCount,
        string authorName,
        bool canEdit,
        bool includeContent) => new()
    {
        Id = post.Id,
        Title = post.Title,
        Summary = post.Summary,
        // Liste uclarinda tam icerik tasinmaz: 50 yazilik bir sayfa aksi
        // halde yuz kilobaytlarca gereksiz metin doner.
        Content = includeContent ? post.Content : null,
        Slug = post.Slug,
        AuthorId = post.AuthorId,
        AuthorName = authorName,
        CategoryId = post.CategoryId,
        CategoryName = post.Category?.Name ?? string.Empty,
        CategorySlug = post.Category?.Slug ?? string.Empty,
        ImageUrl = post.ImageUrl,
        ViewCount = post.ViewCount,
        IsFeatured = post.IsFeatured,
        CreatedAt = post.CreatedAt,
        UpdatedAt = post.UpdatedAt,
        CommentCount = commentCount,
        CanEdit = canEdit
    };
}

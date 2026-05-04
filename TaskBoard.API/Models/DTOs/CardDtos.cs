namespace TaskBoard.API.Models.DTOs;

public class CreateCardDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
}

public class UpdateCardDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
}

public class MoveCardDto
{
    public int CardId { get; set; }
    public int TargetListId { get; set; }
    public int NewPosition { get; set; }
}

public class CardResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public int Position { get; set; }
    public int ListId { get; set; }
    public List<CommentResponseDto> Comments { get; set; } = new();
    public List<LabelResponseDto> Labels { get; set; } = new();
    public List<UserMiniDto> AssignedUsers { get; set; } = new();
}

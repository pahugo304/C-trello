namespace TaskBoard.API.Models.Entities;

public class Card
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public int Position { get; set; }

    public int ListId { get; set; }
    public TaskList List { get; set; } = null!;

    public List<Comment> Comments { get; set; } = new();
    public List<CardLabel> CardLabels { get; set; } = new();
    public List<CardAssignment> Assignments { get; set; } = new();
}

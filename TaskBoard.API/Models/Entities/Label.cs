namespace TaskBoard.API.Models.Entities;

public class Label
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#0d6efd";

    public int BoardId { get; set; }
    public Board Board { get; set; } = null!;

    public List<CardLabel> CardLabels { get; set; } = new();
}

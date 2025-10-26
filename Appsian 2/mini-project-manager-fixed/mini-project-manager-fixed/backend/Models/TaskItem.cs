using System.ComponentModel.DataAnnotations;

namespace ProjectApi.Models;

public class TaskItem
{
    public Guid Id { get; set; }
    [Required] public string Title { get; set; } = null!;
    public DateTime? DueDate { get; set; }
    public bool IsCompleted { get; set; }
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }
    public double EstimatedHours { get; set; } = 1;
}

using System.ComponentModel.DataAnnotations;

namespace ProjectApi.Models;

public class Project
{
    public Guid Id { get; set; }
    [Required] public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}

using System.ComponentModel.DataAnnotations;

namespace ProjectApi.Models;

public class User
{
    public Guid Id { get; set; }
    [Required] public string Username { get; set; } = null!;
    [Required] public byte[] PasswordHash { get; set; } = null!;
    [Required] public byte[] PasswordSalt { get; set; } = null!;
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}

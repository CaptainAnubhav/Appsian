namespace ProjectApi.Models;

public record UserRegisterDto(string Username, string Password);
public record UserLoginDto(string Username, string Password);
public record ProjectCreateDto(string Title, string? Description);
public record TaskCreateDto(string Title, DateTime? DueDate);
public record SchedulerRequestDto(DateTime FromDate, DateTime ToDate, int WorkHoursPerDay);

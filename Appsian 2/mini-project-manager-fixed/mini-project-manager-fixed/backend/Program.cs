using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProjectApi.Models;


var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Configuration["Jwt:Key"] = builder.Configuration["Jwt:Key"] ?? "Replace_this_DEV_secret_with_long_random_string_ChangeInProd";
builder.Configuration["ConnectionStrings:DefaultConnection"] = builder.Configuration["ConnectionStrings:DefaultConnection"] ?? "Data Source=projectmanager.db";

// Services
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var key = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]);
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateLifetime = true
    };
});

builder.Services.AddAuthorization();
builder.Services.AddCors(p => p.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

// Ensure DB created
using(var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Helpers
string CreateToken(User user)
{
    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var claims = new[] {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username)
    };

    var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
        claims: claims,
        expires: DateTime.UtcNow.AddDays(7),
        signingCredentials: creds
    );
    return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
}

User? GetCurrentUser(AppDbContext db, ClaimsPrincipal user)
{
    var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    if (idClaim == null) return null;
    if (!Guid.TryParse(idClaim, out var uid)) return null;
    return db.Users.Include(u => u.Projects).FirstOrDefault(u => u.Id == uid);
}

// Auth endpoints
app.MapPost("/api/auth/register", async (UserRegisterDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        return Results.BadRequest(new { error = "Username and password are required." });

    if (await db.Users.AnyAsync(u => u.Username == dto.Username))
        return Results.BadRequest(new { error = "Username already exists." });

    using var hmac = new HMACSHA512();
    var user = new User
    {
        Id = Guid.NewGuid(),
        Username = dto.Username,
        PasswordHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(dto.Password)),
        PasswordSalt = hmac.Key
    };
    db.Users.Add(user);
    await db.SaveChangesAsync();

    return Results.Ok(new { token = CreateToken(user) });
});

app.MapPost("/api/auth/login", async (UserLoginDto dto, AppDbContext db) =>
{
    var user = await db.Users.FirstOrDefaultAsync(u => u.Username == dto.Username);
    if (user == null) return Results.BadRequest(new { error = "Invalid credentials." });

    using var hmac = new HMACSHA512(user.PasswordSalt);
    var computed = hmac.ComputeHash(Encoding.UTF8.GetBytes(dto.Password));
    if (!computed.SequenceEqual(user.PasswordHash)) return Results.BadRequest(new { error = "Invalid credentials." });

    return Results.Ok(new { token = CreateToken(user) });
});

// Projects
app.MapGet("/api/projects", async (AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var projects = await db.Projects.Where(p => p.UserId == cur.Id)
        .Select(p => new { p.Id, p.Title, p.Description, p.CreatedAt })
        .ToListAsync();
    return Results.Ok(projects);
}).RequireAuthorization();

app.MapPost("/api/projects", async (ProjectCreateDto dto, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length < 3 || dto.Title.Length > 100)
        return Results.BadRequest(new { error = "Title must be 3-100 characters." });

    var project = new Project { Id = Guid.NewGuid(), Title = dto.Title, Description = dto.Description, CreatedAt = DateTime.UtcNow, UserId = cur.Id };
    db.Projects.Add(project);
    await db.SaveChangesAsync();
    return Results.Created($"/api/projects/{project.Id}", project);
}).RequireAuthorization();

app.MapGet("/api/projects/{id:guid}", async (Guid id, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var proj = await db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id && p.UserId == cur.Id);
    if (proj == null) return Results.NotFound();
    return Results.Ok(proj);
}).RequireAuthorization();

app.MapDelete("/api/projects/{id:guid}", async (Guid id, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var proj = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && p.UserId == cur.Id);
    if (proj == null) return Results.NotFound();
    db.Projects.Remove(proj);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

// Tasks
app.MapPost("/api/projects/{projectId:guid}/tasks", async (Guid projectId, TaskCreateDto dto, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var proj = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == cur.Id);
    if (proj == null) return Results.NotFound(new { error = "Project not found." });
    if (string.IsNullOrWhiteSpace(dto.Title)) return Results.BadRequest(new { error = "Task title required." });
    var task = new TaskItem { Id = Guid.NewGuid(), Title = dto.Title, DueDate = dto.DueDate, IsCompleted = false, ProjectId = projectId, EstimatedHours = 1 };
    db.Tasks.Add(task);
    await db.SaveChangesAsync();
    return Results.Created($"/api/tasks/{task.Id}", task);
}).RequireAuthorization();

app.MapPut("/api/tasks/{taskId:guid}", async (Guid taskId, TaskCreateDto dto, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var task = await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId && t.Project.UserId == cur.Id);
    if (task == null) return Results.NotFound();
    task.Title = dto.Title ?? task.Title;
    task.DueDate = dto.DueDate;
    await db.SaveChangesAsync();
    return Results.Ok(task);
}).RequireAuthorization();

app.MapPut("/api/tasks/{taskId:guid}/toggle", async (Guid taskId, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var task = await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId && t.Project.UserId == cur.Id);
    if (task == null) return Results.NotFound();
    task.IsCompleted = !task.IsCompleted;
    await db.SaveChangesAsync();
    return Results.Ok(task);
}).RequireAuthorization();

app.MapDelete("/api/tasks/{taskId:guid}", async (Guid taskId, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var task = await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId && t.Project.UserId == cur.Id);
    if (task == null) return Results.NotFound();
    db.Tasks.Remove(task);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization();

// Scheduler endpoint (simple greedy)
app.MapPost("/api/v1/projects/{projectId:guid}/schedule", async (Guid projectId, SchedulerRequestDto dto, AppDbContext db, ClaimsPrincipal user) =>
{
    var cur = GetCurrentUser(db, user);
    if (cur == null) return Results.Unauthorized();
    var proj = await db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == cur.Id);
    if (proj == null) return Results.NotFound();

    var tasks = proj.Tasks.Where(t => !t.IsCompleted).OrderBy(t => t.DueDate ?? DateTime.MaxValue).ThenBy(t => t.EstimatedHours).ToList();
    var days = new List<dynamic>();
    var date = dto.FromDate.Date;
    var end = dto.ToDate.Date;
    var taskQueue = new Queue<TaskItem>(tasks);

    while (date <= end)
    {
        int remaining = dto.WorkHoursPerDay;
        var dayTasks = new List<dynamic>();
        while (remaining > 0 && taskQueue.Any())
        {
            var tk = taskQueue.Peek();
            int take = Math.Min(remaining, (int)Math.Ceiling(tk.EstimatedHours));
            dayTasks.Add(new { taskId = tk.Id, title = tk.Title, allocatedHours = take });
            remaining -= take;
            // assume each task estimatedHours <= 1 (default 1) so we dequeue
            taskQueue.Dequeue();
        }
        days.Add(new { date = date.ToString("yyyy-MM-dd"), tasks = dayTasks });
        date = date.AddDays(1);
    }

    return Results.Ok(new { projectId = proj.Id, schedule = days });
}).RequireAuthorization();

app.Run("http://localhost:5001");

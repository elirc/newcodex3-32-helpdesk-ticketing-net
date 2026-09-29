var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var tickets = new List<Ticket>
{
    new("tic-1", "customer@example.com", "Cannot access invoice", TicketStatus.Open, TicketPriority.High, "agent-1", DateTimeOffset.UtcNow.AddMinutes(45)),
    new("tic-2", "dev@example.com", "Webhook is failing", TicketStatus.Pending, TicketPriority.Normal, null, DateTimeOffset.UtcNow.AddHours(2))
};
var comments = new List<TicketComment>();

app.MapGet("/api/tickets", () => Results.Ok(tickets));
app.MapPost("/api/tickets", (CreateTicket input) =>
{
    var ticket = new Ticket($"tic-{tickets.Count + 1}", input.RequesterEmail, input.Subject, TicketStatus.Open, input.Priority, null, DateTimeOffset.UtcNow.Add(SlaFor(input.Priority)));
    tickets.Add(ticket);
    return Results.Created($"/api/tickets/{ticket.Id}", ticket);
});

app.MapPost("/api/tickets/{ticketId}/comments", (string ticketId, AddComment input) =>
{
    if (!tickets.Any(ticket => ticket.Id == ticketId)) return Results.NotFound();
    var comment = new TicketComment($"com-{comments.Count + 1}", ticketId, input.AuthorId, input.Body, input.Internal, DateTimeOffset.UtcNow);
    comments.Add(comment);
    return Results.Created($"/api/tickets/{ticketId}/comments/{comment.Id}", comment);
});

app.MapPatch("/api/tickets/{ticketId}/status", (string ticketId, ChangeTicketStatus input) =>
{
    var ticket = tickets.FirstOrDefault(item => item.Id == ticketId);
    if (ticket is null) return Results.NotFound();
    ticket.Status = input.Status;
    return Results.Ok(ticket);
});

app.MapGet("/api/sla/breaches", () =>
    Results.Ok(tickets.Where(ticket => ticket.Status == TicketStatus.Open && ticket.FirstReplyDue < DateTimeOffset.UtcNow)));

app.Run();

static TimeSpan SlaFor(TicketPriority priority) => priority switch
{
    TicketPriority.Urgent => TimeSpan.FromMinutes(15),
    TicketPriority.High => TimeSpan.FromHours(1),
    TicketPriority.Normal => TimeSpan.FromHours(4),
    _ => TimeSpan.FromHours(24)
};

class Ticket(string id, string requesterEmail, string subject, TicketStatus status, TicketPriority priority, string? assigneeId, DateTimeOffset firstReplyDue)
{
    public string Id { get; } = id;
    public string RequesterEmail { get; } = requesterEmail;
    public string Subject { get; } = subject;
    public TicketStatus Status { get; set; } = status;
    public TicketPriority Priority { get; } = priority;
    public string? AssigneeId { get; } = assigneeId;
    public DateTimeOffset FirstReplyDue { get; } = firstReplyDue;
}
record TicketComment(string Id, string TicketId, string AuthorId, string Body, bool Internal, DateTimeOffset CreatedAt);
record CreateTicket(string RequesterEmail, string Subject, TicketPriority Priority);
record AddComment(string AuthorId, string Body, bool Internal);
record ChangeTicketStatus(TicketStatus Status);
enum TicketStatus { Open, Pending, Resolved, Closed }
enum TicketPriority { Low, Normal, High, Urgent }

# Helpdesk Ticketing .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs), 65 lines of ASP.NET Core minimal APIs over in-memory `List<T>` collections, targeting `net8.0`. This guide traces it, compares it with the TypeScript twin (`newcodex3-32-helpdesk-ticketing`), and gives exercises you can do by reading or with a local .NET 8 SDK.

Nothing in this repo was built or run for this guide. Statements about framework defaults are marked **(verify)**: check them against the ASP.NET Core docs for your SDK version, or run the exercise that tests them.

## 1. Program.cs Trace

| Lines | What it does | Notes |
| --- | --- | --- |
| 1-4 | Builder, a CORS default policy allowing any origin, header, and method; `UseCors()` | No auth, no security headers, no exception middleware beyond the defaults |
| 6-11 | Two seed tickets (due 45 minutes and 2 hours after start) and an empty `comments` list | Plain `List<T>` shared by all requests |
| 13 | `GET /api/tickets` returns all tickets | No paging or sorting |
| 14-19 | `POST /api/tickets` builds a ticket with ID `tic-{Count+1}`, status `Open`, deadline `UtcNow + SlaFor(priority)`, and returns `Results.Created` with a Location header | No validation of email or subject |
| 21-27 | `POST /api/tickets/{ticketId}/comments` returns 404 if the ticket is missing, else stores the comment and returns 201 | `AuthorId` and `Internal` come from the body |
| 29-35 | `PATCH /api/tickets/{ticketId}/status` overwrites `Status` | Any transition allowed |
| 37-38 | `GET /api/sla/breaches` returns `Open` tickets with `FirstReplyDue < UtcNow` | Pull-only; `Pending` never breaches |
| 42-48 | `SlaFor`: `Urgent` 15 min, `High` 1 h, `Normal` 4 h, anything else 24 h | The TypeScript twin has no equivalent; it uses a flat 60 minutes |
| 50-59 | `Ticket` class with a primary constructor; only `Status` has a setter | Immutability by default, one deliberate mutable field |
| 60-65 | Records for the comment and the three request bodies; two enums | `Internal` is a `bool`, so it defaults to `false` (public) when omitted |

There is no route that reads comments, so internal notes cannot leak today. The first read route someone adds must filter them.

## 2. Behaviour to Expect (read, not run)

| Request | Expected result |
| --- | --- |
| Body with `"priority": "High"` | Binding failure (400) unless a string enum converter is configured. By default System.Text.Json reads and writes enums as **numbers** **(verify)** |
| Body missing `requesterEmail` | The record parameter is bound as `null` and the ticket is created. In .NET 8 a missing constructor parameter is not an error by default **(verify)** |
| Malformed JSON | 400 from minimal-API body binding **(verify)** |
| Unknown ticket on comment or status | `Results.NotFound()`: 404 with an empty body |
| Status moved `Closed` to `Open` | 200; nothing prevents it |
| `GET /health` | 404; this twin has no health route (the TypeScript one does) |

## 3. Cross-Stack Comparison

| Concern | .NET twin (this repo) | TypeScript twin |
| --- | --- | --- |
| Validation | None beyond JSON binding | zod: email format, subject at least 5 characters |
| Priority type | `TicketPriority` enum | free `string` |
| SLA | Priority-based (`SlaFor`) | Flat 60 minutes |
| Invalid input | 400 from binding **(verify)** | 500 HTML (verified by running it) |
| Enum wire format | numbers by default **(verify)** | strings |
| Created response | 201 + Location header | 201, no Location |
| Shared state | `List<T>` touched from thread-pool threads, which is **not thread-safe** for concurrent `Add` | Single-threaded event loop, so no interleaving |
| Mutability | Only `Status` settable | All fields mutable |
| Health route | none | `/health` |

Each side has one thing the other should copy: the twin's priority SLA and the TypeScript validation.

## 4. Exercises

**N1. Read the defaults.** Goal: confirm or correct the four **(verify)** rows in section 2. Check: with a .NET 8 SDK, `dotnet run` the server and send each request with `curl`. Record the actual status codes in a table.

**N2. String enums.** Goal: call `builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()))`. Check: `GET /api/tickets` shows `"status":"Open"`, and posting `"priority":"Urgent"` produces a deadline 15 minutes out.

**N3. Validate input.** Goal: reject an empty or malformed `RequesterEmail` and a `Subject` shorter than 5 characters with `Results.ValidationProblem(...)`, matching the TypeScript rules. Check: a missing email returns 400 with a problem-details body, not a ticket with a `null` email.

**N4. Thread safety.** Goal: explain why two concurrent `POST /api/tickets` calls can produce duplicate IDs or a corrupted list, then fix it with a `lock` around read-count-and-add, or with `ConcurrentDictionary` plus `Interlocked.Increment` for IDs. Check: write the race down as an interleaving: thread A reads `Count = 2`, thread B reads `Count = 2`, both create `tic-3`.

**N5. Transition rules.** Goal: add a `static bool CanMove(TicketStatus from, TicketStatus to)` and return `Results.Conflict()` for forbidden moves. Check: `Closed` to `Open` returns 409 and the ticket keeps `Closed`.

**N6. Customer-safe reads.** Goal: add `GET /api/tickets/{id}/comments?view=customer` that projects to a `CustomerComment(string Body, DateTimeOffset CreatedAt)` record. Check: the customer type has no `Internal` or `AuthorId` property at all, so it cannot leak them.

**N7. Testable clock.** Goal: replace `DateTimeOffset.UtcNow` with an injected `TimeProvider` (added in .NET 8). Check: a test using a fake provider advanced past the deadline sees the ticket in `/api/sla/breaches`.

## 5. Production Checklist

- Separate agent and customer DTOs (N6).
- A business-hours SLA calculator built on `SlaFor`, with pause states for `Pending`.
- Inbound email idempotency keyed on Message-ID.
- Authentication, plus authorization for agent-only routes. Derive `AuthorId` from the user, never from the body.
- A persisted store (EF Core) to replace the `List<T>` fields, which fixes N4 as a side effect.
- An event table for status, assignment, and breach history.

## 6. Interview Prompts

- How do you prevent internal notes from leaking? (Answer with types, as in N6.)
- Why should SLA checks run in a background job, and how do you avoid alerting twice for one breach?
- How do you reopen a resolved ticket from an inbound email reply?
- Why is a static `List<T>` safe enough in Node but not in ASP.NET Core?

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` and the TypeScript twin. No `dotnet` commands were run. The client (`client/`) is a hardcoded mock that does not call the API. Its `tsconfig.json` extends `../../../tsconfig.base.json`, which only exists inside the parent monorepo, and its `package.json` pins every dependency to `latest`.

# 32. Helpdesk Ticketing (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app for support tickets: intake, priorities, public versus internal comments, status changes, and SLA breach detection. It is the .NET twin of `newcodex3-32-helpdesk-ticketing`.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 65 lines: list and create tickets, add comments, change status, and list SLA breaches. State is held in in-memory `List<T>` fields |
| `server/HelpdeskTicketing.Api.csproj` | Web SDK project, `net8.0`, nullable and implicit usings enabled, no package references |
| `client/` | A hardcoded support-queue mock; it does not call the API |
| `docs/upskill.md` | Line-by-line trace, cross-stack comparison, exercises, and production checklist |

What it does well: deadlines depend on priority (`SlaFor`: 15 minutes for Urgent up to 24 hours for Low), and create returns 201 with a Location header.

What is missing: input validation, authentication, a route to read comments, transition rules (any status can move to any other), assignment and canned-reply routes, a health route, and thread-safe storage.

## Running it

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK. The client's `tsconfig.json` extends a base file that only exists in the parent monorepo.

Start with [docs/upskill.md](docs/upskill.md).

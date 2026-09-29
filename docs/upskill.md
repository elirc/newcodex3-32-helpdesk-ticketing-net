# Helpdesk Ticketing .NET Upskill Notes

## Core patterns

- Keep internal notes out of customer-facing APIs and emails.
- Compute SLA deadlines from priority, tier, and business-hours calendars.
- Store ticket events for status changes, assignment, priority changes, and SLA breaches.
- Process email notifications through an outbox or background worker.

## Production checklist

- Add separate agent and customer DTOs.
- Add business-hours SLA calculator.
- Add inbound email idempotency with Message-ID.
- Add authorization for agent-only operations.

## Interview prompts

- How do you prevent internal notes from leaking?
- Why should SLA checks run in a background job?
- How do you reopen a resolved ticket from an inbound email?

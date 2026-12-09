# AI usage

## Tools used
- Claude (Anthropic) — generated the first version of the backend and frontend from the system design document, then was used again to review the code against the requirements, run it, and fix the bugs listed below.

## Where AI was used
- Solution structure, domain model, command/query handlers, EF Core mapping, middleware.
- React pages and API client.
- Draft of README and DECISIONS.md.

## Mistakes found in AI output / design doc, and fixes
- Design doc used Redis `INCR` for receipts, which can create gaps → replaced by a per-branch counter updated inside the payment transaction.
- Design doc's receipt example (11 chars, `DHK00000042`) conflicts with "10-digit" and `VARCHAR(10)` → 10-digit per-branch number.
- `backend/StudentFee.sln` had doubled carriage returns (`\r\r\n`), so `dotnet restore/build` failed with `MSB5010: No file format header found` → line endings repaired.
- Student list hid students enrolled at other branches by default, but a student may pay at any branch counter (FR-06 says "list all students") → list now shows everyone; a checkbox filters to the selected branch.
- Setup page: `CourseFeeRow` used the fee in its React `key`, so the row remounted after saving and the "Saved" confirmation never appeared → key is now the course id and the input re-syncs with the saved fee.
- Payment form: the native `max=due` attribute made the browser block the submit, so our clear overpayment message (and the server's 422 message) never showed → forms use `noValidate`.

## What I verified myself
- Domain logic (discount rounding .5, overpayment, reversal-once, snapshot after fee change, Dhaka midnight boundaries) compiled and checked.
- Payment/reversal SQL strategy (Redis lock + `SELECT … FOR UPDATE` + per-branch counter row) run on real PostgreSQL 16 + Redis 7: 40 concurrent payments on one student with due 1000 → exactly 10 succeed, 30 rejected (422); 200 concurrent payments over 50 students / 2 branches → receipts 1..N gap-free and unique per branch; 10 concurrent reversals of one payment → 1 success, 9 × 409; a reversed receipt number is never reused.
- UI flow in a real browser (Playwright, browser timezone deliberately set to America/New_York): setup, enroll with .5 rounding preview, fee change after enrolment, double-click on Pay and Reverse, overpayment message, reversal reason, Dhaka time display, daily report counts, search.

## Limits of the verification
- The automated checks above ran the payment/reversal SQL strategy and the UI against a mock API in a sandbox; the full .NET solution (`dotnet build`, `dotnet test`, running the API) was built and run on my own machine.
- There are no Testcontainers integration tests in the repository yet (see DECISIONS.md → Production improvements).

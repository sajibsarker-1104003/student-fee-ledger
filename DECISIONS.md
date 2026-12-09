# Decisions

## Architecture
- **Pragmatic CQRS + Clean Architecture** with MediatR. Commands own business transactions; queries are read-only, `AsNoTracking`, projected to DTOs. One `AppDbContext` is used for both sides (separate Read/Write contexts add ceremony without benefit at this scale; queries are strictly no-tracking).
- Money rules live in the **Domain** (`FeeCalculator`, `PaymentRules`, `Student.Enroll`, `Payment.Reverse`). The UI fee preview is display only; the server is authoritative.
- Controllers are thin; a middleware maps domain exceptions to 400 / 404 / 409 / 422 / 503 with `{ code, message }`.

## Money & rounding
- All amounts are `long` whole Taka (BIGINT). Discount = `Round(totalFee × pct / 100, AwayFromZero)` using `decimal`.
- Course fee is snapshotted into `student_courses.fee_at_enrollment`; `students.total_*` are stored, so a later fee change never alters payable.

## Concurrency (payment + reversal)
Three layers, in order:
1. **Redis lock** `lock:student:{id}` (SET NX PX + token-checked Lua release) — serialises money operations per student across app instances. Fail-safe: if Redis is down the payment is rejected (503).
2. **DB transaction** around check-and-insert.
3. **`SELECT … FOR UPDATE` on the student row** — correctness backstop even if the Redis lock expired or misbehaved.

Due is calculated *after* the lock: `total_payable − SUM(non-reversed payments)`.

## Receipt numbers (deliberate deviation from the design doc)
The design doc suggests Redis `INCR`. That can leave **gaps** (number consumed, DB insert then fails), which contradicts the "gap-free" requirement. Instead a per-branch counter row (`branch_receipt_counters`) is incremented **inside the payment transaction**; a rollback also rolls back the number, so receipts are gap-free and unique across instances.
- Format: **10-digit zero-padded number per branch** (`0000000042`), unique on `(branch_id, receipt_number)`. The doc's example `DHK00000042` is 11 chars and conflicts with the 10-digit requirement and `VARCHAR(10)`; the requirement text wins.
- Trade-off: payments of one branch briefly serialise on the counter row. Fine for hundreds per minute.
- Reversed receipts keep their number; numbers are never reused.

## Reversal & reports
- Payment rows are never deleted. `payment_reversals.payment_id` is unique → a second reversal returns **409**, even under a race.
- Daily report (Asia/Dhaka): payments counted on `received_at` day for the collecting branch; reversals on `reversed_at` day. Reversed payments stay in the day they were received, so past reports are immutable. Net = collected − reversed.

## Time
- Stored as UTC `timestamptz`. Business day uses a fixed UTC+6 offset (Bangladesh has no DST), avoiding dependence on tzdata in containers. UI formats with `Intl` and `timeZone: 'Asia/Dhaka'`.
- `receivedAt` in the future → 400.

## Other
- Schema via `EnsureCreated` (no migrations) to keep setup one command. **Production:** use EF migrations.
- Redis lock is single-node, not full RedLock. **Production:** managed Redis + fencing, or rely on the row lock alone.
- FluentValidation not used; validation is in handlers/domain to keep the surface small.
- `UNIQUE(mobile, program_id)` as in the design (409 on duplicate enrolment).
- Student list is filtered to the selected branch by default; "Show all branches" removes the filter.

## Deviations from the design document
| Design document | This implementation | Why |
|---|---|---|
| Redis `INCR` for receipts | per-branch counter row inside the payment transaction | no gaps when an insert fails |
| `DHK00000042` receipt format | 10-digit number per branch | requirement says 10-digit and the column is `VARCHAR(10)` |
| globally unique receipt number | unique per `(branch, receipt number)` | numbers are sequential per branch |
| separate Write / Read DbContext | one `AppDbContext`, queries use `AsNoTracking` + projection | less ceremony at this scale |
| FluentValidation + ValidationBehavior | validation in handlers and domain | smaller surface; same HTTP results |
| TransactionBehavior | each command handler owns its transaction | payment needs lock → transaction → row-lock ordering |
| RedLock.net | single-node Redis lock + `SELECT … FOR UPDATE` backstop | correctness does not depend on Redis alone |
| Testcontainers integration tests | domain unit tests only | not done; listed below |

## Production improvements
EF migrations, integration tests with Testcontainers (concurrent payment and reversal tests — the main gap today), auth + audit log of who collected/reversed, idempotency keys on payment POST, metrics/tracing, rate limiting.

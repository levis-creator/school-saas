# Load tests (k6)

Soma's load profile targets the §17 SLO: p95 < 400 ms for read endpoints,
< 1% error rate. These k6 scripts exercise the hot paths.

## Prerequisites

- [k6](https://k6.io/docs/get-started/installation/) installed
- A reachable Soma API (local docker compose, staging, or production)
- A seeded school + owner credentials (the dev seeder creates `kilimani` /
  `owner@kilimani.local`)

## Run

```bash
# Local
k6 run tests/load/login_and_list.js

# Staging
k6 run \
  -e BASE_URL=https://kilimani.staging.soma.co.ke \
  -e OWNER_EMAIL=owner@kilimani.local \
  -e OWNER_PASSWORD=<vault-secret> \
  tests/load/login_and_list.js

# Save metrics to JSON for offline analysis
k6 run --out json=results.json tests/load/login_and_list.js
```

## What "passing" means

Each script declares thresholds (`options.thresholds`). k6 exits non-zero
if any threshold fails, so the same script doubles as a CI gate:

```bash
k6 run tests/load/login_and_list.js && echo "SLO met"
```

## Scenarios

| Script | Profile | Asserts |
|---|---|---|
| `login_and_list.js` | Login → list students; ramp 0 → 200 VUs over 4 min | p95 login < 600 ms, p95 students < 400 ms, errors < 1% |

Add more scripts here as new hot paths emerge (M-Pesa STK Push, report card
generation, bulk SMS dispatch). Keep one user-journey per file so the
threshold table stays self-documenting.

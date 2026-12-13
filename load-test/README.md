# BloodDonationApp - Performance & Scalability Load Testing (k6)

This directory contains automated performance and load test scripts built with **Grafana k6** to evaluate the scalability, throughput, latency, and rate-limiting resilience of **BloodDonationApp**.

---

## 1. Prerequisites

### Install k6
- **Windows (winget)**:
  ```powershell
  winget install k6 --source winget
  ```
- **Windows (Chocolatey)**:
  ```powershell
  choco install k6
  ```
- **macOS (Homebrew)**:
  ```bash
  brew install k6
  ```
- **Linux (Debian/Ubuntu)**:
  ```bash
  sudo gpg -k
  sudo gpg --no-default-keyring --keyring /usr/share/keyrings/k6-archive-keyring.gpg --keyserver hkp://keyserver.ubuntu.com:80 --recv-keys C5AD17C747E3415A3642D57D77C6C491D6AC1D69
  echo "deb [signed-by=/usr/share/keyrings/k6-archive-keyring.gpg] https://dl.k6.io/deb stable main" | sudo tee /etc/apt/sources.list.d/k6.list
  sudo apt-get update && sudo apt-get install k6
  ```

---

## 2. Running the Application

Before running the load test, start the application in the **Development** environment so that test seed credentials and in-memory caches are available:

```powershell
cd BloodDonationApp
dotnet run --environment Development
```

By default, the application listens on `http://localhost:5000` (or `https://localhost:5001`).

---

## 3. Running the Load Test

In a new terminal window, navigate to the `load-test` folder (or workspace root) and execute `load-test.js`:

```powershell
# From the repository root:
k6 run load-test/load-test.js

# Or from the BloodDonationApp folder:
k6 run ../load-test/load-test.js

# If testing a custom URL (e.g., HTTPS or remote host):
k6 run -e BASE_URL=http://localhost:5000 load-test/load-test.js
```

### Test Configuration:
- **Virtual Users (VUs)**: 50 concurrent users
- **Duration**: 1 minute (`1m`)
- **Endpoints Tested**:
  1. `GET /Home/Index`: Public blood stock landing page (accelerated with `IMemoryCache` for 30s).
  2. `GET /api/v1/requests`: Authorized blood requests API endpoint queried with a real-time JWT token.
  3. `GET /api/v1/requests/1/recommendations`: Algorithmic donor matching endpoint utilizing SQL query pushdown and top-20 ranking.

---

## 4. Key Performance Metrics Explained

Upon completion, k6 outputs a summary table. The key metrics mapped to performance criteria are:

| Metric | k6 Metric Name | Description |
| :--- | :--- | :--- |
| **Average Latency** | `http_req_duration (avg)` | Mean response time across all HTTP requests. |
| **p95 Latency** | `http_req_duration (p(95))` | 95th percentile response time (95% of requests completed faster than this). |
| **Throughput (RPS)** | `http_reqs (rate)` | Total HTTP requests processed per second (`req/s`). |
| **Error Rate** | `http_req_failed` | Percentage of failed HTTP requests (status >= 400, excluding expected rate limits). |

---

## 5. Recorded Load Test Results (Grafana k6 v2.4.0)

Both runs executed `load-test/load-test.js` (`50` virtual users, `1m` duration, `Debug` configuration against local SQLite in `Development` environment on the same host):

### Benchmark Summary Table

| Test Run / Scenario | Virtual Users (VUs) | Duration | Average Latency (`http_req_duration avg`) | p95 Latency (`http_req_duration p95`) | Requests Per Second (`http_reqs`) | Check Pass Rate | `http_req_failed` (Non-2xx) | Notes |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **Before (`f74fb51` Baseline)** | 50 | 1m | 1,530 ms (`1.53s`) | 3,600 ms (`3.60s`) | 26.16 req/s (`1,651` reqs) | 100.00% (`2,201/2,201`) | 33.31% (`550/1,651`) | In-memory donor filtering, no stock caching, no indexes; `/recommendations` route absent (`404`); `avg=1.96s` on `200 OK` responses. |
| **After (`main` `d602f95`)** | 50 | 1m | **322.27 ms** | **944.96 ms** | **75.34 req/s** (`4,615` reqs) | **100.00%** (`6,153/6,153`) | 64.48% (`2,976/4,615`) | SQL pushdown, `IMemoryCache`, composite indexes, `AsNoTracking()`; all `2,976` non-2xx responses were intentional `HTTP 429` from `ApiPolicy` (`100 req/min/IP`); `0` `5xx` errors. |

### Measured Comparison Highlights:
1. **$4.75\times$ Faster Average Latency**: Overall `http_req_duration` average dropped from `1.53s` to `322.27 ms` (`3.01\times` faster even when comparing only `expected_response:true` `200 OK` pages: `1.96s` $\rightarrow$ `650.72 ms`).
2. **$3.81\times$ Lower p95 Tail Latency**: 95th-percentile latency dropped from `3.60s` to `944.96 ms` (`iteration_duration avg`: `5.60s` $\rightarrow$ `1.96s`).
3. **$2.88\times$ Higher Throughput**: Processed `4,615` requests (`75.34 req/s`, `1,538` iterations) vs `1,651` requests (`26.16 req/s`, `550` iterations) in 1 minute.
4. **Rate Limiter Verified Under Load**: `ApiPolicy` enforced `100` API requests/min/IP cleanly (serving `HTTP 429` in `~2 ms` with `100%` of `k6` checks passing and zero `5xx` errors).

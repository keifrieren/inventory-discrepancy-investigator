# 05. Deployment and recovery

Use the local Compose workflow until the API, worker, and migrations can start reproducibly. Add CI to build and run tests against PostgreSQL. Build an image from the tested code. Treat the database migration as a deployment step with its own logs and outcome.

Track request and case IDs in logs. Measure how long investigations spend waiting in the queue, how often tools fail, and how often the investigator escalates. Store model latency and estimated cost alongside evaluation results so you can compare model runs with the rules baseline.

**Try** Back up a synthetic ledger, restore it to a fresh database, and verify balances, open cases, and correction history. Then stop a worker and trace a recovered job using its ID.

**Explain** How would you tell whether the web process is alive, the database is reachable, and the job queue is progressing? Which of those signals should change when only the worker is stopped?

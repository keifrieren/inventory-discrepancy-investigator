# 03. Jobs and the AI investigator

Once cases exist, add an investigation job in the same transaction that opens a case. A worker claims one job, writes a lease expiry, then runs the investigation. A restarted worker can claim an expired job. Associate outcomes with stable case and run IDs so a retried job cannot create duplicate results.

Start with C# tools such as `GetCaseSnapshot`, `ListRecentMovements`, and `FindShipment`. Each call accepts a case-scoped request, validates scope on the server, and returns evidence IDs. The model selects the next tool based on the previous result. It can produce a correction proposal, request a recount, or escalate. Put the tool name, run ID, evidence, and result in the decision history. Keep model calls outside open database transactions.

**Example** The case shows a 12-unit shortage. Query recent movements, then look up a shipment only if the evidence suggests a posting gap. If the shipment is missing or two records disagree, escalate. The rules version gives you a baseline for checking whether the model adds value.

**Try** Design one case with a clear source document and one with conflicting evidence. Stop the worker while a job is leased and make sure the case eventually gets one recorded outcome.

**Explain** Why does retrying a model call differ from retrying a stock update? What should happen when a model cites an evidence ID from another case?

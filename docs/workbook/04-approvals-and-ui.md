# 04. Approvals and the supervisor UI

A proposal describes a possible change and the ledger revision it assumed. An authenticated supervisor reviews the proposal and evidence. The backend serializes approval against movements for the same warehouse and SKU, checks the revision, and appends the correction and audit outcome together.

Extend the Blazor discrepancy queue and case detail. Show expected and observed counts, evidence, proposal, and review history. Use standard HTML forms and server-side validation for approve and reject. Label controls for keyboard users and show validation errors near the field.

**Try** Build three tests. An operator is denied when trying to approve. A later receipt makes a proposal stale. Two supervisors approving concurrently create a single correction.

**Explain** Why must permission be checked inside the server action? What consistency problem appears if the audit record and stock correction are written in separate transactions?

## Important Workflows

### Grievance routing

`CaseService.ResolveRoute` preserves nullable database targets as `null`. Routing tries an explicit user first, then an eligible user with the configured role, and finally an eligible user with the configured designation. Do not use `Convert.ToString` for nullable routing targets because it converts SQL `NULL` to an empty string, bypasses fallback routing, and can violate the `grievances.current_assignee_id` foreign key.

Named users on category routing rules must be active and must match every selected jurisdiction and target-designation filter. `AdminMasterEndpoints.ValidateRoutingUserTargetFilters` enforces this during both create and update so direct API calls cannot persist an option the filtered admin form would not offer.

### Reporting-manager selection

`AdminAccessEndpoints.LoadEligibleManagerOptions` is the shared source for the eligible-manager API and create/update validation. It first offers active officers holding the designation's configured reporting designation within the selected jurisdiction's ancestor hierarchy. When none exist, it exposes other higher-ranked authorities within the same hierarchy and returns fallback metadata and a warning. Candidate visibility still follows the acting administrator's protected-user, organisation, jurisdiction, rank, and permission ceiling.

### Officer transfer approval

An officer may request only a target designation ranked above their own. `CaseEndpoints.FindTransferApprover` sends the request to the active direct manager when that manager is higher-ranked and has `CASE_TRANSFER_DECIDE`; otherwise it walks the requester's jurisdiction and ancestor jurisdictions and chooses the nearest lowest-ranked eligible higher authority. The saved `approver_id` remains the object-level authorization boundary for listing receiving officers and deciding the request.

### Refresh-token rotation

`SessionService.Rotate` inserts the replacement refresh-token row before setting the old row's `replaced_by_token_id`. The column references `refresh_tokens.id`, and SQLite foreign keys are immediate, so reversing this order makes every valid refresh fail. Both writes remain in one transaction.

## Important API Contracts

SQLite primary-key and unique-constraint failures map to HTTP 409 with `DUPLICATE_RECORD`. Other SQLite constraint failures are internal data-integrity errors and must not be reported as duplicates.

## Important Change History

- 2026-07-24: Aligned .NET manager selection, routing-rule named-user validation, seeded officer hierarchies, and transfer-approval fallback behavior with the Node backend.
- 2026-07-24: Corrected null-preserving grievance routing, refresh-token rotation ordering, and SQLite constraint error classification after validating the complete 97-route API flow.

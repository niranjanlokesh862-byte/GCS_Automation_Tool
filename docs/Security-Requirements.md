# Security Requirements — GCS Automation Tool

## Implemented Foundation Controls (Phase 1)

1. **Zero Credential Persistence:** `StudioSessionMetadata` and all other SQL Server tables strictly exclude passwords, OTPs, cookies, and auth tokens (verified by automated Architecture and Integration tests).
2. **Volatile Protected Memory:** `InMemoryVolatileCredentialStore` encrypts Studio credentials in memory via `IDataProtectionProvider` with explicit TTL and job-completion clearing.
3. **Secret Redaction:** `RegexSecretRedactor` scrubs passwords, OTPs, cookies, and bearer tokens before `AuditEvents`, exceptions, or SignalR notifications.
4. **Append-Only Audit Trail:** `GcsDbContext.SaveChangesAsync` rejects any `Modified` or `Deleted` state transitions on `AuditEvent` entities.
5. **Authentication & RBAC:** `CompanyAuthenticationHandler` integrates company-approved identity headers/OIDC and fails closed in non-development environments when unconfigured.
6. **.NET 10 LTS Runtime Standard:** Solution targets supported .NET 10 LTS (Long Term Support through November 2028), eliminating unsupported STS runtime security risks.

## Upcoming Phase Security Controls

- **Phase 2:** Upload magic-byte/content verification, immutable original archival, and company-approved malware scanning integration.
- **Phase 3:** SSRF/DNS-rebinding prevention and approved internal/private Studio URL allowlisting.
- **Phase 9:** Screenshot credential/OTP masking and evidence integrity hashing.

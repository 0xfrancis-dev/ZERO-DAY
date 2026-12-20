# Shared API Contract (Initial)

This document defines cross-platform expectations, not final endpoint implementations. Agent 1 owns the Laravel API design and must update this contract before introducing incompatible changes.

## Authority

Laravel is the source of truth for identity, course progress, assessment results, certificates, achievements, and career progression. Game and mobile clients are consumers; they cannot authoritatively issue rewards.

## General conventions

- Use HTTPS outside local development.
- Use JSON request and response bodies.
- Use stable opaque IDs.
- Use ISO 8601 timestamps in UTC.
- Return consistent validation and authorization errors.
- Never include secrets or private account data in public responses.

## Initial resource concepts

### Account / profile
- user ID
- display name
- email (private; only return where authorized)
- profile summary
- created and updated timestamps

### Course progress
- course ID
- enrollment/progress status
- completed lesson IDs
- progress percentage
- last activity timestamp

### Assessment
- assessment ID
- submitted answers
- server-calculated score
- pass/fail outcome
- completion timestamp

### Certificate
- certificate ID
- owner ID
- course or achievement reference
- issue timestamp
- public verification code or URL
- status (valid, revoked, expired if expiry is implemented)

### Game progression
- player profile ID
- rank and progression state
- mission outcomes
- eligible rewards
- server-validated qualification evidence

## Security requirements

- Authenticate protected requests.
- Authorize access to each user's records.
- Validate all input on the server.
- Rate-limit authentication, assessment submission, and public verification endpoints.
- Public certificate verification must reveal only the minimum information needed to establish authenticity.
- Never trust client-supplied scores, certificate status, salary, rank, or promotion eligibility.

## Error shape (proposed)

```json
{
  "message": "A human-readable explanation.",
  "errors": {}
}
```

## Versioning

Agent 1 should document the chosen API versioning strategy and publish endpoint specifications before Agent 2 or Agent 3 depend on new endpoints. Breaking changes require coordination and a migration note.

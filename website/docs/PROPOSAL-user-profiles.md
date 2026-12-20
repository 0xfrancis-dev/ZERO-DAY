# Proposal (needs owner approval): `user_profiles` table
The contract lists `user_profiles` but gives no columns and says schema needs owner approval. Nothing is implemented. Stage 2 only lets a user change `users.name`.

Suggested minimal columns: `user_id` (unique FK), `bio` (nullable, max 500), `country_code` (nullable, 2 chars), `avatar_path` (nullable, deferred until upload handling is designed), `portfolio_visibility` (`private` default | `public`), timestamps.
Privacy: all fields private by default; nothing public except what the user opts into; certificate verification never reads this table.
Impact: website and mobile read and edit through `GET/PATCH /profile` (extra optional fields, backwards compatible); the game ignores it. Tests: ownership, validation, default privacy. Reply approve/amend and I will implement it in Stage 3.

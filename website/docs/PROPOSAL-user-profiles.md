# `user_profiles` table: APPROVED 2026-12-20 and implemented in Stage 3 prep
Owner approved the minimal table with all fields optional and user-controlled visibility defaulting to private. Implemented as migration `2026_12_20_000005_create_user_profiles_table.php`, `UserProfile`, `ProfileService`, `PATCH /api/v1/profile`, and the website `/profile` page. Original proposal text follows.

The contract lists `user_profiles` but gives no columns and says schema needs owner approval. 

Suggested minimal columns: `user_id` (unique FK), `bio` (nullable, max 500), `country_code` (nullable, 2 chars), `avatar_path` (nullable, deferred until upload handling is designed), `portfolio_visibility` (`private` default | `public`), timestamps.
Privacy: all fields private by default; nothing public except what the user opts into; certificate verification never reads this table.
Impact: website and mobile read and edit through `GET/PATCH /profile` (extra optional fields, backwards compatible); the game ignores it. Tests: ownership, validation, default privacy. Reply approve/amend and I will implement it in Stage 3.

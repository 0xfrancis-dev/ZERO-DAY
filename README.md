# ZERO//DAY: GHOST PROTOCOL

**Tagline:** LEARN. INVESTIGATE. DEFEND. ADVANCE.

ZERO//DAY is a connected cybersecurity-learning ecosystem consisting of a first-person Unity game, a public learning website, and a React Native mobile app.

## Repository structure

- `website/` — Laravel + React + Inertia + Tailwind + Vite + SQLite (Agent 1)
- `mobile-app/` — React Native + Expo + TypeScript (Agent 2)
- `game/` — Unity game and C# learning engine (Agent 3)
- `shared/` — API contracts, schemas, and cross-platform rules
- `docs/` — architecture, setup, integration, and release documentation

## Branch workflow

- `main` is the stable integration branch.
- `website`, `mobile-app`, and `game` are the dedicated work branches.
- Each agent works only in their assigned product directory unless the project owner approves otherwise.
- Changes are proposed for review before merging into `main`.
- Shared contracts are coordinated through `shared/`; do not change them unilaterally.

## Technology decisions

- Website/backend: Laravel, React, Inertia, Tailwind CSS, Vite, SQLite.
- Mobile: React Native, Expo, TypeScript.
- Game: Unity and C#.
- Laravel is the authoritative service for accounts, learning progress, assessments, certificates, and cross-platform progression.

## Safety and integrity

The game's terminal is a fictional, simulated learning environment. It must not execute arbitrary host operating-system commands or perform real attacks. The server validates assessments and awards certificates; clients must never self-award credentials, promotions, or rewards.

## Getting started

Read [Architecture](docs/ARCHITECTURE.md), [API Contract](shared/API_CONTRACT.md), and the agent instructions in `docs/agents/` before development.

## Hardware constraint

Development should remain practical on a Windows laptop with approximately 4 GB RAM and limited storage. Prefer lightweight dependencies and physical-device testing over running heavy emulators.

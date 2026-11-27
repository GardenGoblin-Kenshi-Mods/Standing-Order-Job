# Agent notes — Standing Order Job

- Prefer project-wide skills if this mod is checked out as part of a superproject.
- Treat `docs/behaviors.md` as the behavioral North Star; update it alongside any behavior change, verify against its Verification Matrix, and keep `README.md` (`## Features`) synchronized with `.copier-answers.yml`.
- Keep gameplay logic in `src/`; keep packaging in `tools/` and free of `KENSHI_PATH` dependencies so CI succeeds.
- Follow clear, domain-accurate C# naming (keep Meitou terms like `world`, `slot`, `cold`, `lastingId`; avoid cryptic single-letter indices like `k` or ambiguous names like `run`; follow Factory `docs/coding-style.md` when working in the superproject).
- Keep documentation links standalone-repo-safe (no monorepo-relative `../<sibling>/...` paths or placeholder store URLs).
- Run local verification tests with `MEITOU_CLIENT_ROOT` set via `./tools/test.sh` (not run in GHA CI); after package-affecting changes, run `./tools/package.sh` then `./tools/stage.sh` with `MEITOU_CLIENT_ROOT` and `KENSHI_PATH` set.
- Gate diagnostics behind `MEITOU_STANDING_ORDER_JOB_DEBUG=1`; never spam the player with debug messages.
- Do not commit original Kenshi files, Workshop downloads, saves, or credentials.
- Prefer Conventional Commits (`feat:`, `fix:`, …) so `release-please` tracks SemVer releases and `CHANGELOG.md` cleanly.

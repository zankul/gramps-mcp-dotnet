# Changelog

All notable changes to this project are documented here. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.0.3] - 2026-12-26

### Fixed
- `gramps_query` and `gramps_count` failed with `422 query: gql: Unknown field.` on Gramps Web API
  3.26 and newer, which removed the GQL language. Both now use its replacement, GOQL. (#11, #12)
- Error messages from newer Gramps Web versions include the actual cause (e.g. the column of a syntax
  error, or the valid field names), not just "Invalid MatchesQuery expression". (#12)

### Changed
- **Breaking:** `gramps_query` and `gramps_count` take a `goql` argument instead of `gql`, and the
  expression syntax is different, e.g. `len(families) >= 3` instead of `family_list.length >= 3`,
  and `==` instead of `=`. Tags can no longer be queried; use `gramps_list`.
- These two tools now require Gramps Web API 3.23.0 or newer.

### Removed
- **Breaking:** the `semantic` option of `gramps_search`. Gramps Web API 3.25 removed semantic search
  and silently ignores the option.

## [0.0.2] - 2026-10-25

### Fixed
- Overlapping write calls could make a SQLite-backed Gramps Web fail with `database is locked` and
  stay wedged until restart. Writes from one server instance now queue through a shared gate, and
  `gramps_update` holds it across its read-modify-write so parallel updates can't lose a patch.
  Separate server instances writing to the same Gramps Web are still not serialized against each
  other (see the README). (#5, #6)
- HTML error pages from Gramps Web (e.g. a bare `500 Internal Server Error`) are replaced with a
  short, actionable message instead of being passed to the model verbatim. (#6)
- `gramps_get`, `gramps_list` and `gramps_query` on events failed with `422 profile contains
  invalid keys`, because the person-oriented default profile `self,families,events` is rejected for
  events. The default is now trimmed per object type (events use `self`); an explicit `profile` is
  still sent untouched. (#7, #8)

## [0.0.1] - 2026-10-18

First public release.

### Added
- MCP server (.NET 10) giving AI agents structured access to a [Gramps Web](https://www.grampsweb.org/)
  genealogy database through its REST API, over HTTP (loopback-bound, Origin-validated, `/health`)
  or stdio.
- Read tools: `gramps_search`, `gramps_get`, `gramps_list`, `gramps_tree_summary`, `gramps_types`,
  `gramps_relation`, `gramps_timeline`, and the slower GQL tools `gramps_query` and `gramps_count`.
- Write tools: `gramps_create`, `gramps_update`, `gramps_delete`, `gramps_merge`, `gramps_history`
  and `gramps_undo`. Read-only by default: they are only registered when `GRAMPS_ALLOW_WRITES=true`
  and the service account's JWT grants the required permissions.
- Guardrails against context bloat: forced pagination with a capped page size, readable-text
  `profile` resolution by default, and search-first tool guidance.
- Token handling: bearer auth with refresh, then service-account re-login; tokens are kept in memory
  only and never logged.
- Multi-arch (`linux/amd64`, `linux/arm64`) container image published to GHCR.
- Offline unit tests, plus Live (local Docker stack) and Demo (`demo.grampsweb.org`) test tiers.

[0.0.3]: https://github.com/zankul/gramps-mcp-dotnet/compare/v0.0.2...v0.0.3
[0.0.2]: https://github.com/zankul/gramps-mcp-dotnet/compare/v0.0.1...v0.0.2
[0.0.1]: https://github.com/zankul/gramps-mcp-dotnet/releases/tag/v0.0.1

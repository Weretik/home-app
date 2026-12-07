# ADR-0010: Folders are named by meaning and hold at most six code files, checked by tests

| | |
| --- | --- |
| **Status** | Accepted |
| **Date** | 2026-11-16 |
| **Decided by** | the owner |
| **Area** | backend and web · code organisation |
| **Related** | [ADR-0021](0021-every-rule-checked-by-a-test.md), [ADR-0030](0030-feature-folders-checked-in-ci.md), quality targets MOD2, MOD3 |

## Context

Without a rule, projects grow folders called `Services`, `Helpers` or `Shared` that collect unrelated code, and
folders with dozens of files where nothing can be found. AI-assisted changes make this faster: an agent puts a new
class next to the last one it saw. The owner wants any file to be found in two steps from the module map (MOD3).

## Decision drivers

1. **MOD3** — any file at most two steps from the module map.
2. **MOD2** — a break is red in CI, not a review comment.
3. **Early reorganisation** — a growing feature is split while it is still cheap.

## Options considered

| Option | Effort | Meets the drivers | Main risk |
| --- | --- | --- | --- |
| **A. Folder axiom: at most 6 code files, split by meaning into subfolders of ≥ 2 files; no empty, wrapper or one-file folders; names by feature, not by kind; enforced by tests** | tests once, small splits as code grows | 1 ✅ 2 ✅ 3 ✅ | more folders |
| B. Convention in the docs only | none | 1 ⚠️ 2 ❌ 3 ❌ | erodes with every change |
| C. Folders by kind (`Commands`, `Services`, `Dtos`) | none | 1 ❌ 2 ❌ 3 ❌ | one feature spread over many folders |

## Decision

**Option A.** Folders are named by feature or aggregate, never by kind of class. A folder holds at most six code files;
a seventh splits it by meaning into named subfolders of at least two files each. No empty folders, no wrapper folders
(a folder with only one subfolder) and no new one-file folders. Generated code (EF `Migrations/`, the web
`generated/`) is exempt. The rule applies to `src/` and `tests/` and, with line limits per file, to the web app
([ADR-0030](0030-feature-folders-checked-in-ci.md)).

## Consequences

- **Better:** one feature's code stays together; a folder is readable at a glance.
- **Worse / accepted cost:** the seventh file forces a split, sometimes in the middle of a change.

## How it is checked

`FolderRulesTests` (`A_Folder_HoldsAtMostSixCodeFiles`, `No_Folder_HoldsASingleCodeFile`, `No_Folder_IsEmpty`,
`No_Folder_OnlyWrapsOneSubfolder`, `Folders_AreNamedByMeaning_NotByKindOfClass`); the web
`npm run architecture:structure`.

## Revisit when

- The rule forces splits that make code harder to find in practice (then change the limit, not drop the test).

## History

| Date | Change |
| --- | --- |
| 2026-11-16 | Accepted (from the template). Was backend ADR 0011. |
| 2026-12-01 | Rewritten in the full ADR template; renumbered. |

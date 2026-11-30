# Architecture analysis

How the owner analysed the architecture of home-app, step by step, and what came of it. Read the files in this order:

| # | File | What it shows |
| --- | --- | --- |
| 1 | [Quality targets](../architecture/quality-targets.md) | the yardstick: the order of importance and 11 targets in numbers, set before looking at the code |
| 2 | [Review before, 2026-11-27](2026-11-27-review-before.md) | the baseline: context, boundaries, each target marked with evidence, 8 findings, scores and the owner's decisions |
| 3 | [Fixes](fixes.md) | one pull request per finding: the choice, what changed, how it is checked |
| 4 | [Review after, 2026-11-29](2026-11-29-review-after.md) | the same review again: before → after for every target and finding |
| 5 | [Case study](case-study.md) | the story for a reader outside the project: found → decided → result |

## The method

The same steps every time (obsidian `Architecture/ArchitectPlan/analysis-by-steps.md`):

1. **Context.** What the system is, who uses it, what data is most valuable, and the order of importance
   (here: security → offline use → cost → ease of change → speed).
2. **Targets in numbers.** Each quality is a scenario with a threshold and a way to check it, for example "an
   expense recorded offline is sent within one minute, exactly once". No verdict on speed or reliability without one.
3. **Boundaries.** Every outside party, what flows to it, which key protects it, who holds the key and what the key
   can do.
4. **Internal structure.** Modules, layers, what CI enforces, how far any file is from the module map.
5. **Check against the targets.** Each target is met, partly met, missed or not measurable, with evidence from the
   code; each gap becomes a finding with a severity.
6. **Priorities and decisions.** Each finding is scored: priority = (impact + likelihood) × (6 − cost), each 1–5,
   dependencies first. For each one the owner chooses: fix now, fix later, or accept the risk with a written condition
   to revisit. A lasting choice gets an ADR.

Then each fix goes in its own pull request with tests and docs, and the same review is repeated to compare.

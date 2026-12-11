# How we build with AI

We use Claude Code to write a large share of this repository. The rules below are how we keep that fast without making it sloppy. The tool does the typing; people own the decisions and the outcome.

## The loop

1. **Plan.** A person writes the goal and the acceptance check in plain terms ("the North 80 sample field gives these per-nutrient rows and a $6,470.00 total"). The AI proposes an approach and asks about anything unclear. We push back on anything bigger than the task needs.
2. **Test first.** The first thing we ask for is a failing test that describes the behaviour. We run it and watch it fail for the right reason. This pins down what "correct" means before any generated code exists, so the code has to meet our definition rather than define it.
3. **Generate.** The AI writes the smallest change that makes the test pass, in small commits. Conventions live in `.claude/CLAUDE.md`, so every session starts from the same rules (layering, no `any`, no fallbacks, no secrets).
4. **Human review.** A human reviews every change before it merges, and an independent AI validator reviews every round. We are looking for what tests miss: wrong assumptions, needless abstraction, unclear names, behaviour nobody asked for.
5. **CI gates.** Build, tests, lint, type checks, and Docker image builds must pass. Nothing merges on red.
6. **AI review as a second reader.** On each pull request a separate Claude run reads the diff against the same conventions and leaves comments. It never approves and never merges. Its job is to catch what a tired human reviewer might miss, and its comments are evidence for the human, not a verdict.

## How we validate generated code

- **Correctness.** The calculation has one home (`NutrientValueCalculator`) with unit tests that include a hand-computed field (the seeded North 80, arithmetic written out in the test). The end-to-end check is a headless browser run through Docker Compose whose numbers must equal that test.
- **Security.** Input is validated at the edge and rejected with field errors. Secrets never enter the repo (a hook blocks `.env` edits, deploys use OIDC instead of stored credentials). We do not let generated code add a dependency or a permission without a person deciding it is needed.
- **Maintainability.** Small layered projects, no speculative flexibility, errors that fail loudly instead of defaulting. If generated code is longer than the problem deserves, we delete it.
- **Provenance.** Commit messages credit the AI that co-authored the change. The person who merges is accountable for it.

## Known limits

- The AI is confident when it is wrong. Tests and review exist because fluent output is not evidence.
- It follows tests and conventions well, but it can satisfy a weak test with the wrong behaviour. A test is only as good as the person who approved it.
- It can invent library options or versions. We check unfamiliar APIs against current documentation and pin the versions that the build proves.
- The AI reviewer only sees the diff and the repo. It cannot know business context, so it supplements human review and never replaces it.
- The calculation here is a teaching approximation with synthetic data (coefficients, baselines and prices are made up). Real agronomic or financial use would need domain experts to own the formulas.

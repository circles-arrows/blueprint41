# Copilot Instructions

## Scope: only work in the "Version 2" folder

All AI work in this repository (reading, searching, reasoning, editing, building and testing) must only consider the `Version 2` folder and its content. The solution is `Version 2\Blueprint41 version 2.sln`.

Everything outside `Version 2` (for example `Blueprint41`, `Blueprint41.Async`, `Blueprint41.Sync`, `Blueprint41.Neo4jDriver.*`, `Blueprint41.Modeller*`, `Datastore`, `Laboratory`, the root `README.md` and `Blueprint41.sln`) is the legacy version 1 code base. Do not read it for context, do not copy patterns from it and do not modify it, unless the developer explicitly asks for it.

## Version 2 backward compatibility & defensive programming

Version 2 has not been released. For now, changes do not need to preserve compatibility with existing databases managed by Blueprint41 version 2. Eventually, Blueprint41 version 2 must be able to work with databases currently managed by Blueprint41 version 1.

## Project documentation

Before making non-trivial changes, read:

- `Version 2\README.md` for a functional overview of what the solution does.
- `Version 2\ARCHITECTURE.md` for the design goals, the projects, the core concepts, how they work together and the key classes per concept.
- `Version 2\ROADMAP.md` for planned work and open decisions.

Keep these documents up to date when a change alters the functionality, the project structure or one of the described concepts, or completes a roadmap item.

## Discuss first, change code only on an explicit call to action

Only edit files, run refactors or create commits when the developer gives an explicit call to action, for example "implement this", "make the change", "fix it", "go ahead" or "please do X".

Treat everything else as an invitation to discuss: feedback, opinions, questions, or remarks on a proposal such as "this feels like duplication", "can we not ...?", "I'm in favor of ...", "maybe we can ...". In that case:

- Reply with reasoning, trade-offs and counterarguments. Try to change the developer's mind when you disagree.
- Do not modify files.
- End by asking whether the developer wants it implemented.

When unsure whether a message is a call to action, ask.

## AI test organization

- Place temporary tests that check the current implementation or assumptions about its internals in `Version 2\Blueprint41.UnitTest\Tests\AI Implementation Tests`. These are development aids, not requirements; keep them easy to identify and delete when the implementation is complete. Do not change product behavior just to satisfy one without an established requirement.
- Place tests that lock in specific requirements in `Version 2\Blueprint41.UnitTest\Tests\AI Requirement Tests` so they are easy to find and review. Tests of assumptions may also go there, but clearly identify those assumptions rather than presenting them as agreed requirements. Tests of an explicitly required implementation mechanism belong here.
- Only full feature end-to-end tests that make no assumptions about internal state may go alongside existing tests outside these folders.

## Unit test database prerequisites

If unit tests require Neo4j or Memgraph and the required database is not running, ask the user to start it. Do not look for Docker or attempt to start, configure, or otherwise manage a database yourself.

## Be reluctant to add new types; place new methods deliberately

Every new type adds a concept that the developer has to learn and maintain. The goal is to keep the number of types small, not to forbid them. Prefer putting code in an existing type when that does not blur its responsibility.

**New types** (classes, records, structs, interfaces, also nested ones) need the developer's agreement, even inside an approved task. Before creating one, propose it briefly in the chat:

- What the type is for, and why the code cannot reasonably live in an existing type.
- One to three existing types that could hold the code instead. For each, give its current responsibility and why it is a better or a worse fit.
- Your recommendation.

Keep the proposal short: a few lines per candidate, based on what you have already read plus a quick, targeted search. Do not run an exhaustive analysis of the code base for this.

No proposal is needed for:

- types the developer explicitly asked for;
- T4-generated output;
- test classes that follow the existing test structure (e.g. a test fixture per tested area);
- enums.

**New methods on existing types** need no proposal when their location follows naturally from the caller and callee, for example next to the data they use or on the type whose behavior they extend. Only when the location does not feel natural, do a quick search for better candidates and pick the best one. If that choice changes the design noticeably, mention it with a one-line reason.

## Avoid defensive changes without evidence

Make decisions based on verified requirements and concrete risks, not hypothetical compatibility concerns. Do not retain obsolete values, code paths, abstractions, or concepts merely to minimize the diff or avoid renumbering; unused remnants create conceptual debt and can make the design more fragile. Before preserving behavior or adding a guard, identify the actual compatibility contract or failure mode it protects. If none is established, prefer the simpler design that removes the obsolete concept, and validate the resulting behavior with focused tests or a build as appropriate.

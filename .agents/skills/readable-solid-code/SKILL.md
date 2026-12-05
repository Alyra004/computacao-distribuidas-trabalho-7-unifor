---
name: readable-solid-code
description: >-
  Use this skill whenever writing, modifying, refactoring, or reviewing source
  code. Enforces human-readable, intuitive, comment-free code that follows
  project conventions, SOLID principles, and pragmatic Gang of Four (GoF)
  design patterns while preserving backward compatibility unless breaking
  changes are strictly necessary.
---

# Readable, SOLID, and Pattern-Aligned Code

Write code that a human can read and understand effortlessly without a single comment. Every symbol, structure, and boundary should express its own intent clearly.

## Core Principles

### 1. Zero Comments (Self-Documenting Code)

- **Do not add comments** (`//`, `/* */`, `#`, docstrings added purely to explain code flow). Code must be intuitive on its own.
- Whenever you feel tempted to write a comment, refactor instead:
  - Extract a well-named helper function or method whose name explains *what* and *why*.
  - Introduce named boolean variables or predicate functions for complex conditions.
  - Replace magic numbers and raw literals with descriptive constants or enums.
  - Use clear, domain-aligned parameter and type names.

### 2. Human Readability & Clarity

- **Single level of abstraction**: Keep each function at one conceptual level; push low-level mechanics into dedicated helpers.
- **Short, cohesive units**: Prefer small, focused functions and classes over long procedures.
- **Shallow nesting**: Use early returns and guard clauses to handle edge cases and errors upfront.
- **No clever tricks**: Prefer explicit, predictable control flow over terse or opaque one-liners.
- **Consistent project style**: Follow the repository's existing naming conventions, directory layout, error-handling idioms, and abstractions.

### 3. SOLID Principles

- **Single Responsibility (SRP)**: Give every module, class, and function one clear reason to change.
- **Open/Closed (OCP)**: Extend behavior by adding new implementations or compositions rather than editing stable core logic with growing conditional branches.
- **Liskov Substitution (LSP)**: Ensure subtypes honor the contracts, preconditions, postconditions, and invariants of their base types.
- **Interface Segregation (ISP)**: Keep interfaces focused and minimal so callers and implementers depend only on methods they actually use.
- **Dependency Inversion (DIP)**: Depend on abstractions rather than concrete implementations for boundaries, I/O, and volatile collaborators.

### 4. Pragmatic GoF & Project Patterns

- Match established architectural and design patterns already used in the project before introducing new ones.
- Apply **Gang of Four (GoF)** patterns only when they solve real structural, creational, or behavioral complexity:
  - **Creational** (Factory Method, Abstract Factory, Builder, Singleton where genuinely appropriate): decouple complex object assembly or variant selection.
  - **Structural** (Adapter, Decorator, Facade, Proxy, Composite): bridge incompatible interfaces, layer cross-cutting concerns, or simplify subsystems.
  - **Behavioral** (Strategy, Observer, Command, State, Template Method): replace rigid conditionals, decouple event producers from consumers, or encapsulate varying algorithms.
- Never force a GoF pattern onto simple, straightforward code; avoid speculative abstractions and over-engineering.

### 5. Non-Breaking by Default

- **Preserve compatibility**: Keep existing public APIs, function signatures, data contracts, configuration schemas, and observable behaviors intact by default.
- **Break only when strictly necessary**: Introduce breaking changes only when preserving compatibility makes a requirement impossible, preserves a severe defect, or creates an untenable design flaw—and prefer additive, backward-compatible migration paths when feasible.
- **Report unavoidable breaks**: Whenever a breaking change is truly required, explicitly call out what changed, why it was necessary, and which callers or consumers are impacted.

## Workflow

1. **Inspect existing context**: Read neighboring modules, interfaces, and tests to understand the project's established patterns, naming, and public contracts.
2. **Design clean boundaries**: Identify responsibilities (SOLID), decide whether an existing project pattern or a GoF pattern genuinely simplifies the design, and verify existing contracts stay intact.
3. **Implement without comments**: Write clean, modular, self-explanatory code using descriptive names, guard clauses, and small helpers—with zero added comments.
4. **Verify**: Review the diff against the checklist below and run the project's relevant tests or checks.

## Verification Checklist

Before finishing any code change, confirm:

- [ ] Zero comments were added; intent is clear purely from names and structure.
- [ ] Functions are concise, shallowly nested, and operate at a single level of abstraction.
- [ ] Changes respect existing project conventions and SOLID principles without unnecessary abstraction.
- [ ] Any GoF pattern used addresses real complexity rather than speculative future needs.
- [ ] Existing public APIs and behaviors remain unbroken (or any strictly necessary break is explicitly justified and reported).

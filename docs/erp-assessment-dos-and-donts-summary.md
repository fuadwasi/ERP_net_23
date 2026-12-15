# ERP Domain Project Assessment - Dos and Don'ts Summary

> **Source:** `docs/erp-assessment-dos-and-donts 2.srt`
> **Scope:** Pass/fail rules applicable to any technology stack.

## Always Do

- **Keep your repository public** until the assessment results are released.
- **Write the plan before the code.**
- **Place requirements, design, and stories in `aidlc-docs/`.**
- **Answer every question in `aidlc-docs/`.** A blank answer counts as missing.
- **Name the BMAD agent that wrote each business document** inside that document.
- **Draw the architecture** showing the parts of your application and how they communicate, and place it in `aidlc-docs/inception/application-design/`.
- **Draw the database** showing tables, keys, and links (an ERD), and place it in the same application-design folder.
- **Write a test for every rule and edge case**, naming each test after the case it covers.
- **Keep linters clean** so they report nothing.
- **Document setup, run, and test steps in the README.**
- **Start every commit message with its type:** `feat`, `fix`, `refactor`, `docs`, `test`, or `chore`.
- **Keep the starter's `.gitignore`.** It keeps secrets and AI tool folders (skills, settings, and caches) out of Git.
- **Place a `.dockerignore` beside each Dockerfile** so Docker images contain no Git history or secrets.

## Never Do

- **Never commit a password, key, or token.** Old commits are checked too.
- **Do not copy another learner's repository or documents.**
- **Do not rely on pushing after the deadline.** Only the last commit before the deadline is checked.
- **Do not push code you have not read.** AI can help, but you are responsible for every line.
- **Do not add an AI tool as a co-author in your commits.** You are the author.
- **Never commit an AI tool folder, its skills, or its settings.**

## Decisions Left Open by the Brief

- **Anything the brief leaves open is yours to decide.** Make a choice, then record both the choice and the reason in the SRS.

## Time Management

- **If you are short on time, cut scope.** A small story that works is better than a large one that does not.

## Final Checklist

1. Plan first.
2. Test every rule.
3. Push before the deadline.

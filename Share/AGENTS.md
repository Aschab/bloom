# Implementing BLOOM
Work in English. Read START_HERE.md. The first deliverable is the Valley slice. Build in a clean Unity project alongside this folder. Respect any existing developer project and its pinned versions. Keep mock data and editor tools out of shipping scenes. Never import reference PNGs as gameplay HUDs.

## Authority
1. Current owner directions and locked decisions in DECISION_LOG.md.
2. Detailed design chapters for behaviour. Data tables for numerical tuning, IDs and English source strings. GDD for intent. Art for look.
3. Proposed choices can change on evidence. Record rationale, affected rows, migration and tests. Do not silently change a locked design to fit a third-party package.
4. Treat full-game targets as expansion briefs. No unsolicited storefront integration, asset purchases, model calls or external telemetry.

## Work cycle
Take the earliest unblocked task in Production/Plan.md. Read linked domain documents and write the narrow failing test first. Implement the smallest functional path. Use plain C# for rules, Unity for adapters. Preserve .meta files. Run edit and play tests, data validation and a controller smoke test when relevant. Record actual outcomes and skipped checks separately. Keep changes scoped. Update a project-side progress log with milestone, test evidence, open risks and next task. Avoid changing unrelated work.
 
When the developer supplies an asset, assess it using Art/README.md. Keep it only if its license, integration cost, performance, appearance and replaceability work. Record the decision even when rejected. No dependency is assumed available.

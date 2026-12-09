# Implementation Plan: AI-assisted learning platform

Extends the existing application; no separate project, no replaced architecture. Each phase is built, tested and approved before the next one starts. Nothing in the database is deleted or merged without explicit approval.

## Decisions (approved)

| Topic | Decision |
|---|---|
| Cleanup | Remove only unused mock files and obsolete roadmap UI. No table deletion or merging. `OfficialSources` and `ContentSources` stay separate. Any database cleanup needs a dependency analysis and migration proposal first. |
| Scheduler | Existing `BackgroundService` + `BangladeshTime`, not Hangfire (can be revisited). 12:00 AM Asia/Dhaka, persisted run status, start-up catch-up, database-backed lock for multi-instance safety, retries, structured logs, scheduling kept separate from crawling. |
| AI | `IAiProvider` abstraction, Claude first, OpenAI/Gemini possible later. Keys in environment variables, never logged. Token limits, retries, usage tracking. |
| Sources | All 26 URLs seeded **disabled** with verification status and date. Admin enables only after robots/terms/API/licence checks. Prefer APIs, RSS, sitemaps. Restricted news and commercial prep sites: metadata and links only. |
| Policy | AI output stays Draft; human approval mandatory; AI never self-verifies; traceable sources; no fabricated previous questions. See `BUSINESS_LOGIC.md` and `CRAWLING_POLICY.md`. |

## Phases

| Phase | Scope | Status |
|---|---|---|
| 1 | Inspection, plan, entity proposal | Done |
| 2 | Syllabus hierarchy: Exam → Subject → Paper → **Chapter** → Topic → Subtopic; management APIs and UI | Done (this change) |
| 3 | Source seeding (disabled), verification fields, daily scheduler (lock, catch-up, retry) | Done; migration `AddSourceVerificationAndDailyScheduler` generated, **not applied** |
| 4 | Content extraction, `IAiProvider`, AI topic classification | Done in code; migration **not generated** (see Phase 4 notes) |
| 5 | Topic study materials, review workflow | Done in code; migration **not generated** (see Phase 5 notes) |
| 6 | YouTube discovery | Done in code; **no migration needed** |
| 7 | PDF upload, OCR, AI book analysis | Done in code; migration **not generated** (see Phase 7 notes) |
| 8 | MCQ / written practice drafts from published study materials | Done in code; **no migration needed** (see Phase 8 notes) |
| 9 | Admin and candidate dashboards | Done in code; **no migration needed** (see Phase 9-10 notes) |
| 10 | Testing, performance, security, deployment | Done (automated checks); live checks outstanding |

## Phase 2 design notes

- `SyllabusItemKind` gains `Chapter`. `Kind` is a string column, so there is **no migration** and no data change.
- Placement: Chapter is a root item; a Topic is a root item (legacy, still valid) or sits under a Chapter; a Subtopic sits under a Topic. A parent must be in the same subject and paper. An item with children cannot move to another paper.
- Chapters carry no learner progress, are excluded from progress counts, and cannot be linked to MCQ or Written questions.
- New endpoints: `POST /api/admin/syllabus/chapters`, `GET /api/syllabus/chapters`. Existing endpoints are unchanged.
- No official topic text was seeded or invented; coverage stays `OutlineOnly` until verified text is entered by an editor.

## Phase 3 migration (not applied)

`20261208205100_AddSourceVerificationAndDailyScheduler`, reviewable SQL in `deploy/sql/20261208205100_AddSourceVerificationAndDailyScheduler.sql`.
- `ContentSources`: six new columns, all nullable or defaulted: `AllowedContentTypes`, `RobotsCheckedAt`, `LastVerifiedAt`, `VerifiedById`, `RobotsPolicy` (default `Unchecked`), `VerificationStatus` (default `Unverified`).
- New table `ScheduledJobRuns` with a unique index on (`JobName`, `SlotDate`) and an index on (`JobName`, `StartedAt`).
- Nothing is dropped or rewritten; existing rows keep every value. `Down` removes only these new objects.
- Apply before starting the new build (the seeder and scheduler read the new columns), then check `dotnet ef migrations has-pending-model-changes`.

## Phase 4 notes

- Extraction already exists from the crawling phase (feed, sitemap and HTML adapters store title, excerpt and, where the retention policy allows, text). Phase 4 adds no new fetching.
- `IAiProvider` (Application) with `ClaudeAiProvider` (Infrastructure, official `Anthropic` NuGet SDK, model from `Ai:Model`, default `claude-opus-5-5`, low effort). The key is read only from the `ANTHROPIC_API_KEY` environment variable and is never stored, logged or returned. The SDK retries transient errors; refusals and truncated replies surface as `AiException`.
- Topic classification: the model is given a numbered list of real syllabus topics/subtopics (chapters excluded) plus the stored title and excerpt/text, and may answer only with those numbers. Unknown numbers, malformed JSON and confidence below 30 are discarded; at most 3 suggestions. Content is marked untrusted in the prompt.
- Results are `ContentTopicSuggestions` with status Draft. Only a person with `sources.manage` can approve or reject (once). Re-running replaces Draft rows and keeps reviewed ones. Approval records a link only; it does not publish anything.
- Usage: `AiUsageRecords` (tokens, model, outcome, no prompt text), daily token budget `Ai:DailyTokenBudget` (default 300000) enforced before each call.
- Endpoints (permission `sources.manage`): `GET/POST api/v1/admin/discovered-content/{id}/topic-suggestions[/generate]`, `PUT api/v1/admin/topic-suggestions/{id}/review`, `GET api/v1/admin/ai/usage/today`.
- Migration needed (new tables `ContentTopicSuggestions`, `AiUsageRecords`; unique index on (ContentId, SyllabusItemId)). Not generated by me; create it yourself, e.g. `dotnet ef migrations add AddAiTopicSuggestions --project src/BCSStudyHub.Infrastructure --startup-project src/BCSStudyHub.Api`.
- Hardening after review: the daily budget is reserved before each call (worst case = estimated input + `Ai:MaxOutputTokens`) as a pending `AiUsageRecords` row, checked and written under a lock, then replaced by actual tokens (or zeroed on failure). Pending rows older than 10 minutes are ignored. The lock is per API process; several instances could still overshoot by up to one reservation each. Review uses `Status` as a concurrency token (no schema change). Content cannot close its own `<content>` block in the prompt.
- Model diff against the current snapshot is exactly: tables `AiUsageRecords`, `ContentTopicSuggestions`; indexes `IX_AiUsageRecords_CreatedAt`, unique `(ContentId, SyllabusItemId)`, `(Status, CreatedAt)`, `SyllabusItemId`; foreign keys to `DiscoveredContents` and `SyllabusItems` (cascade).

## Phase 5 notes

- Tables (new, both needed): `StudyMaterials` (one row per note, with status, version, origin Manual/AiDraft, reviewer, review note, publish time) and `StudyMaterialSources` (traceability: discovered item and/or typed citation per material). No other table changes.
- Workflow: Draft -> InReview -> Approved -> Published; Rejected returns to Draft when edited (version +1). Edit is allowed only in Draft/Rejected. Withdraw (InReview -> Draft), Unpublish (Published -> Draft) and Archive exist. `Status` is a concurrency token, so simultaneous transitions resolve to one winner (409 for the rest).
- Rules: topics and subtopics only (no chapters); at least one source to submit; a rejected/archived discovered item cannot back a submission; rejecting needs a note; publish needs a prior review. Editor and reviewer come from the authenticated claims. Four-eyes (reviewer different from author) is **not** enforced; say if you want it.
- AI drafts: `POST api/v1/admin/study-materials/topics/{id}/generate` (needs `content.manage` and `sources.manage`). Sources are only discovered items a person already approved for that topic (stored text only, at most 5, in numbered `<source>` blocks marked untrusted). The model must cite `[n]`; a reply with no citation, an unknown number, or bad JSON is discarded and nothing is saved. The result is a Draft; the AI cannot submit, approve or publish.
- AI budget: both features now call `AiCallRunner`, so the daily budget and reservation cover them together. `Ai:MaxOutputTokens` default is now 3000 (a cap); classification requests ask for 800, drafts 2500.
- Learner API: `GET api/v1/study-materials/topics/{id}` returns Published materials of a published syllabus only, without status, model or reviewer data.
- Admin API (`content.manage`): list/get, `POST topics/{id}` create, `PUT {id}` edit, `POST {id}/submit|withdraw|publish|unpublish|archive`, `PUT {id}/review`.
- Migration needed, e.g. `dotnet ef migrations add AddStudyMaterials ...`. The model diff against the current snapshot is exactly: tables `StudyMaterials`, `StudyMaterialSources`; indexes `(SyllabusItemId, Status)`, `MaterialId`, `DiscoveredContentId`; foreign keys StudyMaterials -> SyllabusItems (restrict), StudyMaterialSources -> StudyMaterials (cascade) and -> DiscoveredContents (restrict).

## Phase 6 notes

- No new tables or columns. Videos are `DiscoveredContents` rows with the new `Video` kind (`Kind` is a string column), so the existing private/pending-review workflow, versioning, AI topic classification (Phase 4) and study-material sources (Phase 5) work on them unchanged. `dotnet ef migrations has-pending-model-changes` reports no changes.
- Source setup (Admin > Content sources): type `OfficialApi`, extraction method `Api`, base URL `https://www.youtube.com/channel/UC...` (the 24-character channel id; handles such as `/@name` are refused with a clear message). Verify and enable it like any source. Retention `ExcerptAndSummary` keeps a short description excerpt (channel, duration, up to 300 characters); `LinkAndMetadataOnly` keeps title and link only. No transcripts, no downloading, no full text.
- Official YouTube Data API v3 only, no scraping. Per scan: `playlistItems.list` on the channel's uploads playlist (1 quota unit) + `videos.list` (1 unit), against the default 10,000 units/day. Search (100 units) is not used. A quota-exhausted reply is a transient failure with a plain message.
- Key: `YOUTUBE_API_KEY` environment variable only, sent in the `x-goog-api-key` header (never in a URL), never logged or stored; error messages carry only a status and Google's reason code, not the response body.
- Kept: public, embeddable, finished videos of at least 60 seconds with a valid 11-character id. Dropped: private/unlisted, non-embeddable, live/upcoming, Shorts, malformed ids.
- Open points for the owner: (1) the source verification step reads youtube.com's robots.txt; if it reports a restriction the planner skips the source, although API access does not go through the website. (2) YouTube's API terms limit how long API data may be cached (about 30 days for non-authorized data) and require attribution/links back; rescans refresh `LastSeenAt` and metadata, but there is no automatic expiry job. (3) Learner-facing embedding (official iframe player only) is a frontend task not done here.

## Phase 7 notes

- Upload already exists (Library module: extension allowlist, content checks, 50 MB limit, quotas, rights basis). Phase 7 adds analysis of a shared book's primary PDF; it does not change uploads.
- Tables (new, all needed): `BookAnalyses` (one run: status, method, pages, OCR pages, whether AI was used, offset flag), `BookChapterDrafts` (proposed chapters with page range, summary, review status) and `BookChapterDraftTopics` (proposed syllabus links with confidence). Book text itself is **not stored**: pages are read from the stored PDF on demand and only the outline, short summaries and topic links are kept.
- Local reading uses PdfPig (page cap `BookAnalysis:MaxPages`, default 1500; lenient parsing; unreadable pages count as empty). Chapters come from the PDF's own bookmarks when present (no AI, no external call).
- Without bookmarks, with `AllowExternalAi`, the AI reads the first 20 pages' text (contents list), returns chapters with printed page numbers; the printed-to-PDF page offset is found by matching a chapter title near the top of a later page, otherwise the result is flagged `PageOffsetUnverified` instead of guessed.
- With `AllowExternalAi`, one more call maps chapters (title plus first 1200 characters of the opening page) to real syllabus topics, with a two-sentence neutral summary. Same numbered-topic validation as Phase 4: unknown numbers, malformed JSON, confidence under 30 and more than three topics are dropped; chapter text is delimited and marked untrusted.
- OCR: pages with no text layer are transcribed through the AI provider (the single page is cut out as its own PDF), only with `AllowExternalAi` + `UseOcr`, at most `BookAnalysis:MaxOcrPages` (10) per run. Budgeting: each OCR page reserves `OcrTokensPerPage` (3000) estimated tokens through `AiCallRunner`, so it shares the daily budget; if the budget runs out nothing is saved.
- Rights: sending any excerpt to the AI provider requires the resource's rights basis to be OwnWork, PublicDomain, GovernmentPublication, OpenLicense or PermissionGranted. PersonalCopy and NotApplicable books can still be outlined locally from bookmarks.
- Review: every chapter starts Draft; a library manager approves or rejects each once. `apply` writes only approved chapters (renumbered, with summary and topic links) into `LibraryBookChapters`, and refuses if the book already has chapters. Discard writes nothing. Status fields are concurrency tokens.
- Endpoints (`library.manage`), under `api/v1/admin/library`: `GET/POST resources/{id}/analyses`, `GET analyses/{id}`, `PUT analyses/{id}/chapters/{chapterId}/review`, `POST analyses/{id}/apply`, `POST analyses/{id}/discard`.
- Limits: analysis runs inside the request (a few AI calls); a background worker would be the next step for very large books. Only PDF is supported; image-only uploads are not analysed.
- Migration needed, e.g. `dotnet ef migrations add AddBookAnalysis ...`. Model diff is exactly: tables `BookAnalyses`, `BookChapterDrafts`, `BookChapterDraftTopics`; indexes `(ResourceId, CreatedAt)`, unique `(AnalysisId, Number)`, unique `(ChapterDraftId, SyllabusItemId)`, `SyllabusItemId`; foreign keys to `LibraryResources` (cascade), `BookAnalyses` (cascade), `BookChapterDrafts` (cascade), `SyllabusItems` (restrict).

## Phase 8 design notes

- **No new tables or columns.** AI drafts are written through the existing `IMcqService.CreateQuestionAsync` and `IWrittenService.CreateQuestionAsync`, so their validation and audit logging apply unchanged.
- Source: only a **Published** study material (already human-reviewed). The topic must be in a published `Preliminary` (MCQ) or `Written` syllabus version, and the material must cite at least one https web source; otherwise 409 before any AI call.
- Drafts are `Draft` questions whose sources are the material's web sources, marked `Unverified`. The existing publish rule (all sources `Verified`) therefore forces a person to verify before publishing. Provenance is the tags `ai-draft` and `material-<id>`; a person editing the question may remove them.
- **No previous questions.** The AI never sets exam year, number or reference, and questions that mention BCS or a past paper are dropped. Previous questions stay manual entries with a documented source.
- MCQ: 1-10 per call, single answer, exactly four distinct options; invalid or repeated questions are dropped individually. Written: one question per call (Descriptive/Analytical/Essay) with an answer outline, no marks and no model answer.
- Endpoints: `POST api/v1/admin/practice-drafts/materials/{id}/mcq?count=5` (`sources.manage` + `mcq.manage`) and `.../written` (`sources.manage` + `written.manage`).

## Phase 9-10 notes

- **Candidate dashboard** already existed (`GET api/v1/me/dashboard`: tasks, streak, revision, mistakes, accuracy); nothing changed there, and no new learner-facing view exposes drafts.
- **Admin pipeline dashboard:** `GET api/v1/admin/pipeline/overview` (`admin.access`) returns counts only: source health, review queues (pending content, draft suggestions, materials in review, MCQ/written drafts, book analyses), AI tokens today/7 days and failed calls, last scheduled run and failed runs. No content, prompts or user data.
- **Security guards (tests):** every `api/v1/admin` controller needs a named policy and no anonymous action; the pipeline controllers can never be anonymous; AI-spending endpoints need `sources.manage`.
- **Deployment:** `DEPLOYMENT.md` now lists the AI/YouTube environment variables, migration order and operating notes.
- **Not done (needs a live environment):** real Claude/YouTube/OCR runs, MySQL race tests (concurrent review, scheduler lock, apply/discard), load testing, frontend screens for the pipeline, background worker for large books, YouTube 30-day cache expiry, four-eyes review.

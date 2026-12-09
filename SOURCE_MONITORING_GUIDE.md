# Source Monitoring Guide

Status: **Phases 1-2 implemented** (source registry, admin UI, safe fetcher, feed/sitemap/HTML adapters, discovered-content storage). The daily 12:00 AM scheduler arrives in Phase 4.

## What exists today
- `ContentSource` (`ContentSources` table): name, Bangla name, type, extraction method, base/feed/sitemap URLs, category, language, priority, reliability, scan interval, retention policy, include/exclude URL patterns, rights note, verification flag, enabled flag, health and last-scan fields.
- `ContentSourceScan` (`ContentSourceScans` table): one row per scan request with trigger (Scheduled / Manual / Retry), status, counts and error.
- Admin API `api/v1/admin/content-sources` (permission `sources.manage`, held by Administrator and ContentManager):
  `GET /`, `GET /summary`, `GET /{id}`, `POST /`, `PUT /{id}`, `POST /{id}/enable|disable|archive|restore`, `DELETE /{id}` (archived only), `POST /{id}/scans`, `GET /scans`, `POST /scans/{scanId}/retry`.
- Admin page: `/admin/content-sources` (add/edit, enable/disable, archive, queue scan, scan history, retry).

## Rules enforced now
- New sources are created **disabled**; enabling is a deliberate step after reading the site's terms.
- Only absolute `https://` URLs on the default port, no credentials, no localhost/private/link-local/metadata addresses or internal suffixes (`SourceUrlRules`). The Phase 2 fetcher must repeat these checks on the resolved IP and on every redirect.
- Feed extraction needs a feed URL; sitemap extraction needs a sitemap URL; `FullTextPermitted` retention needs a rights note.
- Base URL is unique. Archived sources cannot be enabled or scanned; only archived sources can be deleted.
- At most one queued/running scan per source (no duplicate jobs). Only failed/partial/cancelled scans can be retried.
- Every change is written to the audit log (`contentsource.*`).

## Phase 2: how a scan works
1. **Queue.** `POST /{id}/scans` (or Retry) creates a `Queued` scan. `ContentScanWorker` (a hosted service polling every 10 s) claims the oldest queued scan, marks it `Running` and runs `ContentScanProcessor`. On start it marks scans stuck `Running` for over 30 minutes as `Failed` so they can be retried. Several API instances may run it: a scan is claimed by a compare-and-set on its status (a concurrency token), so exactly one instance runs each scan.
2. **Fetch.** Everything goes through `SafeHttpFetcher` (see CRAWLING_POLICY.md): HTTPS only, public IPs only (checked on every connection), redirects re-validated and capped at 3, 2 MB / 20 s limits, content-type allowlist, one request per second per host, `robots.txt` honoured (with Crawl-delay).
3. **Adapt.** By extraction method: `Feed` -> RSS 2.0/1.0 and Atom (`FeedParser`); `Sitemap` -> urlset and sitemap index, own host only, max 6 files (`SitemapParser`); `HtmlExtraction` -> fetch the base page, follow up to 20 same-site links that match the include/exclude patterns, extract title, description, canonical URL, language, date and main text (`HtmlPage`). `ManualOnly` sources fail the scan with a clear message. XML is parsed with DTDs disabled.
4. **Record.** Items are keyed by (source, SHA-256 of canonical URL). New items become `PendingReview` and `Private`; unchanged items only refresh `LastSeenAt`; changed content (SHA-256 of title+text) creates version N+1 and keeps the earlier version in `DiscoveredContentVersions`. A reviewed item that changes returns to `Updated`. Identical text found at another URL is flagged `Duplicate`.
5. **Retention.** `LinkAndMetadataOnly` stores title, URL and date only; `ExcerptAndSummary` adds a 500-character excerpt; `FullTextPermitted` also stores text (max 200,000 characters).
6. **Result.** The scan ends `Succeeded`, `PartiallySucceeded` (some pages failed) or `Failed`; the source health becomes Healthy / NeedsAttention / Failing (3 consecutive failures). One bad page or source never stops the others.

Settings live in the `Crawler` configuration section (`UserAgent`, `MinHostIntervalMilliseconds`, `MaxBytes`, `TimeoutSeconds`, `MaxRedirects`, `MaxItemsPerScan`, `MaxPagesFetchedPerScan`, `WorkerEnabled`, `WorkerPollSeconds`).

## Reading what was found
Admin API `GET api/v1/admin/discovered-content` and `/{id}` (permission `sources.manage`); admin page `/admin/discovered-content`.

## Phase 3: verification and the daily scheduler

**Verification gate.** A source is created disabled and `Unverified`. It can be enabled, and scanned by the daily job, only while it is `Verified`:
- An administrator reads the site's robots.txt, terms of use, API/RSS policy and licence, then records the decision on the admin page (`PUT /{id}/verification`: Verified, Restricted or Unverified, with a note of at least 10 characters). The note is appended to the source's notes with the date.
- `POST /{id}/robots-check` reads the host's robots.txt now and stores the finding in `RobotsPolicy`: `Allowed` (present, does not block the base URL), `Absent` (a 4xx answer; not a licence to crawl), `Restricted` (blocks the base URL) or `Unreachable` (network error, 5xx or 429). A source can be verified only when the finding is Allowed or Absent. A check that finds Restricted or Unreachable switches an enabled source off.
- Verification lasts 365 days (`SourceVerificationRules.ValidFor`). Editing the base, feed or sitemap URL, the extraction method, or raising the retention policy clears the verification, the robots finding and the enabled flag. Marking a source Restricted or Unverified also switches it off.
- Sources enabled before this phase stay enabled but unverified; the daily job skips them (and logs a warning) until they are reviewed. Manual scans are unchanged.
- `AllowedContentTypes` (comma-separated MIME types from a fixed list) can only narrow what the extraction method reads. A list with nothing the method can read fails the scan with a clear message.

**Seeded sources.** `ContentSourceSeeder` adds 27 sources from the review list (11 official Bangladesh, 4 news, 8 international, 4 BCS preparation) plus the 7 earlier notice and news sources. All are `IsEnabled = false`, `Unverified`, retention `LinkAndMetadataOnly` for the new 27. Their `RobotsPolicy` and `RobotsCheckedAt` record the live robots.txt findings of 2026-12-09 (earlier seeds: 2026-11-23); terms, API and licence review is marked pending in each source's notes. A sitemap listed by robots.txt on the source's own host is configured as the extraction method; the rest are `ManualOnly` until an administrator picks a method the site's terms allow. bdnews24 and UNESCO block AI crawlers in robots.txt, so their rights notes forbid AI processing of their content. Seeding only adds missing base URLs, so existing rows and administrator changes are never touched.

**Daily job.** `DailyMonitoringHostedService` (a `BackgroundService`) wakes every `PollSeconds` (60) and asks `ScheduledJobCoordinator` to run today's slot. The slot is the Asia/Dhaka calendar day (`BangladeshTime`), so it opens at 12:00 AM Bangladesh time.
- **Persisted status.** Each slot is one `ScheduledJobRuns` row: status (Running, Succeeded, Failed, Abandoned), attempt, catch-up flag, lease owner, started/completed/next-attempt times, queued and skipped counts, summary and error. Read it at `GET api/v1/admin/monitoring/runs` or the "Daily runs" button on the sources page.
- **No duplicate runs, several instances.** The unique (JobName, SlotDate) index is the database-backed lock: the instance that inserts the row owns the slot. A lease (`LeaseMinutes`, 15) lets another instance take over a run whose owner crashed; retries and take-over are guarded by a `Version` concurrency token, and an instance that lost its lease cannot overwrite the new owner's result.
- **Start-up catch-up.** Because every tick checks "is today's slot done?", an application that was offline at midnight runs the missed slot as soon as it starts (marked catch-up when it starts more than `CatchUpGraceMinutes` (15) late). Only the latest slot is run; earlier missed days are not replayed.
- **Retries.** A failed run waits 5, 15 then 60 minutes (`RetryBackoffMinutes`) and is abandoned after `MaxAttempts` (3); the next day starts fresh. A failed run's half-done work is discarded.
- **Separation.** The coordinator knows only "run this job once per day". The job (`SourceMonitoringJob` -> `SourceScanPlanner`) decides which sources to queue: enabled, active, currently verified, robots finding Allowed/Absent, extraction method not ManualOnly, no scan already queued or running, and due (never scanned, or last scan at least `ScanIntervalMinutes` minus a 2-hour tolerance ago). It only inserts `Scheduled` scans; `ContentScanWorker` runs them one at a time, so one failing source never stops the others.
- **Logs.** Structured properties: JobName, SlotDate, Attempt, InstanceId, plus the plan summary (queued and skipped by reason).

Settings are in the `Monitoring:Scheduler` section (`Enabled`, `PollSeconds`, `LeaseMinutes`, `MaxAttempts`, `RetryBackoffMinutes`, `CatchUpGraceMinutes`); the defaults need no configuration.

## Not yet implemented
ETag/Last-Modified reuse between scans, automatic re-queueing of individual failed scans (retry is manual or next day), "removed or unavailable" detection, document/PDF extraction, classification, review actions (verify/publish/reject) and the learner-facing library.

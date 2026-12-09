START TRANSACTION;
ALTER TABLE `ContentSources` ADD `AllowedContentTypes` varchar(300) NULL;

ALTER TABLE `ContentSources` ADD `LastVerifiedAt` datetime(6) NULL;

ALTER TABLE `ContentSources` ADD `RobotsCheckedAt` datetime(6) NULL;

ALTER TABLE `ContentSources` ADD `RobotsPolicy` varchar(16) NOT NULL DEFAULT 'Unchecked';

ALTER TABLE `ContentSources` ADD `VerificationStatus` varchar(16) NOT NULL DEFAULT 'Unverified';

ALTER TABLE `ContentSources` ADD `VerifiedById` char(36) NULL;

CREATE TABLE `ScheduledJobRuns` (
    `Id` char(36) NOT NULL,
    `JobName` varchar(64) NOT NULL,
    `SlotDate` date NOT NULL,
    `ScheduledFor` datetime(6) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Attempt` int NOT NULL,
    `IsCatchUp` tinyint(1) NOT NULL,
    `LeaseOwner` varchar(120) NOT NULL,
    `LeaseExpiresAt` datetime(6) NULL,
    `StartedAt` datetime(6) NOT NULL,
    `CompletedAt` datetime(6) NULL,
    `NextAttemptAt` datetime(6) NULL,
    `ProcessedCount` int NOT NULL,
    `SkippedCount` int NOT NULL,
    `Summary` varchar(500) NULL,
    `Error` varchar(1000) NULL,
    `Version` char(36) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE UNIQUE INDEX `IX_ScheduledJobRuns_JobName_SlotDate` ON `ScheduledJobRuns` (`JobName`, `SlotDate`);

CREATE INDEX `IX_ScheduledJobRuns_JobName_StartedAt` ON `ScheduledJobRuns` (`JobName`, `StartedAt`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261208205100_AddSourceVerificationAndDailyScheduler', '10.0.12');

COMMIT;


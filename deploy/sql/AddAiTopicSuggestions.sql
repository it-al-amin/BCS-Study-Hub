START TRANSACTION;
CREATE TABLE `AiUsageRecords` (
    `Id` char(36) NOT NULL,
    `Purpose` varchar(60) NOT NULL,
    `Provider` varchar(32) NOT NULL,
    `Model` varchar(80) NOT NULL,
    `InputTokens` int NOT NULL,
    `OutputTokens` int NOT NULL,
    `Succeeded` tinyint(1) NOT NULL,
    `ErrorCode` varchar(60) NULL,
    `SubjectId` char(36) NULL,
    `RequestedById` char(36) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `ContentTopicSuggestions` (
    `Id` char(36) NOT NULL,
    `ContentId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    `ContentVersion` int NOT NULL,
    `Confidence` int NOT NULL,
    `Rationale` varchar(600) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Provider` varchar(32) NOT NULL,
    `Model` varchar(80) NOT NULL,
    `UsageId` char(36) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `ReviewedById` char(36) NULL,
    `ReviewedAt` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ContentTopicSuggestions_DiscoveredContents_ContentId` FOREIGN KEY (`ContentId`) REFERENCES `DiscoveredContents` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ContentTopicSuggestions_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_AiUsageRecords_CreatedAt` ON `AiUsageRecords` (`CreatedAt`);

CREATE UNIQUE INDEX `IX_ContentTopicSuggestions_ContentId_SyllabusItemId` ON `ContentTopicSuggestions` (`ContentId`, `SyllabusItemId`);

CREATE INDEX `IX_ContentTopicSuggestions_Status_CreatedAt` ON `ContentTopicSuggestions` (`Status`, `CreatedAt`);

CREATE INDEX `IX_ContentTopicSuggestions_SyllabusItemId` ON `ContentTopicSuggestions` (`SyllabusItemId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261208213225_AddAiTopicSuggestions', '10.0.12');

COMMIT;


CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) NOT NULL,
    `ProductVersion` varchar(32) NOT NULL,
    PRIMARY KEY (`MigrationId`)
);

START TRANSACTION;
CREATE TABLE `AspNetRoles` (
    `Id` char(36) NOT NULL,
    `Description` varchar(300) NULL,
    `Name` varchar(256) NULL,
    `NormalizedName` varchar(256) NULL,
    `ConcurrencyStamp` longtext NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `AspNetUsers` (
    `Id` char(36) NOT NULL,
    `DisplayName` varchar(120) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    `UserName` varchar(256) NULL,
    `NormalizedUserName` varchar(256) NULL,
    `Email` varchar(256) NULL,
    `NormalizedEmail` varchar(256) NULL,
    `EmailConfirmed` tinyint(1) NOT NULL,
    `PasswordHash` longtext NULL,
    `SecurityStamp` longtext NULL,
    `ConcurrencyStamp` longtext NULL,
    `PhoneNumber` longtext NULL,
    `PhoneNumberConfirmed` tinyint(1) NOT NULL,
    `TwoFactorEnabled` tinyint(1) NOT NULL,
    `LockoutEnd` datetime NULL,
    `LockoutEnabled` tinyint(1) NOT NULL,
    `AccessFailedCount` int NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `AuditLogs` (
    `Id` bigint NOT NULL AUTO_INCREMENT,
    `ActorId` char(36) NULL,
    `Action` varchar(100) NOT NULL,
    `EntityType` varchar(150) NULL,
    `EntityId` varchar(100) NULL,
    `OccurredAt` datetime(6) NOT NULL,
    `CorrelationId` varchar(100) NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `ContentSources` (
    `Id` char(36) NOT NULL,
    `Name` varchar(200) NOT NULL,
    `LocalizedName` varchar(200) NULL,
    `SourceType` varchar(24) NOT NULL,
    `ExtractionMethod` varchar(24) NOT NULL,
    `BaseUrl` varchar(512) NOT NULL,
    `FeedUrl` varchar(512) NULL,
    `SitemapUrl` varchar(512) NULL,
    `Category` varchar(60) NOT NULL,
    `Language` varchar(8) NOT NULL,
    `Priority` int NOT NULL,
    `Reliability` int NOT NULL,
    `ScanIntervalMinutes` int NOT NULL,
    `RetentionPolicy` varchar(24) NOT NULL,
    `IncludePatterns` longtext NULL,
    `ExcludePatterns` longtext NULL,
    `RequiresVerification` tinyint(1) NOT NULL,
    `RightsNote` varchar(1000) NULL,
    `Notes` longtext NULL,
    `AllowedContentTypes` varchar(300) NULL,
    `RobotsPolicy` varchar(16) NOT NULL DEFAULT 'Unchecked',
    `RobotsCheckedAt` datetime(6) NULL,
    `VerificationStatus` varchar(16) NOT NULL DEFAULT 'Unverified',
    `LastVerifiedAt` datetime(6) NULL,
    `VerifiedById` char(36) NULL,
    `IsEnabled` tinyint(1) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Health` varchar(16) NOT NULL,
    `LastScanAt` datetime(6) NULL,
    `LastSuccessAt` datetime(6) NULL,
    `LastError` varchar(1000) NULL,
    `ConsecutiveFailures` int NOT NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `ExamStages` (
    `Id` char(36) NOT NULL,
    `Code` varchar(40) NOT NULL,
    `Name` varchar(120) NOT NULL,
    `LocalizedName` varchar(160) NOT NULL,
    `SortOrder` int NOT NULL,
    `IsActive` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Permissions` (
    `Id` char(36) NOT NULL,
    `Code` varchar(100) NOT NULL,
    `Description` varchar(300) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `ScheduledJobRuns` (
    `Id` char(36) NOT NULL,
    `JobName` varchar(64) NOT NULL,
    `SlotDate` date NOT NULL,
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

CREATE TABLE `SiteSettings` (
    `Id` int NOT NULL,
    `SiteName` varchar(80) NOT NULL,
    `Tagline` varchar(200) NULL,
    `AnnouncementEnabled` tinyint(1) NOT NULL,
    `AnnouncementText` varchar(500) NULL,
    `AnnouncementTone` varchar(16) NOT NULL,
    `AnnouncementStartsAt` datetime(6) NULL,
    `AnnouncementEndsAt` datetime(6) NULL,
    `SupportEmail` varchar(254) NULL,
    `RegistrationOpen` tinyint(1) NOT NULL,
    `FooterNotice` varchar(500) NULL,
    `UpdatedById` char(36) NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `Subjects` (
    `Id` char(36) NOT NULL,
    `Code` varchar(60) NOT NULL,
    `Name` varchar(240) NOT NULL,
    `Description` longtext NULL,
    `IsActive` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `SyllabusSourceReferences` (
    `Id` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Publisher` varchar(180) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `SourceType` varchar(40) NOT NULL,
    `PublishedOn` date NULL,
    `LastVerifiedOn` date NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    `Notes` longtext NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `VivaCategories` (
    `Id` char(36) NOT NULL,
    `Slug` varchar(80) NOT NULL,
    `Name` varchar(80) NOT NULL,
    `Description` varchar(500) NULL,
    `DisplayOrder` int NOT NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `AspNetRoleClaims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `RoleId` char(36) NOT NULL,
    `ClaimType` longtext NULL,
    `ClaimValue` longtext NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_AspNetRoleClaims_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `AspNetUserClaims` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `UserId` char(36) NOT NULL,
    `ClaimType` longtext NULL,
    `ClaimValue` longtext NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_AspNetUserClaims_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `AspNetUserLogins` (
    `LoginProvider` varchar(255) NOT NULL,
    `ProviderKey` varchar(255) NOT NULL,
    `ProviderDisplayName` longtext NULL,
    `UserId` char(36) NOT NULL,
    PRIMARY KEY (`LoginProvider`, `ProviderKey`),
    CONSTRAINT `FK_AspNetUserLogins_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `AspNetUserRoles` (
    `UserId` char(36) NOT NULL,
    `RoleId` char(36) NOT NULL,
    `AssignedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `RoleId`),
    CONSTRAINT `FK_AspNetUserRoles_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_AspNetUserRoles_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `AspNetUserTokens` (
    `UserId` char(36) NOT NULL,
    `LoginProvider` varchar(255) NOT NULL,
    `Name` varchar(255) NOT NULL,
    `Value` longtext NULL,
    PRIMARY KEY (`UserId`, `LoginProvider`, `Name`),
    CONSTRAINT `FK_AspNetUserTokens_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryCollections` (
    `Id` char(36) NOT NULL,
    `OwnerId` char(36) NOT NULL,
    `Name` varchar(150) NOT NULL,
    `Description` varchar(1000) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryCollections_AspNetUsers_OwnerId` FOREIGN KEY (`OwnerId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryResources` (
    `Id` char(36) NOT NULL,
    `OwnerId` char(36) NOT NULL,
    `Kind` varchar(20) NOT NULL,
    `Category` varchar(32) NOT NULL,
    `Visibility` varchar(16) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Description` longtext NULL,
    `Authors` varchar(500) NULL,
    `SourceName` varchar(200) NULL,
    `SourceType` varchar(32) NOT NULL,
    `Website` varchar(200) NULL,
    `Url` varchar(1024) NULL,
    `PublicationDate` date NULL,
    `RightsBasis` varchar(32) NOT NULL,
    `RightsNote` varchar(1000) NULL,
    `NoteContent` longtext NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    `PublishedAt` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryResources_AspNetUsers_OwnerId` FOREIGN KEY (`OwnerId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `OfficialSources` (
    `Id` char(36) NOT NULL,
    `Name` varchar(200) NOT NULL,
    `LocalizedName` varchar(200) NULL,
    `Category` varchar(32) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `Description` longtext NULL,
    `ParentOrganization` varchar(200) NULL,
    `IsInternational` tinyint(1) NOT NULL,
    `UsageNotes` longtext NULL,
    `VerificationStatus` varchar(16) NOT NULL,
    `LastVerifiedOn` date NULL,
    `VerifiedById` char(36) NULL,
    `VerificationNote` varchar(1000) NULL,
    `Status` varchar(16) NOT NULL,
    `SortOrder` int NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_OfficialSources_AspNetUsers_VerifiedById` FOREIGN KEY (`VerifiedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `PlannerSettings` (
    `UserId` char(36) NOT NULL,
    `RevisionIntervalsJson` varchar(400) NOT NULL,
    `AgainStep` int NOT NULL,
    `HardStepDelta` int NOT NULL,
    `GoodStepDelta` int NOT NULL,
    `EasyStepDelta` int NOT NULL,
    `RetireAfterStep` int NULL,
    `DailyRevisionLimit` int NOT NULL,
    `StreakMinimumMinutes` int NOT NULL,
    `WeakTopicAccuracyPercent` int NOT NULL,
    `WeakTopicMinimumAnswers` int NOT NULL,
    `AutoQueueMistakes` tinyint(1) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`),
    CONSTRAINT `FK_PlannerSettings_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `VivaMockSessions` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Title` varchar(160) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `CommunicationRating` int NULL,
    `SubjectKnowledgeRating` int NULL,
    `ClarityRating` int NULL,
    `ConfidenceRating` int NULL,
    `FeedbackNotes` longtext NULL,
    `ImprovementAreas` longtext NULL,
    `StartedAt` datetime(6) NOT NULL,
    `CompletedAt` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaMockSessions_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `VivaProfilePreparations` (
    `UserId` char(36) NOT NULL,
    `SelfIntroduction` longtext NOT NULL,
    `AcademicBackground` longtext NOT NULL,
    `UniversityAndSubject` longtext NOT NULL,
    `HomeDistrict` longtext NOT NULL,
    `ProfessionalExperience` longtext NOT NULL,
    `CadrePreferences` longtext NOT NULL,
    `InterestsAndHobbies` longtext NOT NULL,
    `StrengthsAndDevelopmentAreas` longtext NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`),
    CONSTRAINT `FK_VivaProfilePreparations_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenGoals` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `StartDate` date NOT NULL,
    `EndDate` date NOT NULL,
    `TargetSubmissions` int NOT NULL,
    `TargetWords` int NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenGoals_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `ContentSourceScans` (
    `Id` char(36) NOT NULL,
    `SourceId` char(36) NOT NULL,
    `Trigger` varchar(16) NOT NULL,
    `Status` varchar(24) NOT NULL,
    `RequestedAt` datetime(6) NOT NULL,
    `RequestedById` char(36) NULL,
    `StartedAt` datetime(6) NULL,
    `CompletedAt` datetime(6) NULL,
    `DiscoveredCount` int NOT NULL,
    `UpdatedCount` int NOT NULL,
    `UnchangedCount` int NOT NULL,
    `FailedCount` int NOT NULL,
    `ErrorMessage` varchar(1000) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ContentSourceScans_ContentSources_SourceId` FOREIGN KEY (`SourceId`) REFERENCES `ContentSources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `DiscoveredContents` (
    `Id` char(36) NOT NULL,
    `SourceId` char(36) NOT NULL,
    `CanonicalUrl` varchar(1000) NOT NULL,
    `UrlHash` varchar(64) NOT NULL,
    `Title` varchar(500) NOT NULL,
    `Language` varchar(16) NULL,
    `Kind` varchar(16) NOT NULL,
    `PublishedAt` datetime(6) NULL,
    `Excerpt` varchar(600) NULL,
    `TextContent` longtext NULL,
    `ContentHash` varchar(64) NOT NULL,
    `ETag` varchar(200) NULL,
    `LastModifiedHeader` varchar(100) NULL,
    `Version` int NOT NULL,
    `Status` varchar(24) NOT NULL,
    `Visibility` varchar(16) NOT NULL,
    `DuplicateOfId` char(36) NULL,
    `DiscoveredAt` datetime(6) NOT NULL,
    `LastSeenAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_DiscoveredContents_ContentSources_SourceId` FOREIGN KEY (`SourceId`) REFERENCES `ContentSources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `SyllabusVersions` (
    `Id` char(36) NOT NULL,
    `ExamStageId` char(36) NOT NULL,
    `VersionLabel` varchar(120) NOT NULL,
    `TrackCode` varchar(40) NOT NULL,
    `Summary` longtext NOT NULL,
    `Coverage` varchar(20) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `EffectiveFrom` date NULL,
    `EffectiveTo` date NULL,
    `PublishedAt` datetime(6) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_SyllabusVersions_ExamStages_ExamStageId` FOREIGN KEY (`ExamStageId`) REFERENCES `ExamStages` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `RolePermissions` (
    `RoleId` char(36) NOT NULL,
    `PermissionId` char(36) NOT NULL,
    PRIMARY KEY (`RoleId`, `PermissionId`),
    CONSTRAINT `FK_RolePermissions_AspNetRoles_RoleId` FOREIGN KEY (`RoleId`) REFERENCES `AspNetRoles` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_RolePermissions_Permissions_PermissionId` FOREIGN KEY (`PermissionId`) REFERENCES `Permissions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `StudyGoals` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Period` varchar(16) NOT NULL,
    `PeriodStart` date NOT NULL,
    `Title` varchar(200) NOT NULL,
    `Metric` varchar(32) NOT NULL,
    `TargetValue` int NOT NULL,
    `SubjectId` char(36) NULL,
    `Stage` varchar(16) NULL,
    `Notes` varchar(1000) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_StudyGoals_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_StudyGoals_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `VivaQuestions` (
    `Id` char(36) NOT NULL,
    `CategoryId` char(36) NOT NULL,
    `Topic` varchar(160) NULL,
    `Prompt` longtext NOT NULL,
    `Status` varchar(20) NOT NULL,
    `BcsExamYear` int NULL,
    `ExamNumber` int NULL,
    `ExamReference` varchar(160) NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaQuestions_AspNetUsers_CreatedById` FOREIGN KEY (`CreatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_VivaQuestions_VivaCategories_CategoryId` FOREIGN KEY (`CategoryId`) REFERENCES `VivaCategories` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `LibraryBookChapters` (
    `Id` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `ChapterNumber` int NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Summary` longtext NULL,
    `StartPage` int NULL,
    `EndPage` int NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryBookChapters_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryBookDetails` (
    `ResourceId` char(36) NOT NULL,
    `Publisher` varchar(200) NULL,
    `Edition` varchar(80) NULL,
    `PublicationYear` int NULL,
    `Isbn` varchar(13) NULL,
    `PageCount` int NULL,
    `Language` varchar(60) NULL,
    PRIMARY KEY (`ResourceId`),
    CONSTRAINT `FK_LibraryBookDetails_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryCollectionItems` (
    `CollectionId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `SortOrder` int NOT NULL,
    `AddedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`CollectionId`, `ResourceId`),
    CONSTRAINT `FK_LibraryCollectionItems_LibraryCollections_CollectionId` FOREIGN KEY (`CollectionId`) REFERENCES `LibraryCollections` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryCollectionItems_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryFiles` (
    `Id` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `Role` varchar(16) NOT NULL,
    `Format` varchar(16) NOT NULL,
    `OriginalFileName` varchar(200) NOT NULL,
    `ContentType` varchar(120) NOT NULL,
    `SizeBytes` bigint NOT NULL,
    `Sha256` char(64) NOT NULL,
    `StorageProvider` varchar(40) NOT NULL,
    `StorageKey` varchar(200) NOT NULL,
    `UploadedById` char(36) NOT NULL,
    `UploadedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryFiles_AspNetUsers_UploadedById` FOREIGN KEY (`UploadedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_LibraryFiles_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryResourceSubjects` (
    `ResourceId` char(36) NOT NULL,
    `SubjectId` char(36) NOT NULL,
    PRIMARY KEY (`ResourceId`, `SubjectId`),
    CONSTRAINT `FK_LibraryResourceSubjects_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryResourceSubjects_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `LibraryResourceTags` (
    `ResourceId` char(36) NOT NULL,
    `Tag` varchar(60) NOT NULL,
    PRIMARY KEY (`ResourceId`, `Tag`),
    CONSTRAINT `FK_LibraryResourceTags_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntries` (
    `Id` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Summary` longtext NOT NULL,
    `Content` longtext NULL,
    `EventDate` date NOT NULL,
    `SourcePublishedOn` date NULL,
    `Category` varchar(32) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `SourceName` varchar(200) NOT NULL,
    `SourceUrl` varchar(1024) NOT NULL,
    `OfficialSourceId` char(36) NULL,
    `SourceStatus` varchar(16) NOT NULL,
    `Notes` longtext NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    `PublishedAt` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_CurrentAffairsEntries_AspNetUsers_CreatedById` FOREIGN KEY (`CreatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_CurrentAffairsEntries_OfficialSources_OfficialSourceId` FOREIGN KEY (`OfficialSourceId`) REFERENCES `OfficialSources` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `OfficialSourceTags` (
    `SourceId` char(36) NOT NULL,
    `Tag` varchar(60) NOT NULL,
    PRIMARY KEY (`SourceId`, `Tag`),
    CONSTRAINT `FK_OfficialSourceTags_OfficialSources_SourceId` FOREIGN KEY (`SourceId`) REFERENCES `OfficialSources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `DiscoveredContentVersions` (
    `Id` char(36) NOT NULL,
    `ContentId` char(36) NOT NULL,
    `Version` int NOT NULL,
    `Title` varchar(500) NOT NULL,
    `Excerpt` varchar(600) NULL,
    `TextContent` longtext NULL,
    `ContentHash` varchar(64) NOT NULL,
    `CapturedAt` datetime(6) NOT NULL,
    `ScanId` char(36) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_DiscoveredContentVersions_DiscoveredContents_ContentId` FOREIGN KEY (`ContentId`) REFERENCES `DiscoveredContents` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `SyllabusSubjects` (
    `Id` char(36) NOT NULL,
    `SyllabusVersionId` char(36) NOT NULL,
    `SubjectId` char(36) NOT NULL,
    `SortOrder` int NOT NULL,
    `Marks` int NULL,
    `IsRequired` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_SyllabusSubjects_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_SyllabusSubjects_SyllabusVersions_SyllabusVersionId` FOREIGN KEY (`SyllabusVersionId`) REFERENCES `SyllabusVersions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `SyllabusVersionSources` (
    `SyllabusVersionId` char(36) NOT NULL,
    `SourceReferenceId` char(36) NOT NULL,
    `Notes` varchar(1000) NULL,
    PRIMARY KEY (`SyllabusVersionId`, `SourceReferenceId`),
    CONSTRAINT `FK_SyllabusVersionSources_SyllabusSourceReferences_SourceRefere~` FOREIGN KEY (`SourceReferenceId`) REFERENCES `SyllabusSourceReferences` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_SyllabusVersionSources_SyllabusVersions_SyllabusVersionId` FOREIGN KEY (`SyllabusVersionId`) REFERENCES `SyllabusVersions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `VivaAnswerNotes` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Content` longtext NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaAnswerNotes_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_VivaAnswerNotes_VivaQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `VivaQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `VivaBookmarks` (
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `QuestionId`),
    CONSTRAINT `FK_VivaBookmarks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_VivaBookmarks_VivaQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `VivaQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `VivaMockSessionQuestions` (
    `Id` char(36) NOT NULL,
    `SessionId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Sequence` int NOT NULL,
    `PromptSnapshot` longtext NOT NULL,
    `CategorySnapshot` varchar(80) NOT NULL,
    `TopicSnapshot` varchar(160) NULL,
    `AnswerNotes` longtext NOT NULL,
    `NeedsRevision` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaMockSessionQuestions_VivaMockSessions_SessionId` FOREIGN KEY (`SessionId`) REFERENCES `VivaMockSessions` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_VivaMockSessionQuestions_VivaQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `VivaQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `VivaQuestionHistory` (
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `LastViewedAt` datetime(6) NOT NULL,
    `ViewCount` int NOT NULL,
    PRIMARY KEY (`UserId`, `QuestionId`),
    CONSTRAINT `FK_VivaQuestionHistory_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_VivaQuestionHistory_VivaQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `VivaQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `VivaQuestionReferences` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Type` varchar(24) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Publisher` varchar(180) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `Citation` varchar(500) NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaQuestionReferences_VivaQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `VivaQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryBookmarks` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `ChapterId` char(36) NULL,
    `Page` int NULL,
    `Label` varchar(200) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryBookmarks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryBookmarks_LibraryBookChapters_ChapterId` FOREIGN KEY (`ChapterId`) REFERENCES `LibraryBookChapters` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_LibraryBookmarks_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryChapterResources` (
    `ChapterId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    PRIMARY KEY (`ChapterId`, `ResourceId`),
    CONSTRAINT `FK_LibraryChapterResources_LibraryBookChapters_ChapterId` FOREIGN KEY (`ChapterId`) REFERENCES `LibraryBookChapters` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryChapterResources_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryPersonalNotes` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `ChapterId` char(36) NULL,
    `Page` int NULL,
    `Content` longtext NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_LibraryPersonalNotes_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryPersonalNotes_LibraryBookChapters_ChapterId` FOREIGN KEY (`ChapterId`) REFERENCES `LibraryBookChapters` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_LibraryPersonalNotes_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `LibraryReadingProgress` (
    `UserId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `CurrentChapterId` char(36) NULL,
    `CurrentPage` int NULL,
    `TotalPages` int NULL,
    `PercentComplete` int NOT NULL,
    `StartedAt` datetime(6) NULL,
    `CompletedAt` datetime(6) NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `ResourceId`),
    CONSTRAINT `FK_LibraryReadingProgress_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryReadingProgress_LibraryBookChapters_CurrentChapterId` FOREIGN KEY (`CurrentChapterId`) REFERENCES `LibraryBookChapters` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_LibraryReadingProgress_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsBookmarks` (
    `UserId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `EntryId`),
    CONSTRAINT `FK_CurrentAffairsBookmarks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsBookmarks_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntryQuestions` (
    `EntryId` char(36) NOT NULL,
    `QuestionType` varchar(16) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    PRIMARY KEY (`EntryId`, `QuestionType`, `QuestionId`),
    CONSTRAINT `FK_CurrentAffairsEntryQuestions_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntryReferences` (
    `Id` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `Kind` varchar(16) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Url` varchar(1024) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_CurrentAffairsEntryReferences_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntryResources` (
    `EntryId` char(36) NOT NULL,
    `ResourceId` char(36) NOT NULL,
    PRIMARY KEY (`EntryId`, `ResourceId`),
    CONSTRAINT `FK_CurrentAffairsEntryResources_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsEntryResources_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntrySubjects` (
    `EntryId` char(36) NOT NULL,
    `SubjectId` char(36) NOT NULL,
    PRIMARY KEY (`EntryId`, `SubjectId`),
    CONSTRAINT `FK_CurrentAffairsEntrySubjects_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsEntrySubjects_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `CurrentAffairsEntryTags` (
    `EntryId` char(36) NOT NULL,
    `Tag` varchar(60) NOT NULL,
    PRIMARY KEY (`EntryId`, `Tag`),
    CONSTRAINT `FK_CurrentAffairsEntryTags_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsRevisions` (
    `UserId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `ReviewCount` int NOT NULL,
    `Step` int NOT NULL,
    `IntervalDays` int NOT NULL,
    `NextReviewOn` date NOT NULL,
    `LastReviewedAt` datetime(6) NULL,
    `LastOutcome` varchar(16) NULL,
    `AddedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `EntryId`),
    CONSTRAINT `FK_CurrentAffairsRevisions_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsRevisions_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsStudyNotes` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `EntryId` char(36) NOT NULL,
    `Content` longtext NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_CurrentAffairsStudyNotes_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsStudyNotes_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `Papers` (
    `Id` char(36) NOT NULL,
    `SyllabusSubjectId` char(36) NOT NULL,
    `Code` varchar(60) NOT NULL,
    `Name` varchar(240) NOT NULL,
    `SortOrder` int NOT NULL,
    `MaxMarks` int NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Papers_SyllabusSubjects_SyllabusSubjectId` FOREIGN KEY (`SyllabusSubjectId`) REFERENCES `SyllabusSubjects` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `VivaAnswerNoteRevisions` (
    `Id` char(36) NOT NULL,
    `AnswerNoteId` char(36) NOT NULL,
    `RevisionNumber` int NOT NULL,
    `Content` longtext NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_VivaAnswerNoteRevisions_VivaAnswerNotes_AnswerNoteId` FOREIGN KEY (`AnswerNoteId`) REFERENCES `VivaAnswerNotes` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `SyllabusItems` (
    `Id` char(36) NOT NULL,
    `SyllabusSubjectId` char(36) NOT NULL,
    `PaperId` char(36) NULL,
    `ParentId` char(36) NULL,
    `Kind` varchar(20) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Description` longtext NULL,
    `SortOrder` int NOT NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_SyllabusItems_Papers_PaperId` FOREIGN KEY (`PaperId`) REFERENCES `Papers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_SyllabusItems_SyllabusItems_ParentId` FOREIGN KEY (`ParentId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_SyllabusItems_SyllabusSubjects_SyllabusSubjectId` FOREIGN KEY (`SyllabusSubjectId`) REFERENCES `SyllabusSubjects` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `CurrentAffairsEntryTopics` (
    `EntryId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    PRIMARY KEY (`EntryId`, `SyllabusItemId`),
    CONSTRAINT `FK_CurrentAffairsEntryTopics_CurrentAffairsEntries_EntryId` FOREIGN KEY (`EntryId`) REFERENCES `CurrentAffairsEntries` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_CurrentAffairsEntryTopics_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `LibraryChapterTopics` (
    `ChapterId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    PRIMARY KEY (`ChapterId`, `SyllabusItemId`),
    CONSTRAINT `FK_LibraryChapterTopics_LibraryBookChapters_ChapterId` FOREIGN KEY (`ChapterId`) REFERENCES `LibraryBookChapters` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryChapterTopics_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `LibraryResourceTopics` (
    `ResourceId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    PRIMARY KEY (`ResourceId`, `SyllabusItemId`),
    CONSTRAINT `FK_LibraryResourceTopics_LibraryResources_ResourceId` FOREIGN KEY (`ResourceId`) REFERENCES `LibraryResources` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_LibraryResourceTopics_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `McqExamSets` (
    `Id` char(36) NOT NULL,
    `SyllabusVersionId` char(36) NOT NULL,
    `SubjectId` char(36) NULL,
    `SyllabusItemId` char(36) NULL,
    `Name` varchar(180) NOT NULL,
    `Instructions` longtext NOT NULL,
    `Mode` varchar(20) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `QuestionCount` int NOT NULL,
    `DurationSeconds` int NULL,
    `BcsExamYear` int NULL,
    `Difficulty` varchar(20) NULL,
    `MarksCorrect` decimal(8,2) NOT NULL,
    `MarksIncorrect` decimal(8,2) NOT NULL,
    `MarksUnanswered` decimal(8,2) NOT NULL,
    `ShowFeedbackImmediately` tinyint(1) NOT NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqExamSets_AspNetUsers_CreatedById` FOREIGN KEY (`CreatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_McqExamSets_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_McqExamSets_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_McqExamSets_SyllabusVersions_SyllabusVersionId` FOREIGN KEY (`SyllabusVersionId`) REFERENCES `SyllabusVersions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `McqQuestions` (
    `Id` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    `Prompt` longtext NOT NULL,
    `Explanation` longtext NULL,
    `ImageUrl` varchar(1024) NULL,
    `Type` varchar(24) NOT NULL,
    `Difficulty` varchar(20) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `BcsExamYear` int NULL,
    `ExamNumber` int NULL,
    `ExamReference` varchar(160) NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqQuestions_AspNetUsers_CreatedById` FOREIGN KEY (`CreatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_McqQuestions_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `MistakeEntries` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `SourceType` varchar(16) NOT NULL,
    `QuestionId` char(36) NULL,
    `QuestionText` longtext NOT NULL,
    `YourAnswer` longtext NULL,
    `CorrectAnswerReference` longtext NOT NULL,
    `Explanation` longtext NULL,
    `Category` varchar(16) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `SyllabusItemId` char(36) NULL,
    `ReviewOn` date NULL,
    `ResolvedAt` datetime(6) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_MistakeEntries_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_MistakeEntries_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `RevisionItems` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `SourceType` varchar(24) NOT NULL,
    `SourceId` char(36) NULL,
    `Title` varchar(300) NOT NULL,
    `SyllabusItemId` char(36) NULL,
    `Reason` varchar(16) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `Step` int NOT NULL,
    `IntervalDays` int NOT NULL,
    `DueOn` date NOT NULL,
    `ReviewCount` int NOT NULL,
    `LapseCount` int NOT NULL,
    `LastOutcome` varchar(16) NULL,
    `LastReviewedAt` datetime(6) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_RevisionItems_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_RevisionItems_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `StudySchedules` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Title` varchar(200) NOT NULL,
    `DaysOfWeek` int NOT NULL,
    `StartTime` time(6) NULL,
    `PlannedMinutes` int NOT NULL,
    `Priority` varchar(16) NOT NULL,
    `SubjectId` char(36) NULL,
    `SyllabusItemId` char(36) NULL,
    `Stage` varchar(16) NULL,
    `StartDate` date NOT NULL,
    `EndDate` date NULL,
    `IsActive` tinyint(1) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_StudySchedules_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_StudySchedules_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_StudySchedules_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `SyllabusItemSources` (
    `SyllabusItemId` char(36) NOT NULL,
    `SourceReferenceId` char(36) NOT NULL,
    PRIMARY KEY (`SyllabusItemId`, `SourceReferenceId`),
    CONSTRAINT `FK_SyllabusItemSources_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_SyllabusItemSources_SyllabusSourceReferences_SourceReference~` FOREIGN KEY (`SourceReferenceId`) REFERENCES `SyllabusSourceReferences` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `TopicProgress` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    `IsCompleted` tinyint(1) NOT NULL,
    `CompletedAt` datetime(6) NULL,
    `Mastery` int NULL,
    `MasteryUpdatedAt` datetime(6) NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_TopicProgress_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_TopicProgress_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenQuestions` (
    `Id` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    `Prompt` longtext NOT NULL,
    `Type` varchar(24) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `BcsExamYear` int NULL,
    `ExamNumber` int NULL,
    `ExamReference` varchar(160) NULL,
    `Marks` decimal(8,2) NULL,
    `AnswerGuidance` longtext NULL,
    `CreatedById` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenQuestions_AspNetUsers_CreatedById` FOREIGN KEY (`CreatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_WrittenQuestions_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `WrittenStudyNotes` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `SyllabusItemId` char(36) NOT NULL,
    `Title` varchar(200) NOT NULL,
    `Content` longtext NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenStudyNotes_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_WrittenStudyNotes_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `McqAttempts` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `ExamSetId` char(36) NOT NULL,
    `ExamSetNameSnapshot` varchar(180) NOT NULL,
    `Mode` varchar(20) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `StartedAt` datetime(6) NOT NULL,
    `ExpiresAt` datetime(6) NULL,
    `SubmittedAt` datetime(6) NULL,
    `DurationSeconds` int NULL,
    `MarksCorrect` decimal(8,2) NOT NULL,
    `MarksIncorrect` decimal(8,2) NOT NULL,
    `MarksUnanswered` decimal(8,2) NOT NULL,
    `ShowFeedbackImmediately` tinyint(1) NOT NULL,
    `IsTimedOut` tinyint(1) NOT NULL,
    `Score` decimal(10,2) NULL,
    `MaximumScore` decimal(10,2) NOT NULL,
    `CorrectCount` int NOT NULL,
    `IncorrectCount` int NOT NULL,
    `UnansweredCount` int NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqAttempts_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_McqAttempts_McqExamSets_ExamSetId` FOREIGN KEY (`ExamSetId`) REFERENCES `McqExamSets` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `McqBookmarks` (
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `QuestionId`),
    CONSTRAINT `FK_McqBookmarks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_McqBookmarks_McqQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `McqQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `McqQuestionOptions` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Text` longtext NOT NULL,
    `SortOrder` int NOT NULL,
    `IsCorrect` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqQuestionOptions_McqQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `McqQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqQuestionSourceReferences` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Publisher` varchar(180) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `Citation` varchar(500) NULL,
    `PublishedOn` date NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqQuestionSourceReferences_McqQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `McqQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqQuestionTags` (
    `QuestionId` char(36) NOT NULL,
    `Tag` varchar(60) NOT NULL,
    PRIMARY KEY (`QuestionId`, `Tag`),
    CONSTRAINT `FK_McqQuestionTags_McqQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `McqQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `RevisionLogs` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `RevisionItemId` char(36) NULL,
    `SourceType` varchar(24) NOT NULL,
    `SourceId` char(36) NULL,
    `Title` varchar(300) NOT NULL,
    `SyllabusItemId` char(36) NULL,
    `Outcome` varchar(16) NOT NULL,
    `StepBefore` int NOT NULL,
    `StepAfter` int NOT NULL,
    `IntervalDays` int NOT NULL,
    `ReviewedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_RevisionLogs_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_RevisionLogs_RevisionItems_RevisionItemId` FOREIGN KEY (`RevisionItemId`) REFERENCES `RevisionItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `StudyTasks` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `Title` varchar(200) NOT NULL,
    `Description` longtext NULL,
    `Priority` varchar(16) NOT NULL,
    `Status` varchar(16) NOT NULL,
    `ScheduledDate` date NOT NULL,
    `StartTime` time(6) NULL,
    `PlannedMinutes` int NOT NULL,
    `ActualMinutes` int NOT NULL,
    `SubjectId` char(36) NULL,
    `SyllabusItemId` char(36) NULL,
    `Stage` varchar(16) NULL,
    `ScheduleId` char(36) NULL,
    `CompletedAt` datetime(6) NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_StudyTasks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_StudyTasks_StudySchedules_ScheduleId` FOREIGN KEY (`ScheduleId`) REFERENCES `StudySchedules` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_StudyTasks_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_StudyTasks_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `WrittenAnswers` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Status` varchar(20) NOT NULL,
    `Content` longtext NOT NULL,
    `WordCount` int NOT NULL,
    `TimeSpentSeconds` int NOT NULL,
    `SelfAssessmentJson` longtext NULL,
    `StartedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    `SubmittedAt` datetime(6) NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenAnswers_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_WrittenAnswers_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `WrittenBookmarks` (
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `QuestionId`),
    CONSTRAINT `FK_WrittenBookmarks_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_WrittenBookmarks_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `WrittenModelAnswers` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Content` longtext NOT NULL,
    `Status` varchar(20) NOT NULL,
    `UpdatedById` char(36) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenModelAnswers_AspNetUsers_UpdatedById` FOREIGN KEY (`UpdatedById`) REFERENCES `AspNetUsers` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_WrittenModelAnswers_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenQuestionResources` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Url` varchar(512) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenQuestionResources_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenQuestionSourceReferences` (
    `Id` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Publisher` varchar(180) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `Citation` varchar(500) NULL,
    `PublishedOn` date NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenQuestionSourceReferences_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenQuestionTags` (
    `QuestionId` char(36) NOT NULL,
    `Tag` varchar(60) NOT NULL,
    PRIMARY KEY (`QuestionId`, `Tag`),
    CONSTRAINT `FK_WrittenQuestionTags_WrittenQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `WrittenQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqAttemptQuestions` (
    `Id` char(36) NOT NULL,
    `AttemptId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `SyllabusItemIdSnapshot` char(36) NOT NULL,
    `TopicTitleSnapshot` varchar(300) NOT NULL,
    `ParentTopicTitleSnapshot` varchar(300) NULL,
    `Position` int NOT NULL,
    `PromptSnapshot` longtext NOT NULL,
    `ExplanationSnapshot` longtext NULL,
    `ImageUrlSnapshot` varchar(1024) NULL,
    `SourcesSnapshotJson` longtext NOT NULL,
    `Type` varchar(24) NOT NULL,
    `Difficulty` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqAttemptQuestions_McqAttempts_AttemptId` FOREIGN KEY (`AttemptId`) REFERENCES `McqAttempts` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqMistakes` (
    `UserId` char(36) NOT NULL,
    `QuestionId` char(36) NOT NULL,
    `LastAttemptId` char(36) NULL,
    `Status` varchar(20) NOT NULL,
    `Notes` longtext NULL,
    `CreatedAt` datetime(6) NOT NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`UserId`, `QuestionId`),
    CONSTRAINT `FK_McqMistakes_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_McqMistakes_McqAttempts_LastAttemptId` FOREIGN KEY (`LastAttemptId`) REFERENCES `McqAttempts` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_McqMistakes_McqQuestions_QuestionId` FOREIGN KEY (`QuestionId`) REFERENCES `McqQuestions` (`Id`) ON DELETE RESTRICT
);

CREATE TABLE `StudySessions` (
    `Id` char(36) NOT NULL,
    `UserId` char(36) NOT NULL,
    `StartedAt` datetime(6) NOT NULL,
    `EndedAt` datetime(6) NULL,
    `DurationMinutes` int NOT NULL,
    `Activity` varchar(16) NOT NULL,
    `TaskId` char(36) NULL,
    `SubjectId` char(36) NULL,
    `SyllabusItemId` char(36) NULL,
    `Stage` varchar(16) NULL,
    `Notes` longtext NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_StudySessions_AspNetUsers_UserId` FOREIGN KEY (`UserId`) REFERENCES `AspNetUsers` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_StudySessions_StudyTasks_TaskId` FOREIGN KEY (`TaskId`) REFERENCES `StudyTasks` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_StudySessions_Subjects_SubjectId` FOREIGN KEY (`SubjectId`) REFERENCES `Subjects` (`Id`) ON DELETE SET NULL,
    CONSTRAINT `FK_StudySessions_SyllabusItems_SyllabusItemId` FOREIGN KEY (`SyllabusItemId`) REFERENCES `SyllabusItems` (`Id`) ON DELETE SET NULL
);

CREATE TABLE `WrittenAnswerRevisions` (
    `Id` char(36) NOT NULL,
    `AnswerId` char(36) NOT NULL,
    `RevisionNumber` int NOT NULL,
    `Kind` varchar(24) NOT NULL,
    `Content` longtext NOT NULL,
    `WordCount` int NOT NULL,
    `TimeSpentSeconds` int NOT NULL,
    `SelfAssessmentJson` longtext NULL,
    `CreatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenAnswerRevisions_WrittenAnswers_AnswerId` FOREIGN KEY (`AnswerId`) REFERENCES `WrittenAnswers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `WrittenModelAnswerReferences` (
    `Id` char(36) NOT NULL,
    `ModelAnswerId` char(36) NOT NULL,
    `Title` varchar(300) NOT NULL,
    `Publisher` varchar(180) NOT NULL,
    `Url` varchar(512) NOT NULL,
    `Citation` varchar(500) NULL,
    `VerificationStatus` varchar(20) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_WrittenModelAnswerReferences_WrittenModelAnswers_ModelAnswer~` FOREIGN KEY (`ModelAnswerId`) REFERENCES `WrittenModelAnswers` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqAttemptAnswers` (
    `AttemptQuestionId` char(36) NOT NULL,
    `SelectedOptionIdsJson` longtext NOT NULL,
    `IsMarkedForReview` tinyint(1) NOT NULL,
    `IsCorrect` tinyint(1) NULL,
    `MarksAwarded` decimal(8,2) NULL,
    `UpdatedAt` datetime(6) NOT NULL,
    PRIMARY KEY (`AttemptQuestionId`),
    CONSTRAINT `FK_McqAttemptAnswers_McqAttemptQuestions_AttemptQuestionId` FOREIGN KEY (`AttemptQuestionId`) REFERENCES `McqAttemptQuestions` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `McqAttemptOptions` (
    `Id` char(36) NOT NULL,
    `AttemptQuestionId` char(36) NOT NULL,
    `SourceOptionId` char(36) NOT NULL,
    `TextSnapshot` longtext NOT NULL,
    `SortOrder` int NOT NULL,
    `IsCorrect` tinyint(1) NOT NULL,
    PRIMARY KEY (`Id`),
    CONSTRAINT `FK_McqAttemptOptions_McqAttemptQuestions_AttemptQuestionId` FOREIGN KEY (`AttemptQuestionId`) REFERENCES `McqAttemptQuestions` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_AspNetRoleClaims_RoleId` ON `AspNetRoleClaims` (`RoleId`);

CREATE UNIQUE INDEX `RoleNameIndex` ON `AspNetRoles` (`NormalizedName`);

CREATE INDEX `IX_AspNetUserClaims_UserId` ON `AspNetUserClaims` (`UserId`);

CREATE INDEX `IX_AspNetUserLogins_UserId` ON `AspNetUserLogins` (`UserId`);

CREATE INDEX `IX_AspNetUserRoles_RoleId` ON `AspNetUserRoles` (`RoleId`);

CREATE UNIQUE INDEX `EmailIndex` ON `AspNetUsers` (`NormalizedEmail`);

CREATE UNIQUE INDEX `UserNameIndex` ON `AspNetUsers` (`NormalizedUserName`);

CREATE INDEX `IX_AuditLogs_ActorId_OccurredAt` ON `AuditLogs` (`ActorId`, `OccurredAt`);

CREATE UNIQUE INDEX `IX_ContentSources_BaseUrl` ON `ContentSources` (`BaseUrl`);

CREATE INDEX `IX_ContentSources_Category` ON `ContentSources` (`Category`);

CREATE INDEX `IX_ContentSources_Status_IsEnabled_Priority` ON `ContentSources` (`Status`, `IsEnabled`, `Priority`);

CREATE INDEX `IX_ContentSourceScans_SourceId_RequestedAt` ON `ContentSourceScans` (`SourceId`, `RequestedAt`);

CREATE INDEX `IX_ContentSourceScans_Status_RequestedAt` ON `ContentSourceScans` (`Status`, `RequestedAt`);

CREATE INDEX `IX_CurrentAffairsBookmarks_EntryId` ON `CurrentAffairsBookmarks` (`EntryId`);

CREATE INDEX `IX_CurrentAffairsBookmarks_UserId_CreatedAt` ON `CurrentAffairsBookmarks` (`UserId`, `CreatedAt`);

CREATE INDEX `IX_CurrentAffairsEntries_CreatedById` ON `CurrentAffairsEntries` (`CreatedById`);

CREATE INDEX `IX_CurrentAffairsEntries_OfficialSourceId` ON `CurrentAffairsEntries` (`OfficialSourceId`);

CREATE INDEX `IX_CurrentAffairsEntries_Status_Category_EventDate` ON `CurrentAffairsEntries` (`Status`, `Category`, `EventDate`);

CREATE INDEX `IX_CurrentAffairsEntries_Status_EventDate` ON `CurrentAffairsEntries` (`Status`, `EventDate`);

CREATE INDEX `IX_CurrentAffairsEntries_Title` ON `CurrentAffairsEntries` (`Title`);

CREATE INDEX `IX_CurrentAffairsEntryQuestions_QuestionType_QuestionId` ON `CurrentAffairsEntryQuestions` (`QuestionType`, `QuestionId`);

CREATE INDEX `IX_CurrentAffairsEntryReferences_EntryId` ON `CurrentAffairsEntryReferences` (`EntryId`);

CREATE INDEX `IX_CurrentAffairsEntryResources_ResourceId` ON `CurrentAffairsEntryResources` (`ResourceId`);

CREATE INDEX `IX_CurrentAffairsEntrySubjects_SubjectId` ON `CurrentAffairsEntrySubjects` (`SubjectId`);

CREATE INDEX `IX_CurrentAffairsEntryTags_Tag` ON `CurrentAffairsEntryTags` (`Tag`);

CREATE INDEX `IX_CurrentAffairsEntryTopics_SyllabusItemId` ON `CurrentAffairsEntryTopics` (`SyllabusItemId`);

CREATE INDEX `IX_CurrentAffairsRevisions_EntryId` ON `CurrentAffairsRevisions` (`EntryId`);

CREATE INDEX `IX_CurrentAffairsRevisions_UserId_NextReviewOn` ON `CurrentAffairsRevisions` (`UserId`, `NextReviewOn`);

CREATE INDEX `IX_CurrentAffairsStudyNotes_EntryId` ON `CurrentAffairsStudyNotes` (`EntryId`);

CREATE UNIQUE INDEX `IX_CurrentAffairsStudyNotes_UserId_EntryId` ON `CurrentAffairsStudyNotes` (`UserId`, `EntryId`);

CREATE INDEX `IX_CurrentAffairsStudyNotes_UserId_UpdatedAt` ON `CurrentAffairsStudyNotes` (`UserId`, `UpdatedAt`);

CREATE INDEX `IX_DiscoveredContents_ContentHash` ON `DiscoveredContents` (`ContentHash`);

CREATE UNIQUE INDEX `IX_DiscoveredContents_SourceId_UrlHash` ON `DiscoveredContents` (`SourceId`, `UrlHash`);

CREATE INDEX `IX_DiscoveredContents_Status_DiscoveredAt` ON `DiscoveredContents` (`Status`, `DiscoveredAt`);

CREATE UNIQUE INDEX `IX_DiscoveredContentVersions_ContentId_Version` ON `DiscoveredContentVersions` (`ContentId`, `Version`);

CREATE UNIQUE INDEX `IX_ExamStages_Code` ON `ExamStages` (`Code`);

CREATE UNIQUE INDEX `IX_LibraryBookChapters_ResourceId_ChapterNumber` ON `LibraryBookChapters` (`ResourceId`, `ChapterNumber`);

CREATE INDEX `IX_LibraryBookDetails_Isbn` ON `LibraryBookDetails` (`Isbn`);

CREATE INDEX `IX_LibraryBookmarks_ChapterId` ON `LibraryBookmarks` (`ChapterId`);

CREATE INDEX `IX_LibraryBookmarks_ResourceId` ON `LibraryBookmarks` (`ResourceId`);

CREATE INDEX `IX_LibraryBookmarks_UserId_CreatedAt` ON `LibraryBookmarks` (`UserId`, `CreatedAt`);

CREATE INDEX `IX_LibraryBookmarks_UserId_ResourceId` ON `LibraryBookmarks` (`UserId`, `ResourceId`);

CREATE INDEX `IX_LibraryChapterResources_ResourceId` ON `LibraryChapterResources` (`ResourceId`);

CREATE INDEX `IX_LibraryChapterTopics_SyllabusItemId` ON `LibraryChapterTopics` (`SyllabusItemId`);

CREATE INDEX `IX_LibraryCollectionItems_ResourceId` ON `LibraryCollectionItems` (`ResourceId`);

CREATE UNIQUE INDEX `IX_LibraryCollections_OwnerId_Name` ON `LibraryCollections` (`OwnerId`, `Name`);

CREATE UNIQUE INDEX `IX_LibraryFiles_ResourceId_Role` ON `LibraryFiles` (`ResourceId`, `Role`);

CREATE UNIQUE INDEX `IX_LibraryFiles_StorageKey` ON `LibraryFiles` (`StorageKey`);

CREATE INDEX `IX_LibraryFiles_UploadedById` ON `LibraryFiles` (`UploadedById`);

CREATE INDEX `IX_LibraryPersonalNotes_ChapterId` ON `LibraryPersonalNotes` (`ChapterId`);

CREATE INDEX `IX_LibraryPersonalNotes_ResourceId` ON `LibraryPersonalNotes` (`ResourceId`);

CREATE INDEX `IX_LibraryPersonalNotes_UserId_ResourceId_UpdatedAt` ON `LibraryPersonalNotes` (`UserId`, `ResourceId`, `UpdatedAt`);

CREATE INDEX `IX_LibraryReadingProgress_CurrentChapterId` ON `LibraryReadingProgress` (`CurrentChapterId`);

CREATE INDEX `IX_LibraryReadingProgress_ResourceId` ON `LibraryReadingProgress` (`ResourceId`);

CREATE INDEX `IX_LibraryReadingProgress_UserId_Status_UpdatedAt` ON `LibraryReadingProgress` (`UserId`, `Status`, `UpdatedAt`);

CREATE INDEX `IX_LibraryResources_OwnerId_Visibility` ON `LibraryResources` (`OwnerId`, `Visibility`);

CREATE INDEX `IX_LibraryResources_Title` ON `LibraryResources` (`Title`);

CREATE INDEX `IX_LibraryResources_UpdatedAt` ON `LibraryResources` (`UpdatedAt`);

CREATE INDEX `IX_LibraryResources_Visibility_Status_Kind` ON `LibraryResources` (`Visibility`, `Status`, `Kind`);

CREATE INDEX `IX_LibraryResourceSubjects_SubjectId` ON `LibraryResourceSubjects` (`SubjectId`);

CREATE INDEX `IX_LibraryResourceTags_Tag` ON `LibraryResourceTags` (`Tag`);

CREATE INDEX `IX_LibraryResourceTopics_SyllabusItemId` ON `LibraryResourceTopics` (`SyllabusItemId`);

CREATE UNIQUE INDEX `IX_McqAttemptOptions_AttemptQuestionId_SortOrder` ON `McqAttemptOptions` (`AttemptQuestionId`, `SortOrder`);

CREATE UNIQUE INDEX `IX_McqAttemptQuestions_AttemptId_Position` ON `McqAttemptQuestions` (`AttemptId`, `Position`);

CREATE UNIQUE INDEX `IX_McqAttemptQuestions_AttemptId_QuestionId` ON `McqAttemptQuestions` (`AttemptId`, `QuestionId`);

CREATE INDEX `IX_McqAttempts_ExamSetId` ON `McqAttempts` (`ExamSetId`);

CREATE INDEX `IX_McqAttempts_UserId_StartedAt` ON `McqAttempts` (`UserId`, `StartedAt`);

CREATE INDEX `IX_McqAttempts_UserId_Status` ON `McqAttempts` (`UserId`, `Status`);

CREATE INDEX `IX_McqBookmarks_QuestionId` ON `McqBookmarks` (`QuestionId`);

CREATE INDEX `IX_McqExamSets_CreatedById` ON `McqExamSets` (`CreatedById`);

CREATE INDEX `IX_McqExamSets_Status_Mode` ON `McqExamSets` (`Status`, `Mode`);

CREATE INDEX `IX_McqExamSets_SubjectId` ON `McqExamSets` (`SubjectId`);

CREATE INDEX `IX_McqExamSets_SyllabusItemId` ON `McqExamSets` (`SyllabusItemId`);

CREATE INDEX `IX_McqExamSets_SyllabusVersionId` ON `McqExamSets` (`SyllabusVersionId`);

CREATE INDEX `IX_McqMistakes_LastAttemptId` ON `McqMistakes` (`LastAttemptId`);

CREATE INDEX `IX_McqMistakes_QuestionId` ON `McqMistakes` (`QuestionId`);

CREATE INDEX `IX_McqMistakes_UserId_Status_UpdatedAt` ON `McqMistakes` (`UserId`, `Status`, `UpdatedAt`);

CREATE UNIQUE INDEX `IX_McqQuestionOptions_QuestionId_SortOrder` ON `McqQuestionOptions` (`QuestionId`, `SortOrder`);

CREATE INDEX `IX_McqQuestions_BcsExamYear` ON `McqQuestions` (`BcsExamYear`);

CREATE INDEX `IX_McqQuestions_CreatedById` ON `McqQuestions` (`CreatedById`);

CREATE INDEX `IX_McqQuestions_ExamNumber` ON `McqQuestions` (`ExamNumber`);

CREATE INDEX `IX_McqQuestions_Status_Difficulty` ON `McqQuestions` (`Status`, `Difficulty`);

CREATE INDEX `IX_McqQuestions_SyllabusItemId` ON `McqQuestions` (`SyllabusItemId`);

CREATE INDEX `IX_McqQuestionSourceReferences_QuestionId` ON `McqQuestionSourceReferences` (`QuestionId`);

CREATE INDEX `IX_McqQuestionTags_Tag` ON `McqQuestionTags` (`Tag`);

CREATE INDEX `IX_MistakeEntries_SyllabusItemId` ON `MistakeEntries` (`SyllabusItemId`);

CREATE INDEX `IX_MistakeEntries_UserId_SourceType_QuestionId` ON `MistakeEntries` (`UserId`, `SourceType`, `QuestionId`);

CREATE INDEX `IX_MistakeEntries_UserId_Status_UpdatedAt` ON `MistakeEntries` (`UserId`, `Status`, `UpdatedAt`);

CREATE INDEX `IX_OfficialSources_Status_Category_SortOrder` ON `OfficialSources` (`Status`, `Category`, `SortOrder`);

CREATE UNIQUE INDEX `IX_OfficialSources_Url` ON `OfficialSources` (`Url`);

CREATE INDEX `IX_OfficialSources_VerifiedById` ON `OfficialSources` (`VerifiedById`);

CREATE UNIQUE INDEX `IX_Papers_SyllabusSubjectId_Code` ON `Papers` (`SyllabusSubjectId`, `Code`);

CREATE UNIQUE INDEX `IX_Permissions_Code` ON `Permissions` (`Code`);

CREATE INDEX `IX_RevisionItems_SyllabusItemId` ON `RevisionItems` (`SyllabusItemId`);

CREATE INDEX `IX_RevisionItems_UserId_SourceType_SourceId` ON `RevisionItems` (`UserId`, `SourceType`, `SourceId`);

CREATE INDEX `IX_RevisionItems_UserId_Status_DueOn` ON `RevisionItems` (`UserId`, `Status`, `DueOn`);

CREATE INDEX `IX_RevisionLogs_RevisionItemId` ON `RevisionLogs` (`RevisionItemId`);

CREATE INDEX `IX_RevisionLogs_UserId_ReviewedAt` ON `RevisionLogs` (`UserId`, `ReviewedAt`);

CREATE INDEX `IX_RevisionLogs_UserId_SourceType_SourceId` ON `RevisionLogs` (`UserId`, `SourceType`, `SourceId`);

CREATE INDEX `IX_RolePermissions_PermissionId` ON `RolePermissions` (`PermissionId`);

CREATE UNIQUE INDEX `IX_ScheduledJobRuns_JobName_SlotDate` ON `ScheduledJobRuns` (`JobName`, `SlotDate`);

CREATE INDEX `IX_StudyGoals_SubjectId` ON `StudyGoals` (`SubjectId`);

CREATE INDEX `IX_StudyGoals_UserId_Period_PeriodStart` ON `StudyGoals` (`UserId`, `Period`, `PeriodStart`);

CREATE INDEX `IX_StudySchedules_SubjectId` ON `StudySchedules` (`SubjectId`);

CREATE INDEX `IX_StudySchedules_SyllabusItemId` ON `StudySchedules` (`SyllabusItemId`);

CREATE INDEX `IX_StudySchedules_UserId_IsActive` ON `StudySchedules` (`UserId`, `IsActive`);

CREATE INDEX `IX_StudySessions_SubjectId` ON `StudySessions` (`SubjectId`);

CREATE INDEX `IX_StudySessions_SyllabusItemId` ON `StudySessions` (`SyllabusItemId`);

CREATE INDEX `IX_StudySessions_TaskId` ON `StudySessions` (`TaskId`);

CREATE INDEX `IX_StudySessions_UserId_EndedAt` ON `StudySessions` (`UserId`, `EndedAt`);

CREATE INDEX `IX_StudySessions_UserId_StartedAt` ON `StudySessions` (`UserId`, `StartedAt`);

CREATE UNIQUE INDEX `IX_StudyTasks_ScheduleId_ScheduledDate` ON `StudyTasks` (`ScheduleId`, `ScheduledDate`);

CREATE INDEX `IX_StudyTasks_SubjectId` ON `StudyTasks` (`SubjectId`);

CREATE INDEX `IX_StudyTasks_SyllabusItemId` ON `StudyTasks` (`SyllabusItemId`);

CREATE INDEX `IX_StudyTasks_UserId_ScheduledDate` ON `StudyTasks` (`UserId`, `ScheduledDate`);

CREATE INDEX `IX_StudyTasks_UserId_Status` ON `StudyTasks` (`UserId`, `Status`);

CREATE UNIQUE INDEX `IX_Subjects_Code` ON `Subjects` (`Code`);

CREATE INDEX `IX_SyllabusItems_PaperId` ON `SyllabusItems` (`PaperId`);

CREATE INDEX `IX_SyllabusItems_ParentId` ON `SyllabusItems` (`ParentId`);

CREATE INDEX `IX_SyllabusItems_SyllabusSubjectId_Kind_SortOrder` ON `SyllabusItems` (`SyllabusSubjectId`, `Kind`, `SortOrder`);

CREATE INDEX `IX_SyllabusItemSources_SourceReferenceId` ON `SyllabusItemSources` (`SourceReferenceId`);

CREATE UNIQUE INDEX `IX_SyllabusSourceReferences_Url` ON `SyllabusSourceReferences` (`Url`);

CREATE INDEX `IX_SyllabusSubjects_SubjectId` ON `SyllabusSubjects` (`SubjectId`);

CREATE INDEX `IX_SyllabusSubjects_SyllabusVersionId_SortOrder` ON `SyllabusSubjects` (`SyllabusVersionId`, `SortOrder`);

CREATE UNIQUE INDEX `IX_SyllabusSubjects_SyllabusVersionId_SubjectId` ON `SyllabusSubjects` (`SyllabusVersionId`, `SubjectId`);

CREATE UNIQUE INDEX `IX_SyllabusVersions_ExamStageId_TrackCode_VersionLabel` ON `SyllabusVersions` (`ExamStageId`, `TrackCode`, `VersionLabel`);

CREATE INDEX `IX_SyllabusVersionSources_SourceReferenceId` ON `SyllabusVersionSources` (`SourceReferenceId`);

CREATE INDEX `IX_TopicProgress_SyllabusItemId` ON `TopicProgress` (`SyllabusItemId`);

CREATE UNIQUE INDEX `IX_TopicProgress_UserId_SyllabusItemId` ON `TopicProgress` (`UserId`, `SyllabusItemId`);

CREATE UNIQUE INDEX `IX_VivaAnswerNoteRevisions_AnswerNoteId_RevisionNumber` ON `VivaAnswerNoteRevisions` (`AnswerNoteId`, `RevisionNumber`);

CREATE INDEX `IX_VivaAnswerNotes_QuestionId` ON `VivaAnswerNotes` (`QuestionId`);

CREATE UNIQUE INDEX `IX_VivaAnswerNotes_UserId_QuestionId` ON `VivaAnswerNotes` (`UserId`, `QuestionId`);

CREATE INDEX `IX_VivaBookmarks_QuestionId` ON `VivaBookmarks` (`QuestionId`);

CREATE INDEX `IX_VivaCategories_IsActive_DisplayOrder` ON `VivaCategories` (`IsActive`, `DisplayOrder`);

CREATE UNIQUE INDEX `IX_VivaCategories_Slug` ON `VivaCategories` (`Slug`);

CREATE INDEX `IX_VivaMockSessionQuestions_NeedsRevision_TopicSnapshot` ON `VivaMockSessionQuestions` (`NeedsRevision`, `TopicSnapshot`);

CREATE INDEX `IX_VivaMockSessionQuestions_QuestionId` ON `VivaMockSessionQuestions` (`QuestionId`);

CREATE UNIQUE INDEX `IX_VivaMockSessionQuestions_SessionId_QuestionId` ON `VivaMockSessionQuestions` (`SessionId`, `QuestionId`);

CREATE UNIQUE INDEX `IX_VivaMockSessionQuestions_SessionId_Sequence` ON `VivaMockSessionQuestions` (`SessionId`, `Sequence`);

CREATE INDEX `IX_VivaMockSessions_UserId_StartedAt` ON `VivaMockSessions` (`UserId`, `StartedAt`);

CREATE INDEX `IX_VivaQuestionHistory_QuestionId` ON `VivaQuestionHistory` (`QuestionId`);

CREATE INDEX `IX_VivaQuestionHistory_UserId_LastViewedAt` ON `VivaQuestionHistory` (`UserId`, `LastViewedAt`);

CREATE INDEX `IX_VivaQuestionReferences_QuestionId_Type` ON `VivaQuestionReferences` (`QuestionId`, `Type`);

CREATE INDEX `IX_VivaQuestions_BcsExamYear` ON `VivaQuestions` (`BcsExamYear`);

CREATE INDEX `IX_VivaQuestions_CategoryId` ON `VivaQuestions` (`CategoryId`);

CREATE INDEX `IX_VivaQuestions_CreatedById` ON `VivaQuestions` (`CreatedById`);

CREATE INDEX `IX_VivaQuestions_Status_CategoryId` ON `VivaQuestions` (`Status`, `CategoryId`);

CREATE INDEX `IX_VivaQuestions_Topic_Status` ON `VivaQuestions` (`Topic`, `Status`);

CREATE UNIQUE INDEX `IX_WrittenAnswerRevisions_AnswerId_RevisionNumber` ON `WrittenAnswerRevisions` (`AnswerId`, `RevisionNumber`);

CREATE INDEX `IX_WrittenAnswers_QuestionId` ON `WrittenAnswers` (`QuestionId`);

CREATE INDEX `IX_WrittenAnswers_UserId_QuestionId_Status` ON `WrittenAnswers` (`UserId`, `QuestionId`, `Status`);

CREATE INDEX `IX_WrittenAnswers_UserId_UpdatedAt` ON `WrittenAnswers` (`UserId`, `UpdatedAt`);

CREATE INDEX `IX_WrittenBookmarks_QuestionId` ON `WrittenBookmarks` (`QuestionId`);

CREATE INDEX `IX_WrittenGoals_UserId_StartDate_EndDate` ON `WrittenGoals` (`UserId`, `StartDate`, `EndDate`);

CREATE INDEX `IX_WrittenModelAnswerReferences_ModelAnswerId` ON `WrittenModelAnswerReferences` (`ModelAnswerId`);

CREATE UNIQUE INDEX `IX_WrittenModelAnswers_QuestionId` ON `WrittenModelAnswers` (`QuestionId`);

CREATE INDEX `IX_WrittenModelAnswers_UpdatedById` ON `WrittenModelAnswers` (`UpdatedById`);

CREATE UNIQUE INDEX `IX_WrittenQuestionResources_QuestionId_Url` ON `WrittenQuestionResources` (`QuestionId`, `Url`);

CREATE INDEX `IX_WrittenQuestions_BcsExamYear` ON `WrittenQuestions` (`BcsExamYear`);

CREATE INDEX `IX_WrittenQuestions_CreatedById` ON `WrittenQuestions` (`CreatedById`);

CREATE INDEX `IX_WrittenQuestions_Status_Type` ON `WrittenQuestions` (`Status`, `Type`);

CREATE INDEX `IX_WrittenQuestions_SyllabusItemId` ON `WrittenQuestions` (`SyllabusItemId`);

CREATE INDEX `IX_WrittenQuestionSourceReferences_QuestionId` ON `WrittenQuestionSourceReferences` (`QuestionId`);

CREATE INDEX `IX_WrittenQuestionTags_Tag` ON `WrittenQuestionTags` (`Tag`);

CREATE INDEX `IX_WrittenStudyNotes_SyllabusItemId` ON `WrittenStudyNotes` (`SyllabusItemId`);

CREATE INDEX `IX_WrittenStudyNotes_UserId_SyllabusItemId_UpdatedAt` ON `WrittenStudyNotes` (`UserId`, `SyllabusItemId`, `UpdatedAt`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261208211459_AddSourceVerificationAndDailyScheduler', '10.0.12');

COMMIT;


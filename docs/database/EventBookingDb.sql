-- EventBookingDb schema and seed data (all EF Core migrations), generated with:
--   dotnet ef migrations script --idempotent -p EventBooking.Data -s EventBooking.API -o docs/database/EventBookingDb.sql
-- Idempotent: safe to run on an empty database or one that already has some migrations.
-- Usage: CREATE DATABASE EventBookingDb; then run this file against it (SSMS or sqlcmd -d EventBookingDb -i EventBookingDb.sql).
-- The admin account is not in this script: the API creates it at startup from AdminAccount settings.

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [CategoryId] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(300) NULL,
        [IconName] nvarchar(50) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] int NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Locations] (
        [LocationId] int NOT NULL IDENTITY,
        [City] nvarchar(100) NOT NULL,
        [VenueName] nvarchar(150) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [State] nvarchar(100) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] int NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_Locations] PRIMARY KEY ([LocationId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [RoleId] int NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [Description] nvarchar(200) NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([RoleId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [UserId] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        [PhoneNumber] nvarchar(20) NULL,
        [RoleId] int NOT NULL DEFAULT 3,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [LastLoginAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] int NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_Users_Email] CHECK ([Email] LIKE '%_@_%._%'),
        CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([RoleId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Events] (
        [EventId] int NOT NULL IDENTITY,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(4000) NOT NULL,
        [BannerImageUrl] nvarchar(500) NULL,
        [CategoryId] int NOT NULL,
        [LocationId] int NOT NULL,
        [OrganizerId] int NOT NULL,
        [StartDateTime] datetime2 NOT NULL,
        [EndDateTime] datetime2 NOT NULL,
        [Capacity] int NOT NULL,
        [BookedSeats] int NOT NULL DEFAULT 0,
        [Fee] decimal(10,2) NOT NULL DEFAULT 0.0,
        [Status] tinyint NOT NULL DEFAULT CAST(0 AS tinyint),
        [IsFeatured] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CancellationReason] nvarchar(500) NULL,
        [CancelledAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] int NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([EventId]),
        CONSTRAINT [CK_Events_BookedSeats] CHECK ([BookedSeats] >= 0 AND [BookedSeats] <= [Capacity]),
        CONSTRAINT [CK_Events_Capacity] CHECK ([Capacity] > 0),
        CONSTRAINT [CK_Events_Dates] CHECK ([EndDateTime] > [StartDateTime]),
        CONSTRAINT [CK_Events_Fee] CHECK ([Fee] >= 0),
        CONSTRAINT [CK_Events_Status] CHECK ([Status] IN (0, 1, 2)),
        CONSTRAINT [FK_Events_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]),
        CONSTRAINT [FK_Events_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([LocationId]),
        CONSTRAINT [FK_Events_Users_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [RefreshTokenId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenHash] nvarchar(128) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([RefreshTokenId]),
        CONSTRAINT [CK_RefreshTokens_Expiry] CHECK ([ExpiresAt] > [CreatedAt]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Bookings] (
        [BookingId] int NOT NULL IDENTITY,
        [BookingReference] nvarchar(20) NOT NULL,
        [UserId] int NOT NULL,
        [EventId] int NOT NULL,
        [Status] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
        [BookedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CancelledAt] datetime2 NULL,
        [CancelledByUserId] int NULL,
        [CancellationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] int NULL,
        [UpdatedAt] datetime2 NULL,
        [UpdatedBy] int NULL,
        CONSTRAINT [PK_Bookings] PRIMARY KEY ([BookingId]),
        CONSTRAINT [CK_Bookings_Cancel] CHECK (([Status] = 1 AND [CancelledAt] IS NULL) OR ([Status] = 2 AND [CancelledAt] IS NOT NULL)),
        CONSTRAINT [CK_Bookings_Status] CHECK ([Status] IN (1, 2)),
        CONSTRAINT [FK_Bookings_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]),
        CONSTRAINT [FK_Bookings_Users_CancelledByUserId] FOREIGN KEY ([CancelledByUserId]) REFERENCES [Users] ([UserId]),
        CONSTRAINT [FK_Bookings_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [BookingDetails] (
        [BookingDetailId] int NOT NULL IDENTITY,
        [BookingId] int NOT NULL,
        [SeatCount] int NOT NULL,
        [UnitPrice] decimal(10,2) NOT NULL,
        [TotalAmount] AS [SeatCount] * [UnitPrice] PERSISTED,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_BookingDetails] PRIMARY KEY ([BookingDetailId]),
        CONSTRAINT [CK_BookingDetails_Price] CHECK ([UnitPrice] >= 0),
        CONSTRAINT [CK_BookingDetails_Seats] CHECK ([SeatCount] BETWEEN 1 AND 10),
        CONSTRAINT [FK_BookingDetails_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([BookingId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Type] tinyint NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [EventId] int NULL,
        [BookingId] int NULL,
        [IsRead] bit NOT NULL DEFAULT CAST(0 AS bit),
        [ReadAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [CK_Notifications_Read] CHECK (([IsRead] = 0 AND [ReadAt] IS NULL) OR ([IsRead] = 1 AND [ReadAt] IS NOT NULL)),
        CONSTRAINT [FK_Notifications_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([BookingId]),
        CONSTRAINT [FK_Notifications_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([EventId]),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'CategoryId', N'CreatedAt', N'CreatedBy', N'Description', N'IconName', N'IsActive', N'Name', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] ON;
    EXEC(N'INSERT INTO [Categories] ([CategoryId], [CreatedAt], [CreatedBy], [Description], [IconName], [IsActive], [Name], [UpdatedAt], [UpdatedBy])
    VALUES (1, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Tech talks, meetups and hackathons'', N''technology'', CAST(1 AS bit), N''Technology'', NULL, NULL),
    (2, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Concerts, live gigs and music festivals'', N''music'', CAST(1 AS bit), N''Music'', NULL, NULL),
    (3, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Matches, marathons and sports meets'', N''sports'', CAST(1 AS bit), N''Sports'', NULL, NULL),
    (4, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Cultural and technical college fests'', N''college'', CAST(1 AS bit), N''College Festival'', NULL, NULL),
    (5, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Conferences, summits and expos'', N''business'', CAST(1 AS bit), N''Business Conference'', NULL, NULL),
    (6, ''2026-01-01T00:00:00.0000000Z'', NULL, N''Workshops, bootcamps and certification courses'', N''training'', CAST(1 AS bit), N''Training'', NULL, NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'CategoryId', N'CreatedAt', N'CreatedBy', N'Description', N'IconName', N'IsActive', N'Name', N'UpdatedAt', N'UpdatedBy') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'LocationId', N'Address', N'City', N'CreatedAt', N'CreatedBy', N'IsActive', N'State', N'UpdatedAt', N'UpdatedBy', N'VenueName') AND [object_id] = OBJECT_ID(N'[Locations]'))
        SET IDENTITY_INSERT [Locations] ON;
    EXEC(N'INSERT INTO [Locations] ([LocationId], [Address], [City], [CreatedAt], [CreatedBy], [IsActive], [State], [UpdatedAt], [UpdatedBy], [VenueName])
    VALUES (1, N''Izzat Nagar, Kondapur, Hyderabad 500084'', N''Hyderabad'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Telangana'', NULL, NULL, N''HITEX Exhibition Centre''),
    (2, N''Hitech City Road, Madhapur, Hyderabad 500081'', N''Hyderabad'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Telangana'', NULL, NULL, N''Shilpakala Vedika''),
    (3, N''Tumkur Road, Madavara, Bengaluru 562123'', N''Bengaluru'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Karnataka'', NULL, NULL, N''Bangalore International Exhibition Centre''),
    (4, N''Jayamahal Road, Vasanth Nagar, Bengaluru 560006'', N''Bengaluru'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Karnataka'', NULL, NULL, N''Palace Grounds''),
    (5, N''Mount Poonamallee Road, Nandambakkam, Chennai 600089'', N''Chennai'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Tamil Nadu'', NULL, NULL, N''Chennai Trade Centre''),
    (6, N''Western Express Highway, Goregaon East, Mumbai 400063'', N''Mumbai'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Maharashtra'', NULL, NULL, N''NESCO Centre''),
    (7, N''Old Mumbai-Pune Highway, Chinchwad, Pune 411019'', N''Pune'', ''2026-01-01T00:00:00.0000000Z'', NULL, CAST(1 AS bit), N''Maharashtra'', NULL, NULL, N''Auto Cluster Exhibition Centre'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'LocationId', N'Address', N'City', N'CreatedAt', N'CreatedBy', N'IsActive', N'State', N'UpdatedAt', N'UpdatedBy', N'VenueName') AND [object_id] = OBJECT_ID(N'[Locations]'))
        SET IDENTITY_INSERT [Locations] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] ON;
    EXEC(N'INSERT INTO [Roles] ([RoleId], [Description], [Name])
    VALUES (1, N''Manages users, categories, locations and all events'', N''Admin''),
    (2, N''Creates and manages their own events'', N''Organizer''),
    (3, N''Browses and books events'', N''User'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'RoleId', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_BookingDetails_Booking] ON [BookingDetails] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_CancelledByUserId] ON [Bookings] ([CancelledByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_Event_Status] ON [Bookings] ([EventId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_User_Status] ON [Bookings] ([UserId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Bookings_Reference] ON [Bookings] ([BookingReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Bookings_User_Event_Active] ON [Bookings] ([UserId], [EventId]) WHERE [Status] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Categories_Name] ON [Categories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Category_Start] ON [Events] ([CategoryId], [StartDateTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_Events_Featured] ON [Events] ([StartDateTime]) WHERE [IsFeatured] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Location_Start] ON [Events] ([LocationId], [StartDateTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Organizer] ON [Events] ([OrganizerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Status_Start] ON [Events] ([Status], [StartDateTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Title] ON [Events] ([Title]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Locations_City] ON [Locations] ([City]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Locations_City_Venue] ON [Locations] ([City], [VenueName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_BookingId] ON [Notifications] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_EventId] ON [Notifications] ([EventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_User_Read] ON [Notifications] ([UserId], [IsRead], [CreatedAt] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_User] ON [RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Roles_Name] ON [Roles] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_RoleId] ON [Users] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207053823_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207053823_InitialCreate', N'10.0.11');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218061257_AddPasswordResetRequests'
)
BEGIN
    CREATE TABLE [PasswordResetRequests] (
        [PasswordResetRequestId] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Status] tinyint NOT NULL,
        [RequestedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ResolvedAt] datetime2 NULL,
        [ResolvedByUserId] int NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PasswordResetRequests] PRIMARY KEY ([PasswordResetRequestId]),
        CONSTRAINT [CK_PasswordResetRequests_Resolved] CHECK (([Status] = 1 AND [ResolvedAt] IS NULL AND [ResolvedByUserId] IS NULL) OR ([Status] IN (2, 3) AND [ResolvedAt] IS NOT NULL AND [ResolvedByUserId] IS NOT NULL)),
        CONSTRAINT [CK_PasswordResetRequests_Status] CHECK ([Status] IN (1, 2, 3)),
        CONSTRAINT [FK_PasswordResetRequests_Users_ResolvedByUserId] FOREIGN KEY ([ResolvedByUserId]) REFERENCES [Users] ([UserId]),
        CONSTRAINT [FK_PasswordResetRequests_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218061257_AddPasswordResetRequests'
)
BEGIN
    CREATE INDEX [IX_PasswordResetRequests_ResolvedByUserId] ON [PasswordResetRequests] ([ResolvedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218061257_AddPasswordResetRequests'
)
BEGIN
    CREATE INDEX [IX_PasswordResetRequests_Status_Requested] ON [PasswordResetRequests] ([Status], [RequestedAt] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218061257_AddPasswordResetRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_PasswordResetRequests_User_Pending] ON [PasswordResetRequests] ([UserId]) WHERE [Status] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218061257_AddPasswordResetRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218061257_AddPasswordResetRequests', N'10.0.11');
END;

COMMIT;
GO


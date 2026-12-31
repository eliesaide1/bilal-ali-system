/* =====================================================================
   Salon System - database creation script (Microsoft SQL Server)

   Run it once when deploying, for example:

       sqlcmd -S .\SQLEXPRESS -E -i createDatabase.sql

   It is safe to run again: every object is created only if it is missing,
   and no existing data is changed.

   To use another database name, change it in the three places marked
   with "DATABASE NAME" below and in the API's appsettings.json.
   ===================================================================== */

SET NOCOUNT ON;
GO

IF DB_ID(N'SalonSystem') IS NULL          -- DATABASE NAME
BEGIN
    CREATE DATABASE [SalonSystem];        -- DATABASE NAME
END
GO

IF DB_ID(N'SalonSystem') IS NULL          -- DATABASE NAME
BEGIN
    RAISERROR('The database could not be created. Run this script with a login that is allowed to create databases.', 16, 1);
    SET NOEXEC ON;   -- skip the rest of the script
END
GO

USE [SalonSystem];                        -- DATABASE NAME
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ---------------------------------------------------------------------
   Users: the people who log in. Role is Admin or Staff.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY CLUSTERED,
        Name          NVARCHAR(80)  NOT NULL,
        Username      NVARCHAR(40)  NOT NULL,
        PasswordHash  NVARCHAR(200) NOT NULL,
        Role          NVARCHAR(20)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN (N'Admin', N'Staff')),
        IsActive      BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        FailedLogins  INT           NOT NULL CONSTRAINT DF_Users_FailedLogins DEFAULT (0),
        LockoutUntil  DATETIME2(0)  NULL,
        SecurityStamp NVARCHAR(32)  NOT NULL,
        CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSDATETIME())
    );

    -- Login looks a user up by username, and usernames must be unique.
    CREATE UNIQUE NONCLUSTERED INDEX UX_Users_Username ON dbo.Users (Username);
END
GO

/* ---------------------------------------------------------------------
   Stylists
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Stylists', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Stylists
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Stylists PRIMARY KEY CLUSTERED,
        Name          NVARCHAR(120) NOT NULL,
        Phone         NVARCHAR(40)  NOT NULL CONSTRAINT DF_Stylists_Phone DEFAULT (N''),
        CommissionPct DECIMAL(5,2)  NOT NULL CONSTRAINT DF_Stylists_CommissionPct DEFAULT (0)
                      CONSTRAINT CK_Stylists_CommissionPct CHECK (CommissionPct BETWEEN 0 AND 100),
        IsActive      BIT           NOT NULL CONSTRAINT DF_Stylists_IsActive DEFAULT (1)
    );

    -- Lists are always shown sorted by name.
    CREATE NONCLUSTERED INDEX IX_Stylists_Name ON dbo.Stylists (Name);
END
GO

/* ---------------------------------------------------------------------
   Services
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Services', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Services
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Services PRIMARY KEY CLUSTERED,
        Name        NVARCHAR(120) NOT NULL,
        Price       DECIMAL(18,2) NOT NULL CONSTRAINT CK_Services_Price CHECK (Price >= 0),
        DurationMin INT           NOT NULL CONSTRAINT DF_Services_DurationMin DEFAULT (0)
                    CONSTRAINT CK_Services_DurationMin CHECK (DurationMin BETWEEN 0 AND 600),
        IsActive    BIT           NOT NULL CONSTRAINT DF_Services_IsActive DEFAULT (1)
    );

    CREATE NONCLUSTERED INDEX IX_Services_Name ON dbo.Services (Name);
END
GO

/* ---------------------------------------------------------------------
   Products (inventory)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY CLUSTERED,
        Name       NVARCHAR(120) NOT NULL,
        Price      DECIMAL(18,2) NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
        Cost       DECIMAL(18,2) NOT NULL CONSTRAINT DF_Products_Cost DEFAULT (0) CONSTRAINT CK_Products_Cost CHECK (Cost >= 0),
        Stock      INT           NOT NULL CONSTRAINT DF_Products_Stock DEFAULT (0) CONSTRAINT CK_Products_Stock CHECK (Stock >= 0),
        LowStockAt INT           NOT NULL CONSTRAINT DF_Products_LowStockAt DEFAULT (0) CONSTRAINT CK_Products_LowStockAt CHECK (LowStockAt >= 0),
        IsActive   BIT           NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT (1),
        RowVersion ROWVERSION    NOT NULL   -- rejects an edit made from stale data
    );

    CREATE NONCLUSTERED INDEX IX_Products_Name ON dbo.Products (Name);

    -- The low-stock list on the reports only looks at active products.
    CREATE NONCLUSTERED INDEX IX_Products_Active_Stock ON dbo.Products (Stock) INCLUDE (Name, LowStockAt) WHERE IsActive = 1;
END
GO

/* ---------------------------------------------------------------------
   Clients
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Clients', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Clients
    (
        Id    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Clients PRIMARY KEY CLUSTERED,
        Name  NVARCHAR(120)  NOT NULL,
        Phone NVARCHAR(40)   NOT NULL CONSTRAINT DF_Clients_Phone DEFAULT (N''),
        Notes NVARCHAR(1000) NOT NULL CONSTRAINT DF_Clients_Notes DEFAULT (N'')
    );

    -- Clients are searched by name and by phone number.
    CREATE NONCLUSTERED INDEX IX_Clients_Name  ON dbo.Clients (Name) INCLUDE (Phone);
    CREATE NONCLUSTERED INDEX IX_Clients_Phone ON dbo.Clients (Phone);
END
GO

/* ---------------------------------------------------------------------
   Reservations
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Reservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Reservations
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY CLUSTERED,
        ReservationDate DATE          NOT NULL,
        StartTime       TIME(0)       NOT NULL,
        DurationMin     INT           NOT NULL CONSTRAINT CK_Reservations_DurationMin CHECK (DurationMin > 0),
        StylistId       INT           NOT NULL CONSTRAINT FK_Reservations_Stylists REFERENCES dbo.Stylists (Id),
        ClientId        INT           NULL     CONSTRAINT FK_Reservations_Clients  REFERENCES dbo.Clients (Id),
        Notes           NVARCHAR(500) NOT NULL CONSTRAINT DF_Reservations_Notes DEFAULT (N''),
        Status          NVARCHAR(20)  NOT NULL CONSTRAINT DF_Reservations_Status DEFAULT (N'Booked')
                        CONSTRAINT CK_Reservations_Status CHECK (Status IN (N'Booked', N'Done', N'Cancelled', N'NoShow')),
        CreatedAt       DATETIME2(0)  NOT NULL CONSTRAINT DF_Reservations_CreatedAt DEFAULT (SYSDATETIME())
    );

    -- The day view lists one date in time order; the overlap check reads one stylist on one date.
    CREATE NONCLUSTERED INDEX IX_Reservations_Date_Stylist
        ON dbo.Reservations (ReservationDate, StylistId, StartTime) INCLUDE (DurationMin, Status, ClientId);

    -- Foreign keys are indexed so that joins and client look-ups do not scan the table.
    CREATE NONCLUSTERED INDEX IX_Reservations_StylistId ON dbo.Reservations (StylistId);
    CREATE NONCLUSTERED INDEX IX_Reservations_ClientId  ON dbo.Reservations (ClientId) WHERE ClientId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.ReservationServices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReservationServices
    (
        ReservationId INT NOT NULL CONSTRAINT FK_ReservationServices_Reservations REFERENCES dbo.Reservations (Id) ON DELETE CASCADE,
        ServiceId     INT NOT NULL CONSTRAINT FK_ReservationServices_Services     REFERENCES dbo.Services (Id),
        CONSTRAINT PK_ReservationServices PRIMARY KEY CLUSTERED (ReservationId, ServiceId)
    );

    CREATE NONCLUSTERED INDEX IX_ReservationServices_ServiceId ON dbo.ReservationServices (ServiceId);
END
GO

/* ---------------------------------------------------------------------
   Sales. Names and prices are copied onto the sale so that old receipts
   and reports never change when a service, product or stylist is edited.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Sales', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Sales
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sales PRIMARY KEY CLUSTERED,   -- also the receipt number
        CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_Sales_CreatedAt DEFAULT (SYSDATETIME()),
        ClientId      INT           NULL     CONSTRAINT FK_Sales_Clients  REFERENCES dbo.Clients (Id),
        ClientName    NVARCHAR(120) NOT NULL,
        StylistId     INT           NULL     CONSTRAINT FK_Sales_Stylists REFERENCES dbo.Stylists (Id),
        StylistName   NVARCHAR(120) NOT NULL CONSTRAINT DF_Sales_StylistName DEFAULT (N''),
        CommissionPct DECIMAL(5,2)  NOT NULL CONSTRAINT DF_Sales_CommissionPct DEFAULT (0),
        ReservationId INT           NULL     CONSTRAINT FK_Sales_Reservations REFERENCES dbo.Reservations (Id),
        Subtotal      DECIMAL(18,2) NOT NULL,
        Discount      DECIMAL(18,2) NOT NULL CONSTRAINT DF_Sales_Discount DEFAULT (0),
        Total         DECIMAL(18,2) NOT NULL,
        PaymentMethod NVARCHAR(20)  NOT NULL CONSTRAINT CK_Sales_PaymentMethod CHECK (PaymentMethod IN (N'Cash', N'Card', N'Other')),
        CashierId     INT           NOT NULL CONSTRAINT FK_Sales_Users REFERENCES dbo.Users (Id),
        CashierName   NVARCHAR(80)  NOT NULL,
        CONSTRAINT CK_Sales_Amounts CHECK (Subtotal >= 0 AND Discount >= 0 AND Discount <= Subtotal AND Total = Subtotal - Discount)
    );

    -- Daily and monthly reports read a date range; the included columns cover the totals.
    CREATE NONCLUSTERED INDEX IX_Sales_CreatedAt
        ON dbo.Sales (CreatedAt) INCLUDE (Total, Discount, PaymentMethod, StylistId);

    CREATE NONCLUSTERED INDEX IX_Sales_StylistId ON dbo.Sales (StylistId, CreatedAt) WHERE StylistId IS NOT NULL;
    CREATE NONCLUSTERED INDEX IX_Sales_ClientId  ON dbo.Sales (ClientId, CreatedAt)  WHERE ClientId IS NOT NULL;
    CREATE NONCLUSTERED INDEX IX_Sales_CashierId ON dbo.Sales (CashierId);

    -- A reservation can be paid only once, even if two cashiers press the button together.
    CREATE UNIQUE NONCLUSTERED INDEX UX_Sales_ReservationId ON dbo.Sales (ReservationId) WHERE ReservationId IS NOT NULL;
END
GO

IF OBJECT_ID(N'dbo.SaleItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SaleItems
    (
        Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SaleItems PRIMARY KEY CLUSTERED,
        SaleId    INT           NOT NULL CONSTRAINT FK_SaleItems_Sales REFERENCES dbo.Sales (Id) ON DELETE CASCADE,
        Kind      NVARCHAR(20)  NOT NULL CONSTRAINT CK_SaleItems_Kind CHECK (Kind IN (N'Service', N'Product')),
        RefId     INT           NOT NULL,   -- Services.Id or Products.Id, depending on Kind
        Name      NVARCHAR(120) NOT NULL,
        UnitPrice DECIMAL(18,2) NOT NULL CONSTRAINT CK_SaleItems_UnitPrice CHECK (UnitPrice >= 0),
        Qty       INT           NOT NULL CONSTRAINT CK_SaleItems_Qty CHECK (Qty > 0)
    );

    -- Every report and receipt loads the lines of a sale.
    CREATE NONCLUSTERED INDEX IX_SaleItems_SaleId ON dbo.SaleItems (SaleId) INCLUDE (Kind, RefId, Name, UnitPrice, Qty);

    -- "How often was this service / product sold".
    CREATE NONCLUSTERED INDEX IX_SaleItems_Kind_RefId ON dbo.SaleItems (Kind, RefId);
END
GO

/* ---------------------------------------------------------------------
   Feedback: notes and complaints clients send from the feedback page of
   the website (the QR code on the counter). The API collects them from
   the website; the admin reads them in the program.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Feedback', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Feedback
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Feedback PRIMARY KEY CLUSTERED,
        RemoteId    NVARCHAR(64)   NOT NULL,   -- the id the website gave the message
        Kind        NVARCHAR(20)   NOT NULL CONSTRAINT CK_Feedback_Kind CHECK (Kind IN (N'Feedback', N'Complaint')),
        FirstName   NVARCHAR(60)   NOT NULL,
        LastName    NVARCHAR(60)   NOT NULL,
        Phone       NVARCHAR(20)   NOT NULL,
        Message     NVARCHAR(2000) NOT NULL,
        Language    NVARCHAR(5)    NOT NULL CONSTRAINT DF_Feedback_Language DEFAULT (N'en'),
        SubmittedAt DATETIME2(0)   NOT NULL,   -- when the client sent it (salon time)
        ReceivedAt  DATETIME2(0)   NOT NULL CONSTRAINT DF_Feedback_ReceivedAt DEFAULT (SYSDATETIME()),
        IsRead      BIT            NOT NULL CONSTRAINT DF_Feedback_IsRead DEFAULT (0),
        ReadAt      DATETIME2(0)   NULL,
        ReadByName  NVARCHAR(80)   NULL
    );

    -- A message collected twice from the website is stored once.
    CREATE UNIQUE NONCLUSTERED INDEX UX_Feedback_RemoteId ON dbo.Feedback (RemoteId);

    -- The list: newest first.
    CREATE NONCLUSTERED INDEX IX_Feedback_SubmittedAt ON dbo.Feedback (SubmittedAt DESC, Id DESC);

    -- The unread counter in the side bar and the "unread only" filter. Small: it only holds the unread rows.
    CREATE NONCLUSTERED INDEX IX_Feedback_Unread ON dbo.Feedback (SubmittedAt DESC, Id DESC) WHERE IsRead = 0;
END
GO

/* ---------------------------------------------------------------------
   AuditLogs: who changed what. One row per inserted, updated or deleted
   record (with the values before and after) and per login event.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        Id         BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED,
        CreatedAt  DATETIME2(3)  NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSDATETIME()),
        UserId     INT           NULL,       -- no foreign key: the log must survive whatever happens to the user
        UserName   NVARCHAR(80)  NOT NULL CONSTRAINT DF_AuditLogs_UserName DEFAULT (N''),
        Action     NVARCHAR(30)  NOT NULL,   -- Insert, Update, Delete, Login, LoginFailed, Lockout, Setup
        EntityName NVARCHAR(60)  NOT NULL,
        EntityId   NVARCHAR(40)  NOT NULL CONSTRAINT DF_AuditLogs_EntityId DEFAULT (N''),
        OldValues  NVARCHAR(MAX) NULL,       -- JSON
        NewValues  NVARCHAR(MAX) NULL,       -- JSON
        TraceId    NVARCHAR(32)  NOT NULL CONSTRAINT DF_AuditLogs_TraceId DEFAULT (N'')   -- = ApiRequestLogs.TraceId
    );

    CREATE NONCLUSTERED INDEX IX_AuditLogs_CreatedAt ON dbo.AuditLogs (CreatedAt DESC);
    CREATE NONCLUSTERED INDEX IX_AuditLogs_Entity    ON dbo.AuditLogs (EntityName, EntityId, CreatedAt DESC);
    CREATE NONCLUSTERED INDEX IX_AuditLogs_UserId    ON dbo.AuditLogs (UserId, CreatedAt DESC) WHERE UserId IS NOT NULL;
    CREATE NONCLUSTERED INDEX IX_AuditLogs_TraceId   ON dbo.AuditLogs (TraceId);
END
GO

/* ---------------------------------------------------------------------
   ApiRequestLogs: one row per API call, with the execution time, the
   request body and the response body. Passwords and login tokens are
   masked before they are stored.
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.ApiRequestLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApiRequestLogs
    (
        Id           BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ApiRequestLogs PRIMARY KEY CLUSTERED,
        CreatedAt    DATETIME2(3)   NOT NULL CONSTRAINT DF_ApiRequestLogs_CreatedAt DEFAULT (SYSDATETIME()),
        TraceId      NVARCHAR(32)   NOT NULL,
        UserId       INT            NULL,
        UserName     NVARCHAR(80)   NOT NULL CONSTRAINT DF_ApiRequestLogs_UserName DEFAULT (N''),
        Method       NVARCHAR(10)   NOT NULL,
        Path         NVARCHAR(300)  NOT NULL,
        QueryString  NVARCHAR(1000) NOT NULL CONSTRAINT DF_ApiRequestLogs_QueryString DEFAULT (N''),
        StatusCode   INT            NOT NULL,
        DurationMs   INT            NOT NULL,   -- execution time in milliseconds
        RequestBody  NVARCHAR(MAX)  NULL,
        ResponseBody NVARCHAR(MAX)  NULL,
        IpAddress    NVARCHAR(45)   NOT NULL CONSTRAINT DF_ApiRequestLogs_IpAddress DEFAULT (N'')
    );

    CREATE NONCLUSTERED INDEX IX_ApiRequestLogs_CreatedAt ON dbo.ApiRequestLogs (CreatedAt DESC) INCLUDE (Method, Path, StatusCode, DurationMs, UserName);
    CREATE NONCLUSTERED INDEX IX_ApiRequestLogs_UserId    ON dbo.ApiRequestLogs (UserId, CreatedAt DESC) WHERE UserId IS NOT NULL;
    CREATE NONCLUSTERED INDEX IX_ApiRequestLogs_TraceId   ON dbo.ApiRequestLogs (TraceId);

    -- Finding the failed calls and the slow calls.
    CREATE NONCLUSTERED INDEX IX_ApiRequestLogs_Errors ON dbo.ApiRequestLogs (CreatedAt DESC) WHERE StatusCode >= 400;
    CREATE NONCLUSTERED INDEX IX_ApiRequestLogs_DurationMs ON dbo.ApiRequestLogs (DurationMs DESC) INCLUDE (CreatedAt, Method, Path);
END
GO

PRINT 'Salon System database is ready.';
GO

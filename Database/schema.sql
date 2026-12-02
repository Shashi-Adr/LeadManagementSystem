/* =====================================================================
   Lead Management System - SQL Server schema
   Run this script once (SSMS / sqlcmd) BEFORE starting the app, or leave
   "Database:AutoCreate" = true in appsettings.json and the app will create
   the same tables itself on first start.
   The default admin user (admin@lms.com / Admin@123) is created by the app
   at first start, because passwords are hashed by ASP.NET Core.
   ===================================================================== */
IF DB_ID('LeadManagementDB') IS NULL CREATE DATABASE LeadManagementDB;
GO
USE LeadManagementDB;
GO

CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL,
    Mobile       NVARCHAR(15)  NOT NULL,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin','Counsellor')),
    IsActive     BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt    DATETIME2     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME()
);
CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email);

CREATE TABLE dbo.Leads (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Leads PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL,
    Mobile       NVARCHAR(15)  NOT NULL,
    Email        NVARCHAR(150) NULL,
    Status       NVARCHAR(10)  NOT NULL CONSTRAINT CK_Leads_Status CHECK (Status IN ('Hot','Warm','Cold')),
    Source       NVARCHAR(100) NULL,
    Remarks      NVARCHAR(500) NULL,
    AssignedToId INT NULL CONSTRAINT FK_Leads_Users REFERENCES dbo.Users(Id),
    IsConverted  BIT NOT NULL CONSTRAINT DF_Leads_IsConverted DEFAULT 0,
    ConvertedAt  DATETIME2 NULL,
    CreatedAt    DATETIME2 NOT NULL CONSTRAINT DF_Leads_CreatedAt DEFAULT SYSDATETIME()
);
CREATE UNIQUE INDEX IX_Leads_Mobile ON dbo.Leads(Mobile);
CREATE INDEX IX_Leads_AssignedToId ON dbo.Leads(AssignedToId);

CREATE TABLE dbo.Followups (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Followups PRIMARY KEY,
    LeadId       INT NOT NULL CONSTRAINT FK_Followups_Leads REFERENCES dbo.Leads(Id) ON DELETE CASCADE,
    CounsellorId INT NOT NULL CONSTRAINT FK_Followups_Users REFERENCES dbo.Users(Id),
    DueDate      DATETIME2 NOT NULL,
    Notes        NVARCHAR(500) NULL,
    Status       NVARCHAR(10) NOT NULL CONSTRAINT CK_Followups_Status CHECK (Status IN ('Pending','Done')),
    Outcome      NVARCHAR(500) NULL,
    CompletedAt  DATETIME2 NULL,
    CreatedAt    DATETIME2 NOT NULL CONSTRAINT DF_Followups_CreatedAt DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Followups_LeadId ON dbo.Followups(LeadId);
CREATE INDEX IX_Followups_Counsellor_Status_Due ON dbo.Followups(CounsellorId, Status, DueDate);

CREATE TABLE dbo.Payments (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Payments PRIMARY KEY,
    LeadId       INT NOT NULL CONSTRAINT FK_Payments_Leads REFERENCES dbo.Leads(Id),
    Amount       DECIMAL(18,2) NOT NULL CONSTRAINT CK_Payments_Amount CHECK (Amount > 0),
    PaymentDate  DATETIME2 NOT NULL,
    Mode         NVARCHAR(30) NOT NULL,
    ReferenceNo  NVARCHAR(100) NULL,
    Remarks      NVARCHAR(300) NULL,
    ReceivedById INT NOT NULL CONSTRAINT FK_Payments_Users REFERENCES dbo.Users(Id),
    CreatedAt    DATETIME2 NOT NULL CONSTRAINT DF_Payments_CreatedAt DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Payments_LeadId ON dbo.Payments(LeadId);
CREATE INDEX IX_Payments_PaymentDate ON dbo.Payments(PaymentDate);
CREATE INDEX IX_Payments_ReceivedById ON dbo.Payments(ReceivedById);

CREATE TABLE dbo.Students (
    Id            INT IDENTITY(1,1) CONSTRAINT PK_Students PRIMARY KEY,
    LeadId        INT NOT NULL CONSTRAINT FK_Students_Leads REFERENCES dbo.Leads(Id),
    Name          NVARCHAR(100) NOT NULL,
    Mobile        NVARCHAR(15)  NOT NULL,
    Email         NVARCHAR(150) NULL,
    CounsellorId  INT NOT NULL CONSTRAINT FK_Students_Users REFERENCES dbo.Users(Id),
    Course        NVARCHAR(100) NULL,
    TotalFee      DECIMAL(18,2) NOT NULL,
    AdmissionDate DATETIME2 NOT NULL
);
CREATE UNIQUE INDEX IX_Students_LeadId ON dbo.Students(LeadId);
CREATE INDEX IX_Students_CounsellorId ON dbo.Students(CounsellorId);
CREATE INDEX IX_Students_AdmissionDate ON dbo.Students(AdmissionDate);
GO

-- SQL Server DDL Script for UserManagementDb
IF DB_ID(N'UserManagementDb') IS NULL
BEGIN
    CREATE DATABASE [UserManagementDb];
END
GO

USE [UserManagementDb];
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        User_Id             INT             IDENTITY(1, 1) NOT NULL,
        user_name           NVARCHAR(100)   NOT NULL,
        email_id            NVARCHAR(255)   NOT NULL,
        firstname           NVARCHAR(100)   NOT NULL,
        lastname            NVARCHAR(100)   NULL,
        is_active           BIT             NOT NULL CONSTRAINT DF_Users_is_active DEFAULT (1),
        create_on           DATETIME2(7)    NOT NULL CONSTRAINT DF_Users_create_on DEFAULT (SYSUTCDATETIME()),
        created_by          NVARCHAR(100)   NOT NULL,
        updated_on          DATETIME2(7)    NULL,
        updated_by          NVARCHAR(100)   NULL,
        is_business_owner   BIT             NOT NULL CONSTRAINT DF_Users_is_business_owner DEFAULT (0),
        is_business_approver BIT            NOT NULL CONSTRAINT DF_Users_is_business_approver DEFAULT (0),
        is_admin            BIT             NOT NULL CONSTRAINT DF_Users_is_admin DEFAULT (0),
        is_guest_user       BIT             NOT NULL CONSTRAINT DF_Users_is_guest_user DEFAULT (0),
        designation         NVARCHAR(150)   NULL,

        CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (User_Id ASC),
        CONSTRAINT UQ_Users_user_name UNIQUE (user_name),
        CONSTRAINT UQ_Users_email_id UNIQUE (email_id),
        CONSTRAINT CK_Users_MinimumOneRole CHECK (
            is_business_owner = 1
            OR is_business_approver = 1
            OR is_admin = 1
            OR is_guest_user = 1
        )
    );

    CREATE NONCLUSTERED INDEX IX_Users_is_active
        ON dbo.Users (is_active)
        INCLUDE (user_name, email_id, firstname, lastname);
END
GO

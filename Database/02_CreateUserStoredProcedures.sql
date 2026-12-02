-- SQL Server Stored Procedures for dbo.Users in UserManagementDb
USE [UserManagementDb];
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_Create
    @UserName           NVARCHAR(100),
    @EmailId            NVARCHAR(255),
    @FirstName          NVARCHAR(100),
    @LastName           NVARCHAR(100) = NULL,
    @IsActive           BIT,
    @CreatedBy          NVARCHAR(100),
    @IsBusinessOwner    BIT,
    @IsBusinessApprover BIT,
    @IsAdmin            BIT,
    @IsGuestUser        BIT,
    @Designation        NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE LOWER(user_name) = LOWER(@UserName))
    BEGIN
        THROW 50001, N'A user with the same user_name already exists.', 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE LOWER(email_id) = LOWER(@EmailId))
    BEGIN
        THROW 50002, N'A user with the same email_id already exists.', 1;
    END

    INSERT INTO dbo.Users
    (
        user_name,
        email_id,
        firstname,
        lastname,
        is_active,
        create_on,
        created_by,
        is_business_owner,
        is_business_approver,
        is_admin,
        is_guest_user,
        designation
    )
    OUTPUT
        INSERTED.User_Id AS UserId,
        INSERTED.user_name AS UserName,
        INSERTED.email_id AS EmailId,
        INSERTED.firstname AS FirstName,
        INSERTED.lastname AS LastName,
        INSERTED.is_active AS IsActive,
        INSERTED.create_on AS CreateOn,
        INSERTED.created_by AS CreatedBy,
        INSERTED.updated_on AS UpdatedOn,
        INSERTED.updated_by AS UpdatedBy,
        INSERTED.is_business_owner AS IsBusinessOwner,
        INSERTED.is_business_approver AS IsBusinessApprover,
        INSERTED.is_admin AS IsAdmin,
        INSERTED.is_guest_user AS IsGuestUser,
        INSERTED.designation AS Designation
    VALUES
    (
        @UserName,
        @EmailId,
        @FirstName,
        @LastName,
        @IsActive,
        SYSUTCDATETIME(),
        @CreatedBy,
        @IsBusinessOwner,
        @IsBusinessApprover,
        @IsAdmin,
        @IsGuestUser,
        @Designation
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_Update
    @UserId             INT,
    @UserName           NVARCHAR(100),
    @EmailId            NVARCHAR(255),
    @FirstName          NVARCHAR(100),
    @LastName           NVARCHAR(100) = NULL,
    @IsActive           BIT,
    @UpdatedBy          NVARCHAR(100),
    @IsBusinessOwner    BIT,
    @IsBusinessApprover BIT,
    @IsAdmin            BIT,
    @IsGuestUser        BIT,
    @Designation        NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE User_Id = @UserId)
    BEGIN
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE LOWER(user_name) = LOWER(@UserName) AND User_Id <> @UserId)
    BEGIN
        THROW 50001, N'A user with the same user_name already exists.', 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE LOWER(email_id) = LOWER(@EmailId) AND User_Id <> @UserId)
    BEGIN
        THROW 50002, N'A user with the same email_id already exists.', 1;
    END

    UPDATE dbo.Users
    SET
        user_name = @UserName,
        email_id = @EmailId,
        firstname = @FirstName,
        lastname = @LastName,
        is_active = @IsActive,
        updated_on = SYSUTCDATETIME(),
        updated_by = @UpdatedBy,
        is_business_owner = @IsBusinessOwner,
        is_business_approver = @IsBusinessApprover,
        is_admin = @IsAdmin,
        is_guest_user = @IsGuestUser,
        designation = @Designation
    OUTPUT
        INSERTED.User_Id AS UserId,
        INSERTED.user_name AS UserName,
        INSERTED.email_id AS EmailId,
        INSERTED.firstname AS FirstName,
        INSERTED.lastname AS LastName,
        INSERTED.is_active AS IsActive,
        INSERTED.create_on AS CreateOn,
        INSERTED.created_by AS CreatedBy,
        INSERTED.updated_on AS UpdatedOn,
        INSERTED.updated_by AS UpdatedBy,
        INSERTED.is_business_owner AS IsBusinessOwner,
        INSERTED.is_business_approver AS IsBusinessApprover,
        INSERTED.is_admin AS IsAdmin,
        INSERTED.is_guest_user AS IsGuestUser,
        INSERTED.designation AS Designation
    WHERE User_Id = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_Delete
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.Users
    WHERE User_Id = @UserId;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_GetAll
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        User_Id AS UserId,
        user_name AS UserName,
        email_id AS EmailId,
        firstname AS FirstName,
        lastname AS LastName,
        is_active AS IsActive,
        create_on AS CreateOn,
        created_by AS CreatedBy,
        updated_on AS UpdatedOn,
        updated_by AS UpdatedBy,
        is_business_owner AS IsBusinessOwner,
        is_business_approver AS IsBusinessApprover,
        is_admin AS IsAdmin,
        is_guest_user AS IsGuestUser,
        designation AS Designation
    FROM dbo.Users
    ORDER BY User_Id ASC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        User_Id AS UserId,
        user_name AS UserName,
        email_id AS EmailId,
        firstname AS FirstName,
        lastname AS LastName,
        is_active AS IsActive,
        create_on AS CreateOn,
        created_by AS CreatedBy,
        updated_on AS UpdatedOn,
        updated_by AS UpdatedBy,
        is_business_owner AS IsBusinessOwner,
        is_business_approver AS IsBusinessApprover,
        is_admin AS IsAdmin,
        is_guest_user AS IsGuestUser,
        designation AS Designation
    FROM dbo.Users
    WHERE User_Id = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Users_GetActive
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        User_Id AS UserId,
        user_name AS UserName,
        email_id AS EmailId,
        firstname AS FirstName,
        lastname AS LastName,
        is_active AS IsActive,
        create_on AS CreateOn,
        created_by AS CreatedBy,
        updated_on AS UpdatedOn,
        updated_by AS UpdatedBy,
        is_business_owner AS IsBusinessOwner,
        is_business_approver AS IsBusinessApprover,
        is_admin AS IsAdmin,
        is_guest_user AS IsGuestUser,
        designation AS Designation
    FROM dbo.Users
    WHERE is_active = 1
    ORDER BY User_Id ASC;
END
GO

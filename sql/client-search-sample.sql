IF DB_ID(N'ShrineGlobalCertification') IS NULL
BEGIN
    CREATE DATABASE [ShrineGlobalCertification];
END;
GO

USE [ShrineGlobalCertification];
GO

IF OBJECT_ID(N'dbo.Certificates', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Certificates]
    (
        [CertificateNo] NVARCHAR(100) NOT NULL,
        [CompanyName] NVARCHAR(200) NOT NULL,
        [Address] NVARCHAR(500) NULL,
        [Country] NVARCHAR(100) NULL,
        [Scope] NVARCHAR(MAX) NULL,
        [Standard] NVARCHAR(100) NULL,
        [IssueDate] DATE NULL,
        [ExpireDate] DATE NULL,
        [Status] NVARCHAR(50) NULL,
        CONSTRAINT [UQ_Certificates_CertificateNo] UNIQUE ([CertificateNo])
    );
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM [dbo].[Certificates]
    WHERE [CertificateNo] = N'TEST-ISO9001-0001'
)
BEGIN
    INSERT INTO [dbo].[Certificates]
    (
        [CertificateNo],
        [CompanyName],
        [Address],
        [Country],
        [Scope],
        [Standard],
        [IssueDate],
        [ExpireDate],
        [Status]
    )
    VALUES
    (
        N'TEST-ISO9001-0001',
        N'ShrineGlobalCertification Sample Industries Pvt. Ltd.',
        N'New Delhi, India',
        N'India',
        N'Sample scope for testing the ShrineGlobalCertification client certificate search.',
        N'ISO 9001:2015',
        '2026-01-15',
        '2029-01-14',
        N'ACTIVE'
    );
END;
GO

SELECT
    [CertificateNo],
    [CompanyName],
    [Address],
    [Country],
    [Scope],
    [Standard],
    [IssueDate],
    [ExpireDate],
    [Status]
FROM [dbo].[Certificates]
WHERE [CertificateNo] = N'TEST-ISO9001-0001';
GO

BEGIN TRANSACTION;
CREATE TABLE [TuitionAcademicYears] (
    [Id] uniqueidentifier NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [IsCurrent] bit NOT NULL DEFAULT CAST(0 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionAcademicYears] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionAcademicYears_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionAttendanceStatuses] (
    [Id] uniqueidentifier NOT NULL,
    [CountsAsPresent] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionAttendanceStatuses] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionAttendanceStatuses_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionBatchTypes] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionBatchTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionBatchTypes_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionClassGrades] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionClassGrades] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionClassGrades_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionCourseCategories] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionCourseCategories] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionCourseCategories_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionCourseLevels] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionCourseLevels] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionCourseLevels_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionExamTypes] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionExamTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionExamTypes_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionFeeTypes] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionFeeTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionFeeTypes_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionGradeScales] (
    [Id] uniqueidentifier NOT NULL,
    [MinPercentage] decimal(18,2) NOT NULL,
    [MaxPercentage] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionGradeScales] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionGradeScales_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionGuardianRelationships] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionGuardianRelationships] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionGuardianRelationships_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionGuardians] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [FullName] nvarchar(150) NOT NULL,
    [PhoneNumber] nvarchar(30) NOT NULL,
    [AlternatePhone] nvarchar(30) NULL,
    [Email] nvarchar(256) NULL,
    [Address] nvarchar(350) NULL,
    [Occupation] nvarchar(120) NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionGuardians] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionGuardians_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionPaymentMethods] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionPaymentMethods] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionPaymentMethods_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionStudentTypes] (
    [Id] uniqueidentifier NOT NULL,
    [RequiresGuardian] bit NOT NULL DEFAULT CAST(0 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionStudentTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionStudentTypes_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionSubjects] (
    [Id] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [DisplayOrder] int NOT NULL DEFAULT 0,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_TuitionSubjects] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionSubjects_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionTeachers] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [TeacherCode] nvarchar(40) NOT NULL,
    [FullName] nvarchar(150) NOT NULL,
    [PhoneNumber] nvarchar(30) NOT NULL,
    [Email] nvarchar(256) NULL,
    [Qualification] nvarchar(200) NULL,
    [Specialization] nvarchar(200) NULL,
    [JoiningDate] date NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionTeachers] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionTeachers_OrganizationId_Id] UNIQUE ([OrganizationId], [Id])
);

CREATE TABLE [TuitionCourses] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [CourseCode] nvarchar(40) NOT NULL,
    [CourseName] nvarchar(150) NOT NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [LevelId] uniqueidentifier NOT NULL,
    [ClassId] uniqueidentifier NULL,
    [Description] nvarchar(1000) NULL,
    [DefaultMonthlyFee] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionCourses] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionCourses_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionCourses_TuitionClassGrades_OrganizationId_ClassId] FOREIGN KEY ([OrganizationId], [ClassId]) REFERENCES [TuitionClassGrades] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionCourses_TuitionCourseCategories_OrganizationId_CategoryId] FOREIGN KEY ([OrganizationId], [CategoryId]) REFERENCES [TuitionCourseCategories] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionCourses_TuitionCourseLevels_OrganizationId_LevelId] FOREIGN KEY ([OrganizationId], [LevelId]) REFERENCES [TuitionCourseLevels] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionStudents] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [AdmissionNumber] nvarchar(40) NOT NULL,
    [StudentName] nvarchar(150) NOT NULL,
    [DateOfBirth] date NULL,
    [Gender] nvarchar(20) NULL,
    [PhoneNumber] nvarchar(30) NOT NULL,
    [Email] nvarchar(256) NULL,
    [Address] nvarchar(350) NULL,
    [StudentTypeId] uniqueidentifier NOT NULL,
    [SchoolOrCollegeName] nvarchar(200) NULL,
    [ClassId] uniqueidentifier NULL,
    [AdmissionDate] date NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionStudents] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionStudents_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionStudents_TuitionClassGrades_OrganizationId_ClassId] FOREIGN KEY ([OrganizationId], [ClassId]) REFERENCES [TuitionClassGrades] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionStudents_TuitionStudentTypes_OrganizationId_StudentTypeId] FOREIGN KEY ([OrganizationId], [StudentTypeId]) REFERENCES [TuitionStudentTypes] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionBatches] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BatchCode] nvarchar(40) NOT NULL,
    [BatchName] nvarchar(150) NOT NULL,
    [CourseId] uniqueidentifier NOT NULL,
    [AcademicYearId] uniqueidentifier NOT NULL,
    [BatchTypeId] uniqueidentifier NOT NULL,
    [PrimaryTeacherId] uniqueidentifier NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [ScheduleSummary] nvarchar(300) NULL,
    [MaxCapacity] int NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionBatches] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionBatches_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatches_TuitionAcademicYears_OrganizationId_AcademicYearId] FOREIGN KEY ([OrganizationId], [AcademicYearId]) REFERENCES [TuitionAcademicYears] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatches_TuitionBatchTypes_OrganizationId_BatchTypeId] FOREIGN KEY ([OrganizationId], [BatchTypeId]) REFERENCES [TuitionBatchTypes] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatches_TuitionCourses_OrganizationId_CourseId] FOREIGN KEY ([OrganizationId], [CourseId]) REFERENCES [TuitionCourses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatches_TuitionTeachers_OrganizationId_PrimaryTeacherId] FOREIGN KEY ([OrganizationId], [PrimaryTeacherId]) REFERENCES [TuitionTeachers] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionCourseSubjects] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [CourseId] uniqueidentifier NOT NULL,
    [SubjectId] uniqueidentifier NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionCourseSubjects] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionCourseSubjects_TuitionCourses_OrganizationId_CourseId] FOREIGN KEY ([OrganizationId], [CourseId]) REFERENCES [TuitionCourses] ([OrganizationId], [Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TuitionCourseSubjects_TuitionSubjects_OrganizationId_SubjectId] FOREIGN KEY ([OrganizationId], [SubjectId]) REFERENCES [TuitionSubjects] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionInvoices] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [InvoiceNumber] nvarchar(40) NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [BillingMonth] nvarchar(7) NULL,
    [IssueDate] date NOT NULL,
    [DueDate] date NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [DiscountAmount] decimal(18,2) NOT NULL,
    [TaxAmount] decimal(18,2) NOT NULL,
    [GrandTotal] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [BalanceAmount] decimal(18,2) NOT NULL,
    [InvoiceStatus] int NOT NULL,
    [Notes] nvarchar(1000) NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionInvoices] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionInvoices_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionInvoices_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionPayments] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PaymentNumber] nvarchar(40) NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [PaymentMethodId] uniqueidentifier NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [AllocatedAmount] decimal(18,2) NOT NULL,
    [UnallocatedAmount] decimal(18,2) NOT NULL,
    [PaymentDateUtc] datetime2 NOT NULL,
    [ReferenceNumber] nvarchar(120) NULL,
    [Notes] nvarchar(1000) NULL,
    [PaymentStatus] int NOT NULL,
    [RecordedByUserId] nvarchar(128) NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionPayments] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionPayments_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionPayments_TuitionPaymentMethods_OrganizationId_PaymentMethodId] FOREIGN KEY ([OrganizationId], [PaymentMethodId]) REFERENCES [TuitionPaymentMethods] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionPayments_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionStudentGuardians] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [GuardianId] uniqueidentifier NOT NULL,
    [RelationshipId] uniqueidentifier NOT NULL,
    [IsPrimaryContact] bit NOT NULL,
    [IsEmergencyContact] bit NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionStudentGuardians] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionStudentGuardians_TuitionGuardianRelationships_OrganizationId_RelationshipId] FOREIGN KEY ([OrganizationId], [RelationshipId]) REFERENCES [TuitionGuardianRelationships] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionStudentGuardians_TuitionGuardians_OrganizationId_GuardianId] FOREIGN KEY ([OrganizationId], [GuardianId]) REFERENCES [TuitionGuardians] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionStudentGuardians_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionBatchSessions] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BatchId] uniqueidentifier NOT NULL,
    [SubjectId] uniqueidentifier NULL,
    [TeacherId] uniqueidentifier NULL,
    [SessionDate] date NOT NULL,
    [StartTime] time NOT NULL,
    [EndTime] time NOT NULL,
    [Topic] nvarchar(250) NULL,
    [Notes] nvarchar(1000) NULL,
    [SessionStatus] int NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionBatchSessions] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionBatchSessions_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionBatchSessions_TuitionBatches_OrganizationId_BatchId] FOREIGN KEY ([OrganizationId], [BatchId]) REFERENCES [TuitionBatches] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatchSessions_TuitionSubjects_OrganizationId_SubjectId] FOREIGN KEY ([OrganizationId], [SubjectId]) REFERENCES [TuitionSubjects] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatchSessions_TuitionTeachers_OrganizationId_TeacherId] FOREIGN KEY ([OrganizationId], [TeacherId]) REFERENCES [TuitionTeachers] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionBatchSubjects] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BatchId] uniqueidentifier NOT NULL,
    [SubjectId] uniqueidentifier NOT NULL,
    [TeacherId] uniqueidentifier NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionBatchSubjects] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionBatchSubjects_TuitionBatches_OrganizationId_BatchId] FOREIGN KEY ([OrganizationId], [BatchId]) REFERENCES [TuitionBatches] ([OrganizationId], [Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TuitionBatchSubjects_TuitionSubjects_OrganizationId_SubjectId] FOREIGN KEY ([OrganizationId], [SubjectId]) REFERENCES [TuitionSubjects] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionBatchSubjects_TuitionTeachers_OrganizationId_TeacherId] FOREIGN KEY ([OrganizationId], [TeacherId]) REFERENCES [TuitionTeachers] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionEnrollments] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [CourseId] uniqueidentifier NOT NULL,
    [BatchId] uniqueidentifier NOT NULL,
    [FeePlanId] uniqueidentifier NULL,
    [EnrollmentDate] date NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [EnrollmentStatus] int NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionEnrollments] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionEnrollments_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionEnrollments_TuitionBatches_OrganizationId_BatchId] FOREIGN KEY ([OrganizationId], [BatchId]) REFERENCES [TuitionBatches] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionEnrollments_TuitionCourses_OrganizationId_CourseId] FOREIGN KEY ([OrganizationId], [CourseId]) REFERENCES [TuitionCourses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionEnrollments_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionExams] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [ExamName] nvarchar(150) NOT NULL,
    [ExamTypeId] uniqueidentifier NOT NULL,
    [CourseId] uniqueidentifier NOT NULL,
    [BatchId] uniqueidentifier NOT NULL,
    [SubjectId] uniqueidentifier NULL,
    [ExamDate] date NOT NULL,
    [MaxMarks] decimal(18,2) NOT NULL,
    [PassMarks] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionExams] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionExams_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionExams_TuitionBatches_OrganizationId_BatchId] FOREIGN KEY ([OrganizationId], [BatchId]) REFERENCES [TuitionBatches] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionExams_TuitionCourses_OrganizationId_CourseId] FOREIGN KEY ([OrganizationId], [CourseId]) REFERENCES [TuitionCourses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionExams_TuitionExamTypes_OrganizationId_ExamTypeId] FOREIGN KEY ([OrganizationId], [ExamTypeId]) REFERENCES [TuitionExamTypes] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionExams_TuitionSubjects_OrganizationId_SubjectId] FOREIGN KEY ([OrganizationId], [SubjectId]) REFERENCES [TuitionSubjects] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionFeePlans] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PlanName] nvarchar(150) NOT NULL,
    [CourseId] uniqueidentifier NULL,
    [BatchId] uniqueidentifier NULL,
    [FeeTypeId] uniqueidentifier NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [BillingCycle] int NOT NULL,
    [DueDayOfMonth] int NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [RowVersion] rowversion NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionFeePlans] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionFeePlans_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionFeePlans_TuitionBatches_OrganizationId_BatchId] FOREIGN KEY ([OrganizationId], [BatchId]) REFERENCES [TuitionBatches] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionFeePlans_TuitionCourses_OrganizationId_CourseId] FOREIGN KEY ([OrganizationId], [CourseId]) REFERENCES [TuitionCourses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionFeePlans_TuitionFeeTypes_OrganizationId_FeeTypeId] FOREIGN KEY ([OrganizationId], [FeeTypeId]) REFERENCES [TuitionFeeTypes] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionInvoiceItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [InvoiceId] uniqueidentifier NOT NULL,
    [EnrollmentId] uniqueidentifier NULL,
    [FeePlanId] uniqueidentifier NULL,
    [FeeTypeId] uniqueidentifier NULL,
    [Description] nvarchar(250) NOT NULL,
    [Quantity] decimal(18,2) NOT NULL,
    [UnitAmount] decimal(18,2) NOT NULL,
    [DiscountAmount] decimal(18,2) NOT NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionInvoiceItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionInvoiceItems_TuitionInvoices_OrganizationId_InvoiceId] FOREIGN KEY ([OrganizationId], [InvoiceId]) REFERENCES [TuitionInvoices] ([OrganizationId], [Id]) ON DELETE CASCADE
);

CREATE TABLE [TuitionPaymentAllocations] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PaymentId] uniqueidentifier NOT NULL,
    [InvoiceId] uniqueidentifier NOT NULL,
    [AllocatedAmount] decimal(18,2) NOT NULL,
    [AllocatedAtUtc] datetime2 NOT NULL,
    [IsReversed] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionPaymentAllocations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionPaymentAllocations_TuitionInvoices_OrganizationId_InvoiceId] FOREIGN KEY ([OrganizationId], [InvoiceId]) REFERENCES [TuitionInvoices] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionPaymentAllocations_TuitionPayments_OrganizationId_PaymentId] FOREIGN KEY ([OrganizationId], [PaymentId]) REFERENCES [TuitionPayments] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionAttendances] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BatchSessionId] uniqueidentifier NOT NULL,
    [EnrollmentId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [AttendanceStatusId] uniqueidentifier NOT NULL,
    [Remarks] nvarchar(500) NULL,
    [RecordedByUserId] nvarchar(128) NOT NULL,
    [RecordedAtUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionAttendances] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_TuitionAttendances_OrganizationId_Id] UNIQUE ([OrganizationId], [Id]),
    CONSTRAINT [FK_TuitionAttendances_TuitionAttendanceStatuses_OrganizationId_AttendanceStatusId] FOREIGN KEY ([OrganizationId], [AttendanceStatusId]) REFERENCES [TuitionAttendanceStatuses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionAttendances_TuitionBatchSessions_OrganizationId_BatchSessionId] FOREIGN KEY ([OrganizationId], [BatchSessionId]) REFERENCES [TuitionBatchSessions] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionAttendances_TuitionEnrollments_OrganizationId_EnrollmentId] FOREIGN KEY ([OrganizationId], [EnrollmentId]) REFERENCES [TuitionEnrollments] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionAttendances_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionExamResults] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [ExamId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [EnrollmentId] uniqueidentifier NULL,
    [MarksObtained] decimal(18,2) NOT NULL,
    [Percentage] decimal(18,2) NOT NULL,
    [GradeId] uniqueidentifier NULL,
    [IsPassed] bit NOT NULL,
    [Remarks] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionExamResults] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionExamResults_TuitionExams_OrganizationId_ExamId] FOREIGN KEY ([OrganizationId], [ExamId]) REFERENCES [TuitionExams] ([OrganizationId], [Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TuitionExamResults_TuitionGradeScales_OrganizationId_GradeId] FOREIGN KEY ([OrganizationId], [GradeId]) REFERENCES [TuitionGradeScales] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionExamResults_TuitionStudents_OrganizationId_StudentId] FOREIGN KEY ([OrganizationId], [StudentId]) REFERENCES [TuitionStudents] ([OrganizationId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [TuitionAttendanceAudits] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [AttendanceId] uniqueidentifier NOT NULL,
    [PreviousStatusId] uniqueidentifier NULL,
    [NewStatusId] uniqueidentifier NOT NULL,
    [Remarks] nvarchar(500) NULL,
    [ChangedByUserId] nvarchar(128) NOT NULL,
    [ChangedAtUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionAttendanceAudits] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TuitionAttendanceAudits_TuitionAttendanceStatuses_OrganizationId_NewStatusId] FOREIGN KEY ([OrganizationId], [NewStatusId]) REFERENCES [TuitionAttendanceStatuses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionAttendanceAudits_TuitionAttendanceStatuses_OrganizationId_PreviousStatusId] FOREIGN KEY ([OrganizationId], [PreviousStatusId]) REFERENCES [TuitionAttendanceStatuses] ([OrganizationId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TuitionAttendanceAudits_TuitionAttendances_OrganizationId_AttendanceId] FOREIGN KEY ([OrganizationId], [AttendanceId]) REFERENCES [TuitionAttendances] ([OrganizationId], [Id]) ON DELETE CASCADE
);

CREATE UNIQUE INDEX [IX_TuitionAcademicYears_OrgId_Name] ON [TuitionAcademicYears] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionAcademicYears_OrgId_Status] ON [TuitionAcademicYears] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionAttendanceAudits_OrganizationId_NewStatusId] ON [TuitionAttendanceAudits] ([OrganizationId], [NewStatusId]);

CREATE INDEX [IX_TuitionAttendanceAudits_OrganizationId_PreviousStatusId] ON [TuitionAttendanceAudits] ([OrganizationId], [PreviousStatusId]);

CREATE INDEX [IX_TuitionAttendanceAudits_OrgId_AttendanceId] ON [TuitionAttendanceAudits] ([OrganizationId], [AttendanceId]);

CREATE INDEX [IX_TuitionAttendances_OrganizationId_AttendanceStatusId] ON [TuitionAttendances] ([OrganizationId], [AttendanceStatusId]);

CREATE INDEX [IX_TuitionAttendances_OrganizationId_EnrollmentId] ON [TuitionAttendances] ([OrganizationId], [EnrollmentId]);

CREATE UNIQUE INDEX [IX_TuitionAttendances_OrgId_Session_Enrollment] ON [TuitionAttendances] ([OrganizationId], [BatchSessionId], [EnrollmentId]);

CREATE INDEX [IX_TuitionAttendances_OrgId_Student_Date] ON [TuitionAttendances] ([OrganizationId], [StudentId], [RecordedAtUtc]);

CREATE UNIQUE INDEX [IX_TuitionAttendanceStatuses_OrgId_Name] ON [TuitionAttendanceStatuses] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionAttendanceStatuses_OrgId_Status] ON [TuitionAttendanceStatuses] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionBatches_BranchId] ON [TuitionBatches] ([BranchId]);

CREATE INDEX [IX_TuitionBatches_OrganizationId_AcademicYearId] ON [TuitionBatches] ([OrganizationId], [AcademicYearId]);

CREATE INDEX [IX_TuitionBatches_OrganizationId_BatchTypeId] ON [TuitionBatches] ([OrganizationId], [BatchTypeId]);

CREATE INDEX [IX_TuitionBatches_OrganizationId_CourseId] ON [TuitionBatches] ([OrganizationId], [CourseId]);

CREATE INDEX [IX_TuitionBatches_OrganizationId_PrimaryTeacherId] ON [TuitionBatches] ([OrganizationId], [PrimaryTeacherId]);

CREATE UNIQUE INDEX [IX_TuitionBatches_OrgId_BatchCode] ON [TuitionBatches] ([OrganizationId], [BatchCode]);

CREATE INDEX [IX_TuitionBatches_OrgId_Status] ON [TuitionBatches] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionBatchSessions_OrganizationId_SubjectId] ON [TuitionBatchSessions] ([OrganizationId], [SubjectId]);

CREATE INDEX [IX_TuitionBatchSessions_OrganizationId_TeacherId] ON [TuitionBatchSessions] ([OrganizationId], [TeacherId]);

CREATE INDEX [IX_TuitionBatchSessions_OrgId_Batch_Date] ON [TuitionBatchSessions] ([OrganizationId], [BatchId], [SessionDate]);

CREATE INDEX [IX_TuitionBatchSubjects_OrganizationId_SubjectId] ON [TuitionBatchSubjects] ([OrganizationId], [SubjectId]);

CREATE INDEX [IX_TuitionBatchSubjects_OrganizationId_TeacherId] ON [TuitionBatchSubjects] ([OrganizationId], [TeacherId]);

CREATE UNIQUE INDEX [IX_TuitionBatchSubjects_OrgId_Batch_Subject] ON [TuitionBatchSubjects] ([OrganizationId], [BatchId], [SubjectId]);

CREATE UNIQUE INDEX [IX_TuitionBatchTypes_OrgId_Name] ON [TuitionBatchTypes] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionBatchTypes_OrgId_Status] ON [TuitionBatchTypes] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionClassGrades_OrgId_Name] ON [TuitionClassGrades] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionClassGrades_OrgId_Status] ON [TuitionClassGrades] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionCourseCategories_OrgId_Name] ON [TuitionCourseCategories] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionCourseCategories_OrgId_Status] ON [TuitionCourseCategories] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionCourseLevels_OrgId_Name] ON [TuitionCourseLevels] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionCourseLevels_OrgId_Status] ON [TuitionCourseLevels] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionCourses_OrganizationId_CategoryId] ON [TuitionCourses] ([OrganizationId], [CategoryId]);

CREATE INDEX [IX_TuitionCourses_OrganizationId_ClassId] ON [TuitionCourses] ([OrganizationId], [ClassId]);

CREATE INDEX [IX_TuitionCourses_OrganizationId_LevelId] ON [TuitionCourses] ([OrganizationId], [LevelId]);

CREATE UNIQUE INDEX [IX_TuitionCourses_OrgId_CourseCode] ON [TuitionCourses] ([OrganizationId], [CourseCode]);

CREATE INDEX [IX_TuitionCourses_OrgId_Status] ON [TuitionCourses] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionCourseSubjects_OrganizationId_SubjectId] ON [TuitionCourseSubjects] ([OrganizationId], [SubjectId]);

CREATE UNIQUE INDEX [IX_TuitionCourseSubjects_OrgId_Course_Subject] ON [TuitionCourseSubjects] ([OrganizationId], [CourseId], [SubjectId]);

CREATE INDEX [IX_TuitionEnrollments_OrganizationId_BatchId] ON [TuitionEnrollments] ([OrganizationId], [BatchId]);

CREATE INDEX [IX_TuitionEnrollments_OrganizationId_CourseId] ON [TuitionEnrollments] ([OrganizationId], [CourseId]);

CREATE UNIQUE INDEX [IX_TuitionEnrollments_OrgId_ActiveUnique] ON [TuitionEnrollments] ([OrganizationId], [StudentId], [CourseId], [BatchId]) WHERE [EnrollmentStatus] = 1;

CREATE INDEX [IX_TuitionEnrollments_OrgId_Status] ON [TuitionEnrollments] ([OrganizationId], [EnrollmentStatus]);

CREATE INDEX [IX_TuitionExamResults_OrganizationId_GradeId] ON [TuitionExamResults] ([OrganizationId], [GradeId]);

CREATE INDEX [IX_TuitionExamResults_OrganizationId_StudentId] ON [TuitionExamResults] ([OrganizationId], [StudentId]);

CREATE UNIQUE INDEX [IX_TuitionExamResults_OrgId_Exam_Student] ON [TuitionExamResults] ([OrganizationId], [ExamId], [StudentId]);

CREATE INDEX [IX_TuitionExams_OrganizationId_CourseId] ON [TuitionExams] ([OrganizationId], [CourseId]);

CREATE INDEX [IX_TuitionExams_OrganizationId_ExamTypeId] ON [TuitionExams] ([OrganizationId], [ExamTypeId]);

CREATE INDEX [IX_TuitionExams_OrganizationId_SubjectId] ON [TuitionExams] ([OrganizationId], [SubjectId]);

CREATE INDEX [IX_TuitionExams_OrgId_Batch_Date] ON [TuitionExams] ([OrganizationId], [BatchId], [ExamDate]);

CREATE UNIQUE INDEX [IX_TuitionExamTypes_OrgId_Name] ON [TuitionExamTypes] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionExamTypes_OrgId_Status] ON [TuitionExamTypes] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionFeePlans_OrganizationId_BatchId] ON [TuitionFeePlans] ([OrganizationId], [BatchId]);

CREATE INDEX [IX_TuitionFeePlans_OrganizationId_CourseId] ON [TuitionFeePlans] ([OrganizationId], [CourseId]);

CREATE INDEX [IX_TuitionFeePlans_OrganizationId_FeeTypeId] ON [TuitionFeePlans] ([OrganizationId], [FeeTypeId]);

CREATE INDEX [IX_TuitionFeePlans_OrgId_Status] ON [TuitionFeePlans] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionFeeTypes_OrgId_Name] ON [TuitionFeeTypes] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionFeeTypes_OrgId_Status] ON [TuitionFeeTypes] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionGradeScales_OrgId_Name] ON [TuitionGradeScales] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionGradeScales_OrgId_Status] ON [TuitionGradeScales] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionGuardianRelationships_OrgId_Name] ON [TuitionGuardianRelationships] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionGuardianRelationships_OrgId_Status] ON [TuitionGuardianRelationships] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionGuardians_OrgId_Name] ON [TuitionGuardians] ([OrganizationId], [FullName]);

CREATE INDEX [IX_TuitionGuardians_OrgId_Phone] ON [TuitionGuardians] ([OrganizationId], [PhoneNumber]);

CREATE INDEX [IX_TuitionInvoiceItems_OrgId_InvoiceId] ON [TuitionInvoiceItems] ([OrganizationId], [InvoiceId]);

CREATE UNIQUE INDEX [IX_TuitionInvoices_OrgId_InvoiceNumber] ON [TuitionInvoices] ([OrganizationId], [InvoiceNumber]);

CREATE INDEX [IX_TuitionInvoices_OrgId_Student_Status] ON [TuitionInvoices] ([OrganizationId], [StudentId], [InvoiceStatus]);

CREATE INDEX [IX_TuitionPaymentAllocations_OrgId_InvoiceId] ON [TuitionPaymentAllocations] ([OrganizationId], [InvoiceId]);

CREATE INDEX [IX_TuitionPaymentAllocations_OrgId_PaymentId] ON [TuitionPaymentAllocations] ([OrganizationId], [PaymentId]);

CREATE UNIQUE INDEX [IX_TuitionPaymentMethods_OrgId_Name] ON [TuitionPaymentMethods] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionPaymentMethods_OrgId_Status] ON [TuitionPaymentMethods] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionPayments_OrganizationId_PaymentMethodId] ON [TuitionPayments] ([OrganizationId], [PaymentMethodId]);

CREATE UNIQUE INDEX [IX_TuitionPayments_OrgId_PaymentNumber] ON [TuitionPayments] ([OrganizationId], [PaymentNumber]);

CREATE INDEX [IX_TuitionPayments_OrgId_Student_Status] ON [TuitionPayments] ([OrganizationId], [StudentId], [PaymentStatus]);

CREATE INDEX [IX_TuitionStudentGuardians_OrganizationId_GuardianId] ON [TuitionStudentGuardians] ([OrganizationId], [GuardianId]);

CREATE INDEX [IX_TuitionStudentGuardians_OrganizationId_RelationshipId] ON [TuitionStudentGuardians] ([OrganizationId], [RelationshipId]);

CREATE UNIQUE INDEX [IX_TuitionStudentGuardians_OrgId_Student_Guardian] ON [TuitionStudentGuardians] ([OrganizationId], [StudentId], [GuardianId]);

CREATE INDEX [IX_TuitionStudents_OrganizationId_ClassId] ON [TuitionStudents] ([OrganizationId], [ClassId]);

CREATE INDEX [IX_TuitionStudents_OrganizationId_StudentTypeId] ON [TuitionStudents] ([OrganizationId], [StudentTypeId]);

CREATE UNIQUE INDEX [IX_TuitionStudents_OrgId_AdmissionNumber] ON [TuitionStudents] ([OrganizationId], [AdmissionNumber]);

CREATE INDEX [IX_TuitionStudents_OrgId_Name] ON [TuitionStudents] ([OrganizationId], [StudentName]);

CREATE INDEX [IX_TuitionStudents_OrgId_Phone] ON [TuitionStudents] ([OrganizationId], [PhoneNumber]);

CREATE INDEX [IX_TuitionStudents_OrgId_Status] ON [TuitionStudents] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionStudentTypes_OrgId_Name] ON [TuitionStudentTypes] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionStudentTypes_OrgId_Status] ON [TuitionStudentTypes] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionSubjects_OrgId_Name] ON [TuitionSubjects] ([OrganizationId], [Name]);

CREATE INDEX [IX_TuitionSubjects_OrgId_Status] ON [TuitionSubjects] ([OrganizationId], [Status]);

CREATE INDEX [IX_TuitionTeachers_OrgId_Status] ON [TuitionTeachers] ([OrganizationId], [Status]);

CREATE UNIQUE INDEX [IX_TuitionTeachers_OrgId_TeacherCode] ON [TuitionTeachers] ([OrganizationId], [TeacherCode]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261209071421_AddTuitionCentreModule', N'10.0.12');

COMMIT;
GO


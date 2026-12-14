DROP VIEW chapter_progress;
DROP TABLE chapter_check;
DROP TABLE attempt_concept_done;
DROP TABLE chapter_attempt;
GO

EXEC sp_rename 'family', 'Family';
EXEC sp_rename 'parent', 'Parent';
EXEC sp_rename 'child', 'Child';
EXEC sp_rename 'action_ledger', 'ActionLedger';
EXEC sp_rename 'action_done', 'ActionDone';
GO

EXEC sp_rename 'Family.family_id', 'FamilyId', 'COLUMN';
EXEC sp_rename 'Family.region', 'Region', 'COLUMN';
EXEC sp_rename 'Family.board', 'Board', 'COLUMN';
EXEC sp_rename 'Family.recovery_wrapped_key', 'RecoveryWrappedKey', 'COLUMN';
EXEC sp_rename 'Family.recovery_salt', 'RecoverySalt', 'COLUMN';
EXEC sp_rename 'Family.created_at', 'CreatedAt', 'COLUMN';
EXEC sp_rename 'pk_family', 'PK_Family', 'OBJECT';

EXEC sp_rename 'Parent.parent_id', 'ParentId', 'COLUMN';
EXEC sp_rename 'Parent.family_id', 'FamilyId', 'COLUMN';
EXEC sp_rename 'Parent.uid_hash', 'UidHash', 'COLUMN';
EXEC sp_rename 'Parent.name_enc', 'Name', 'COLUMN';
EXEC sp_rename 'Parent.email_enc', 'Email', 'COLUMN';
EXEC sp_rename 'Parent.language', 'Language', 'COLUMN';
EXEC sp_rename 'Parent.consent_version', 'ConsentVersion', 'COLUMN';
EXEC sp_rename 'Parent.consent_at', 'ConsentAt', 'COLUMN';
EXEC sp_rename 'Parent.created_at', 'CreatedAt', 'COLUMN';
EXEC sp_rename 'pk_parent', 'PK_Parent', 'OBJECT';
EXEC sp_rename 'fk_parent_family', 'FK_Parent_Family', 'OBJECT';
EXEC sp_rename 'uq_parent_uid_hash', 'UQ_Parent_UidHash', 'OBJECT';
EXEC sp_rename 'Parent.ix_parent_family', 'IX_Parent_FamilyId', 'INDEX';

EXEC sp_rename 'Child.family_id', 'FamilyId', 'COLUMN';
EXEC sp_rename 'Child.child_id', 'ChildId', 'COLUMN';
EXEC sp_rename 'Child.name_enc', 'Name', 'COLUMN';
EXEC sp_rename 'Child.school_enc', 'School', 'COLUMN';
EXEC sp_rename 'Child.birth_year_enc', 'BirthYear', 'COLUMN';
EXEC sp_rename 'Child.class_level', 'ClassLevel', 'COLUMN';
EXEC sp_rename 'Child.position', 'Position', 'COLUMN';
EXEC sp_rename 'Child.status', 'Status', 'COLUMN';
EXEC sp_rename 'Child.created_at', 'CreatedAt', 'COLUMN';
EXEC sp_rename 'fk_child_family', 'FK_Child_Family', 'OBJECT';
EXEC sp_rename 'uq_child_position', 'UQ_Child_FamilyId_Position', 'OBJECT';

EXEC sp_rename 'ActionLedger.action_type', 'ActionType', 'COLUMN';
EXEC sp_rename 'ActionLedger.action_id', 'ActionId', 'COLUMN';
EXEC sp_rename 'ActionLedger.payload', 'Payload', 'COLUMN';
EXEC sp_rename 'ActionLedger.trace_parent', 'TraceParent', 'COLUMN';
EXEC sp_rename 'ActionLedger.recorded_at', 'RecordedAt', 'COLUMN';
EXEC sp_rename 'ActionLedger.last_sent_at', 'LastSentAt', 'COLUMN';
EXEC sp_rename 'ActionLedger.confirmed_at', 'ConfirmedAt', 'COLUMN';
EXEC sp_rename 'pk_action_ledger', 'PK_ActionLedger', 'OBJECT';
EXEC sp_rename 'ActionLedger.ix_action_ledger_last_sent_at', 'IX_ActionLedger_LastSentAt', 'INDEX';

EXEC sp_rename 'ActionDone.action_type', 'ActionType', 'COLUMN';
EXEC sp_rename 'ActionDone.action_id', 'ActionId', 'COLUMN';
EXEC sp_rename 'ActionDone.subscriber', 'Subscriber', 'COLUMN';
EXEC sp_rename 'pk_action_done', 'PK_ActionDone', 'OBJECT';
EXEC sp_rename 'fk_action_done_ledger', 'FK_ActionDone_ActionLedger', 'OBJECT';
GO

ALTER TABLE Child DROP CONSTRAINT pk_child;
ALTER TABLE Child ADD CONSTRAINT PK_Child PRIMARY KEY (ChildId);
GO

CREATE TABLE [Plan] (
    PlanId varchar(128) NOT NULL CONSTRAINT PK_Plan PRIMARY KEY,
    ChapterId varchar(128) NOT NULL
);

CREATE INDEX IX_Plan_ChapterId ON [Plan] (ChapterId);

CREATE TABLE PlanProgress (
    ChildId uniqueidentifier NOT NULL CONSTRAINT FK_PlanProgress_Child REFERENCES Child (ChildId) ON DELETE CASCADE,
    PlanId varchar(128) NOT NULL CONSTRAINT FK_PlanProgress_Plan REFERENCES [Plan] (PlanId),
    StartedAt datetimeoffset NOT NULL,
    ClosedAt datetimeoffset NULL,
    ClosedAs varchar(16) NULL,
    CONSTRAINT PK_PlanProgress PRIMARY KEY (ChildId, PlanId),
    CONSTRAINT CK_PlanProgress_Closed CHECK (
        (ClosedAt IS NULL AND ClosedAs IS NULL)
        OR (ClosedAt IS NOT NULL AND ClosedAs IS NOT NULL AND ClosedAs IN ('Done', 'Regenerated'))
    )
);

CREATE INDEX IX_PlanProgress_Open ON PlanProgress (ChildId) INCLUDE (StartedAt) WHERE ClosedAt IS NULL;

CREATE TABLE AttemptProgress (
    ChildId uniqueidentifier NOT NULL,
    PlanId varchar(128) NOT NULL,
    AttemptNumber int NOT NULL,
    StartedAt datetimeoffset NOT NULL,
    CheckedAt datetimeoffset NULL,
    CONSTRAINT PK_AttemptProgress PRIMARY KEY (ChildId, PlanId, AttemptNumber),
    CONSTRAINT FK_AttemptProgress_PlanProgress FOREIGN KEY (ChildId, PlanId)
        REFERENCES PlanProgress (ChildId, PlanId) ON DELETE CASCADE
);

CREATE TABLE ConceptProgress (
    ChildId uniqueidentifier NOT NULL,
    PlanId varchar(128) NOT NULL,
    AttemptNumber int NOT NULL,
    ConceptId varchar(128) NOT NULL,
    OpenedAt datetimeoffset NOT NULL,
    LastOpenedAt datetimeoffset NOT NULL,
    TaughtAt datetimeoffset NULL,
    CONSTRAINT PK_ConceptProgress PRIMARY KEY (ChildId, PlanId, AttemptNumber, ConceptId),
    CONSTRAINT FK_ConceptProgress_AttemptProgress FOREIGN KEY (ChildId, PlanId, AttemptNumber)
        REFERENCES AttemptProgress (ChildId, PlanId, AttemptNumber) ON DELETE CASCADE
);

CREATE INDEX IX_ConceptProgress_Taught ON ConceptProgress (ChildId, ConceptId) WHERE TaughtAt IS NOT NULL;

CREATE TABLE CheckAnswer (
    ChildId uniqueidentifier NOT NULL,
    PlanId varchar(128) NOT NULL,
    AttemptNumber int NOT NULL,
    ConceptId varchar(128) NOT NULL,
    QuestionNumber int NOT NULL,
    IsRight bit NOT NULL,
    CONSTRAINT PK_CheckAnswer PRIMARY KEY (ChildId, PlanId, AttemptNumber, ConceptId, QuestionNumber),
    CONSTRAINT FK_CheckAnswer_ConceptProgress FOREIGN KEY (ChildId, PlanId, AttemptNumber, ConceptId)
        REFERENCES ConceptProgress (ChildId, PlanId, AttemptNumber, ConceptId) ON DELETE CASCADE
);

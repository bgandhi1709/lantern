CREATE TABLE family (
    family_id uniqueidentifier NOT NULL CONSTRAINT pk_family PRIMARY KEY,
    region nvarchar(60) NOT NULL,
    board varchar(16) NOT NULL,
    recovery_wrapped_key nvarchar(400) NOT NULL,
    recovery_salt nvarchar(400) NOT NULL,
    created_at datetimeoffset NOT NULL
);

CREATE TABLE parent (
    parent_id uniqueidentifier NOT NULL CONSTRAINT pk_parent PRIMARY KEY,
    family_id uniqueidentifier NOT NULL CONSTRAINT fk_parent_family REFERENCES family (family_id) ON DELETE CASCADE,
    uid_hash varchar(128) NOT NULL CONSTRAINT uq_parent_uid_hash UNIQUE,
    name_enc nvarchar(400) NOT NULL,
    email_enc nvarchar(400) NOT NULL,
    language varchar(8) NOT NULL,
    consent_version varchar(20) NOT NULL,
    consent_at datetimeoffset NOT NULL,
    created_at datetimeoffset NOT NULL
);

CREATE INDEX ix_parent_family ON parent (family_id);

CREATE TABLE child (
    family_id uniqueidentifier NOT NULL CONSTRAINT fk_child_family REFERENCES family (family_id) ON DELETE CASCADE,
    child_id uniqueidentifier NOT NULL,
    name_enc nvarchar(400) NOT NULL,
    school_enc nvarchar(400) NOT NULL,
    birth_year_enc nvarchar(400) NOT NULL,
    class_level int NOT NULL,
    position int NOT NULL,
    status varchar(16) NOT NULL,
    created_at datetimeoffset NOT NULL,
    CONSTRAINT pk_child PRIMARY KEY (family_id, child_id),
    CONSTRAINT uq_child_position UNIQUE (family_id, position)
);

CREATE TABLE chapter_attempt (
    family_id uniqueidentifier NOT NULL,
    child_id uniqueidentifier NOT NULL,
    class_level int NOT NULL,
    chapter_id varchar(128) NOT NULL,
    attempt_number int NOT NULL,
    plan_id uniqueidentifier NOT NULL,
    planned_at datetimeoffset NOT NULL,
    concept_count int NOT NULL,
    content_version varchar(64) NULL,
    CONSTRAINT pk_chapter_attempt PRIMARY KEY (family_id, child_id, class_level, chapter_id, attempt_number),
    CONSTRAINT uq_chapter_attempt_plan UNIQUE (family_id, child_id, class_level, chapter_id, plan_id),
    CONSTRAINT fk_chapter_attempt_child FOREIGN KEY (family_id, child_id) REFERENCES child (family_id, child_id) ON DELETE CASCADE
);

CREATE TABLE attempt_concept_done (
    family_id uniqueidentifier NOT NULL,
    child_id uniqueidentifier NOT NULL,
    class_level int NOT NULL,
    chapter_id varchar(128) NOT NULL,
    attempt_number int NOT NULL,
    concept_id varchar(128) NOT NULL,
    done_at datetimeoffset NOT NULL,
    CONSTRAINT pk_attempt_concept_done PRIMARY KEY (family_id, child_id, class_level, chapter_id, attempt_number, concept_id),
    CONSTRAINT fk_attempt_concept_done_attempt FOREIGN KEY (family_id, child_id, class_level, chapter_id, attempt_number)
        REFERENCES chapter_attempt (family_id, child_id, class_level, chapter_id, attempt_number) ON DELETE CASCADE
);

CREATE TABLE chapter_check (
    family_id uniqueidentifier NOT NULL,
    child_id uniqueidentifier NOT NULL,
    class_level int NOT NULL,
    chapter_id varchar(128) NOT NULL,
    attempt_number int NOT NULL,
    check_id uniqueidentifier NOT NULL,
    check_number int NOT NULL,
    taken_at datetimeoffset NOT NULL,
    right_count int NOT NULL,
    of_count int NOT NULL,
    results nvarchar(max) NOT NULL,
    content_version varchar(64) NULL,
    CONSTRAINT pk_chapter_check PRIMARY KEY (family_id, child_id, class_level, chapter_id, attempt_number, check_id),
    CONSTRAINT uq_chapter_check_number UNIQUE (family_id, child_id, class_level, chapter_id, attempt_number, check_number),
    CONSTRAINT uq_chapter_check_id UNIQUE (family_id, child_id, class_level, chapter_id, check_id),
    CONSTRAINT fk_chapter_check_attempt FOREIGN KEY (family_id, child_id, class_level, chapter_id, attempt_number)
        REFERENCES chapter_attempt (family_id, child_id, class_level, chapter_id, attempt_number) ON DELETE CASCADE
);

CREATE TABLE action_ledger (
    action_type varchar(64) NOT NULL,
    action_id varchar(128) NOT NULL,
    payload nvarchar(max) NOT NULL,
    trace_parent varchar(128) NULL,
    recorded_at datetimeoffset NOT NULL,
    last_sent_at datetimeoffset NOT NULL,
    confirmed_at datetimeoffset NULL,
    CONSTRAINT pk_action_ledger PRIMARY KEY (action_type, action_id)
);

CREATE INDEX ix_action_ledger_last_sent_at ON action_ledger (last_sent_at);

CREATE TABLE action_done (
    action_type varchar(64) NOT NULL,
    action_id varchar(128) NOT NULL,
    subscriber varchar(64) NOT NULL,
    CONSTRAINT pk_action_done PRIMARY KEY (action_type, action_id, subscriber),
    CONSTRAINT fk_action_done_ledger FOREIGN KEY (action_type, action_id) REFERENCES action_ledger (action_type, action_id) ON DELETE CASCADE
);
GO

CREATE VIEW chapter_progress AS
SELECT
    latest.family_id,
    latest.child_id,
    latest.class_level,
    latest.chapter_id,
    latest.attempt_number AS attempt_count,
    latest.attempt_number AS latest_attempt,
    latest.concept_count,
    (SELECT COUNT(*) FROM attempt_concept_done done
        WHERE done.family_id = latest.family_id AND done.child_id = latest.child_id AND done.class_level = latest.class_level
            AND done.chapter_id = latest.chapter_id AND done.attempt_number = latest.attempt_number) AS concepts_done,
    (SELECT COUNT(*) FROM chapter_check c
        WHERE c.family_id = latest.family_id AND c.child_id = latest.child_id AND c.class_level = latest.class_level
            AND c.chapter_id = latest.chapter_id AND c.attempt_number = latest.attempt_number) AS latest_attempt_checks,
    (SELECT COUNT(*) FROM chapter_check c
        WHERE c.family_id = latest.family_id AND c.child_id = latest.child_id AND c.class_level = latest.class_level
            AND c.chapter_id = latest.chapter_id) AS check_count,
    last_check.taken_at AS latest_check_at,
    last_check.right_count AS latest_check_right,
    last_check.of_count AS latest_check_of,
    (SELECT MAX(activity.at) FROM (
        SELECT a.planned_at AS at FROM chapter_attempt a
            WHERE a.family_id = latest.family_id AND a.child_id = latest.child_id AND a.class_level = latest.class_level AND a.chapter_id = latest.chapter_id
        UNION ALL
        SELECT d.done_at FROM attempt_concept_done d
            WHERE d.family_id = latest.family_id AND d.child_id = latest.child_id AND d.class_level = latest.class_level AND d.chapter_id = latest.chapter_id
        UNION ALL
        SELECT c.taken_at FROM chapter_check c
            WHERE c.family_id = latest.family_id AND c.child_id = latest.child_id AND c.class_level = latest.class_level AND c.chapter_id = latest.chapter_id
    ) activity) AS last_activity_at
FROM chapter_attempt latest
OUTER APPLY (
    SELECT TOP (1) c.taken_at, c.right_count, c.of_count
    FROM chapter_check c
    WHERE c.family_id = latest.family_id AND c.child_id = latest.child_id AND c.class_level = latest.class_level AND c.chapter_id = latest.chapter_id
    ORDER BY c.attempt_number DESC, c.check_number DESC
) last_check
WHERE latest.attempt_number = (
    SELECT MAX(a.attempt_number) FROM chapter_attempt a
    WHERE a.family_id = latest.family_id AND a.child_id = latest.child_id AND a.class_level = latest.class_level AND a.chapter_id = latest.chapter_id
);

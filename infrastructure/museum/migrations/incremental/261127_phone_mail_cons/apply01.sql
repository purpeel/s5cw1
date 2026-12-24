BEGIN;

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM applied_patches
        WHERE patch_name = '261127_phone_mail_cons/apply01.sql'
    ) THEN
        RAISE EXCEPTION 'patch 261127_phone_mail_cons/apply01.sql already applied - aborting';
    END IF;
END $$;

ALTER TABLE visitors
    ADD CONSTRAINT chk_phone_regex
        CHECK (phone ~ '^(\+7|8)[0-9]{10}$'),
    ADD CONSTRAINT chk_email_regex
        CHECK (email ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$');

INSERT INTO applied_patches (patch_name)
VALUES ('261127_phone_mail_cons/apply01.sql');

COMMIT;
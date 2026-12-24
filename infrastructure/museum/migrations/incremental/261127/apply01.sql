-- applied patches
CREATE TABLE applied_patches (
    patch_name text      NOT NULL,
    applied_at timestamp NOT NULL DEFAULT now()
);

COMMENT ON TABLE applied_patches IS 'Log of incremental migrations that have been applied to the database';

COMMENT ON COLUMN applied_patches.patch_name IS 'Name of the applied patch (incremental migration file)';
COMMENT ON COLUMN applied_patches.applied_at IS 'Timestamp when the patch was applied';

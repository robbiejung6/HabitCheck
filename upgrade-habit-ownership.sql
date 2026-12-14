-- For existing installations only. Keep habit IDs and check-in history intact.
BEGIN;
ALTER TABLE habits ADD COLUMN "Owner" text NOT NULL DEFAULT 'Demo A';
ALTER TABLE habits ALTER COLUMN "Owner" DROP DEFAULT;
COMMIT;

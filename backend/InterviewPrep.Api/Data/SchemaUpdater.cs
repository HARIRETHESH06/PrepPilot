
using Microsoft.EntityFrameworkCore;

namespace InterviewPrep.Api.Data;

public static class SchemaUpdater
{
    public static void Apply(AppDbContext db)
    {
        // Create database and tables if they do not exist.
        db.Database.EnsureCreated();

        // Add missing columns using PostgreSQL-compatible SQL.
        db.Database.ExecuteSqlRaw("""
            ALTER TABLE "Sessions"
            ADD COLUMN IF NOT EXISTS "Source" text NOT NULL DEFAULT 'Role';

            ALTER TABLE "Sessions"
            ADD COLUMN IF NOT EXISTS "TimeLimitSeconds" integer NOT NULL DEFAULT 0;

            ALTER TABLE "Sessions"
            ADD COLUMN IF NOT EXISTS "FollowUpsEnabled" boolean NOT NULL DEFAULT false;

            ALTER TABLE "Questions"
            ADD COLUMN IF NOT EXISTS "Topic" text NULL;

            ALTER TABLE "Questions"
            ADD COLUMN IF NOT EXISTS "IsFollowUp" boolean NOT NULL DEFAULT false;

            ALTER TABLE "Questions"
            ADD COLUMN IF NOT EXISTS "ParentQuestionId" integer NULL;
            """);
    }
}

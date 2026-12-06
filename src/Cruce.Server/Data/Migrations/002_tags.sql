CREATE TABLE "Tags" (
    "Id" uuid PRIMARY KEY,
    "Name" character varying(12000) NOT NULL,
    "Slug" character varying(12000) NOT NULL,
    "Active" boolean NOT NULL
);
CREATE UNIQUE INDEX "IX_Tags_Slug" ON "Tags" ("Slug");
CREATE TABLE "PublicationTags" (
    "PublicationId" uuid NOT NULL REFERENCES "Publications" ("Id") ON DELETE CASCADE,
    "TagId" uuid NOT NULL REFERENCES "Tags" ("Id") ON DELETE RESTRICT,
    PRIMARY KEY ("PublicationId", "TagId")
);
CREATE INDEX "IX_PublicationTags_TagId" ON "PublicationTags" ("TagId");
INSERT INTO "Permissions" ("Code") VALUES ('tags.manage');
INSERT INTO "RolePermissions" ("RoleCode", "PermissionCode") VALUES ('admin', 'tags.manage');
INSERT INTO "Tags" ("Id", "Name", "Slug", "Active") VALUES
('c4c2714f-505b-4240-966f-fbe9e7bf8721', 'TI', 'ti', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8722', 'Cultura', 'cultura', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8723', 'Ciencia', 'ciencia', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8724', 'Salud', 'salud', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8725', 'Educación', 'educación', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8726', 'Sostenibilidad', 'sostenibilidad', true),
('c4c2714f-505b-4240-966f-fbe9e7bf8727', 'Agua', 'agua', true);
-- Preserve existing free-text labels while migrating to an indexed catalogue.
INSERT INTO "Tags" ("Id", "Name", "Slug", "Active")
SELECT gen_random_uuid(), min(label), lower(label), true
FROM (
 SELECT trim(both '#' from token) label FROM "Publications",
 LATERAL regexp_split_to_table("Tags", '[[:space:],;]+') token
) existing WHERE label ~ '^[[:alnum:]][[:alnum:]_-]{0,39}$'
GROUP BY lower(label) ON CONFLICT ("Slug") DO NOTHING;
INSERT INTO "PublicationTags" ("PublicationId", "TagId")
SELECT DISTINCT p."Id", t."Id" FROM "Publications" p,
LATERAL regexp_split_to_table(p."Tags", '[[:space:],;]+') token
JOIN "Tags" t ON t."Slug" = lower(trim(both '#' from token))
ON CONFLICT DO NOTHING;
UPDATE "Publications" p SET "Tags" = coalesce((
 SELECT string_agg('#' || t."Name", ' ' ORDER BY t."Slug")
 FROM "PublicationTags" pt JOIN "Tags" t ON t."Id" = pt."TagId"
 WHERE pt."PublicationId" = p."Id"), '');

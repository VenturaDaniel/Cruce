CREATE TABLE "Categories" (
    "Id" uuid NOT NULL,
    "Name" character varying(12000) NOT NULL,
    "ParentId" uuid,
    "Active" boolean NOT NULL,
    CONSTRAINT "PK_Categories" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Categories_Categories_ParentId" FOREIGN KEY ("ParentId") REFERENCES "Categories" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "Members" (
    "Id" uuid NOT NULL,
    "Issuer" character varying(12000) NOT NULL,
    "Subject" character varying(12000) NOT NULL,
    "Name" character varying(12000) NOT NULL,
    "ProfessionalRole" character varying(12000) NOT NULL,
    "Organization" character varying(12000) NOT NULL,
    "JobTitle" character varying(12000) NOT NULL,
    "Specialties" character varying(12000) NOT NULL,
    "Location" character varying(12000) NOT NULL,
    "ProfessionalUrl" character varying(12000) NOT NULL,
    "Contact" character varying(12000) NOT NULL,
    "Verification" character varying(12000) NOT NULL,
    "VerificationNote" character varying(12000) NOT NULL,
    "EvidenceUrl" character varying(12000) NOT NULL,
    "Suspended" boolean NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Members" PRIMARY KEY ("Id")
);


CREATE TABLE "Permissions" (
    "Code" character varying(12000) NOT NULL,
    CONSTRAINT "PK_Permissions" PRIMARY KEY ("Code")
);


CREATE TABLE "Roles" (
    "Code" character varying(12000) NOT NULL,
    "Name" character varying(12000) NOT NULL,
    CONSTRAINT "PK_Roles" PRIMARY KEY ("Code")
);


CREATE TABLE "Audits" (
    "Id" uuid NOT NULL,
    "ActorId" uuid NOT NULL,
    "Action" character varying(12000) NOT NULL,
    "Target" character varying(12000) NOT NULL,
    "Note" character varying(12000) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Audits" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Audits_Members_ActorId" FOREIGN KEY ("ActorId") REFERENCES "Members" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "Publications" (
    "Id" uuid NOT NULL,
    "AuthorId" uuid NOT NULL,
    "Kind" character varying(12000) NOT NULL,
    "Title" character varying(12000) NOT NULL,
    "Type" character varying(12000) NOT NULL,
    "Summary" character varying(12000) NOT NULL,
    "Description" character varying(12000) NOT NULL,
    "Offer" character varying(12000) NOT NULL,
    "Speaker" character varying(12000) NOT NULL,
    "Section" character varying(12000) NOT NULL,
    "Location" character varying(12000) NOT NULL,
    "Modality" character varying(12000) NOT NULL,
    "EventAt" timestamp with time zone,
    "Deadline" timestamp with time zone NOT NULL,
    "CategoryId" uuid NOT NULL,
    "Tags" character varying(12000) NOT NULL,
    "Contact" character varying(12000) NOT NULL,
    "SupportUrl" character varying(12000) NOT NULL,
    "Status" character varying(12000) NOT NULL,
    "ModerationNote" character varying(12000) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    "UpdatedAt" timestamp with time zone NOT NULL,
    "Version" integer NOT NULL,
    CONSTRAINT "PK_Publications" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Publications_Categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "Categories" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Publications_Members_AuthorId" FOREIGN KEY ("AuthorId") REFERENCES "Members" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "MemberRoles" (
    "MemberId" uuid NOT NULL,
    "RoleCode" character varying(12000) NOT NULL,
    CONSTRAINT "PK_MemberRoles" PRIMARY KEY ("MemberId", "RoleCode"),
    CONSTRAINT "FK_MemberRoles_Members_MemberId" FOREIGN KEY ("MemberId") REFERENCES "Members" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_MemberRoles_Roles_RoleCode" FOREIGN KEY ("RoleCode") REFERENCES "Roles" ("Code") ON DELETE RESTRICT
);


CREATE TABLE "RolePermissions" (
    "RoleCode" character varying(12000) NOT NULL,
    "PermissionCode" character varying(12000) NOT NULL,
    CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("RoleCode", "PermissionCode"),
    CONSTRAINT "FK_RolePermissions_Permissions_PermissionCode" FOREIGN KEY ("PermissionCode") REFERENCES "Permissions" ("Code") ON DELETE RESTRICT,
    CONSTRAINT "FK_RolePermissions_Roles_RoleCode" FOREIGN KEY ("RoleCode") REFERENCES "Roles" ("Code") ON DELETE RESTRICT
);


CREATE TABLE "Proposals" (
    "Id" uuid NOT NULL,
    "PublicationId" uuid NOT NULL,
    "AuthorId" uuid NOT NULL,
    "Offer" character varying(12000) NOT NULL,
    "Justification" character varying(12000) NOT NULL,
    "Availability" character varying(12000) NOT NULL,
    "Contact" character varying(12000) NOT NULL,
    "SupportUrl" character varying(12000) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Proposals" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Proposals_Members_AuthorId" FOREIGN KEY ("AuthorId") REFERENCES "Members" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Proposals_Publications_PublicationId" FOREIGN KEY ("PublicationId") REFERENCES "Publications" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "Reports" (
    "Id" uuid NOT NULL,
    "ReporterId" uuid NOT NULL,
    "PublicationId" uuid NOT NULL,
    "Reason" character varying(12000) NOT NULL,
    "Status" character varying(12000) NOT NULL,
    "Note" character varying(12000) NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Reports" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Reports_Members_ReporterId" FOREIGN KEY ("ReporterId") REFERENCES "Members" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Reports_Publications_PublicationId" FOREIGN KEY ("PublicationId") REFERENCES "Publications" ("Id") ON DELETE RESTRICT
);


CREATE TABLE "Attachments" (
    "Id" uuid NOT NULL,
    "OwnerId" uuid NOT NULL,
    "PublicationId" uuid,
    "ProposalId" uuid,
    "Key" character varying(12000) NOT NULL,
    "Name" character varying(12000) NOT NULL,
    "MimeType" character varying(12000) NOT NULL,
    "Size" bigint NOT NULL,
    CONSTRAINT "PK_Attachments" PRIMARY KEY ("Id"),
    CONSTRAINT "AttachmentOneTarget" CHECK (("PublicationId" IS NOT NULL)::int + ("ProposalId" IS NOT NULL)::int = 1),
    CONSTRAINT "FK_Attachments_Members_OwnerId" FOREIGN KEY ("OwnerId") REFERENCES "Members" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Attachments_Proposals_ProposalId" FOREIGN KEY ("ProposalId") REFERENCES "Proposals" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Attachments_Publications_PublicationId" FOREIGN KEY ("PublicationId") REFERENCES "Publications" ("Id") ON DELETE RESTRICT
);


CREATE UNIQUE INDEX "IX_Attachments_Key" ON "Attachments" ("Key");


CREATE INDEX "IX_Attachments_OwnerId" ON "Attachments" ("OwnerId");


CREATE INDEX "IX_Attachments_ProposalId" ON "Attachments" ("ProposalId");


CREATE INDEX "IX_Attachments_PublicationId" ON "Attachments" ("PublicationId");


CREATE INDEX "IX_Audits_ActorId" ON "Audits" ("ActorId");


CREATE UNIQUE INDEX "IX_Categories_Name" ON "Categories" ("Name");


CREATE INDEX "IX_Categories_ParentId" ON "Categories" ("ParentId");


CREATE INDEX "IX_MemberRoles_RoleCode" ON "MemberRoles" ("RoleCode");


CREATE UNIQUE INDEX "IX_Members_Issuer_Subject" ON "Members" ("Issuer", "Subject");


CREATE INDEX "IX_Proposals_AuthorId" ON "Proposals" ("AuthorId");


CREATE UNIQUE INDEX "IX_Proposals_PublicationId_AuthorId" ON "Proposals" ("PublicationId", "AuthorId");


CREATE INDEX "IX_Publications_AuthorId_CreatedAt" ON "Publications" ("AuthorId", "CreatedAt");


CREATE INDEX "IX_Publications_CategoryId" ON "Publications" ("CategoryId");


CREATE INDEX "IX_Publications_Kind_Status_Deadline" ON "Publications" ("Kind", "Status", "Deadline");


CREATE INDEX "IX_Reports_PublicationId" ON "Reports" ("PublicationId");


CREATE INDEX "IX_Reports_ReporterId" ON "Reports" ("ReporterId");


CREATE INDEX "IX_RolePermissions_PermissionCode" ON "RolePermissions" ("PermissionCode");


CREATE INDEX "IX_Publications_Search" ON "Publications" USING GIN (to_tsvector('spanish', "Title" || ' ' || "Description"));
INSERT INTO "Roles" ("Code", "Name") VALUES ('pr', 'Profesional PR'), ('journalist', 'Periodista'), ('admin', 'Administrador');
INSERT INTO "Permissions" ("Code") VALUES
('opportunities.create'), ('requests.create'), ('requests.respond'), ('profiles.verify'),
('content.moderate'), ('reports.manage'), ('categories.manage'), ('users.manage'), ('audit.read');
INSERT INTO "RolePermissions" ("RoleCode", "PermissionCode")
VALUES ('pr', 'opportunities.create'), ('pr', 'requests.respond'), ('journalist', 'requests.create');
INSERT INTO "RolePermissions" ("RoleCode", "PermissionCode")
SELECT 'admin', "Code" FROM "Permissions" WHERE "Code" NOT IN ('opportunities.create', 'requests.create', 'requests.respond');
INSERT INTO "Categories" ("Id", "Name", "ParentId", "Active") VALUES
('b4c2714f-505b-4240-966f-fbe9e7bf8721', 'Ciencia', NULL, true),
('b4c2714f-505b-4240-966f-fbe9e7bf8722', 'Tecnología', NULL, true),
('b4c2714f-505b-4240-966f-fbe9e7bf8723', 'Salud', NULL, true),
('b4c2714f-505b-4240-966f-fbe9e7bf8724', 'Educación', NULL, true),
('b4c2714f-505b-4240-966f-fbe9e7bf8725', 'Economía', NULL, true),
('b4c2714f-505b-4240-966f-fbe9e7bf8726', 'Cultura', NULL, true);

-- Rollback of Production_Seed_BolNews_Pages.sql: empties the eight page fields and the extra menu links (VIDEOS, URDU).
-- Warning: this also removes any edits the publisher made to those pages after the seed. Export them first if needed.
UPDATE `SiteProfiles` SET
  `AboutContent` = NULL, `ContactContent` = NULL, `AdvertiseContent` = NULL, `BlogsContent` = NULL,
  `BrandedContent` = NULL, `EditorialPolicyContent` = NULL, `PrivacyPolicyContent` = NULL, `TermsOfServiceContent` = NULL, `NavigationExtraLinks` = NULL
WHERE `Id` = 1;

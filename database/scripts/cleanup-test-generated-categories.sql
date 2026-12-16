-- Remove test-generated ticket categories without breaking ticket history.
-- Targets only names in the exact format: Dup <8 hex chars>, InUse <8 hex chars>,
-- or Revive <8 hex chars>. Normal categories such as Hardware and Email are untouched.
--
-- Categories referenced by tickets are deactivated instead of deleted because
-- SupportTickets.CategoryId references TicketCategories and historical tickets
-- must retain their category.

START TRANSACTION;

-- Preview the exact records this cleanup will affect.
SELECT
    c.CategoryId,
    c.Name,
    c.IsActive,
    COUNT(t.TicketId) AS TicketCount,
    CASE
        WHEN COUNT(t.TicketId) = 0 THEN 'Will be deleted'
        ELSE 'Will be deactivated (ticket history preserved)'
    END AS CleanupAction
FROM TicketCategories AS c
LEFT JOIN SupportTickets AS t ON t.CategoryId = c.CategoryId
WHERE c.Name REGEXP '^(Dup|InUse|Revive) [0-9A-Fa-f]{8}$'
GROUP BY c.CategoryId, c.Name, c.IsActive
ORDER BY c.Name;

-- Hide matching categories that are still referenced by tickets.
UPDATE TicketCategories AS c
SET c.IsActive = 0
WHERE c.Name REGEXP '^(Dup|InUse|Revive) [0-9A-Fa-f]{8}$'
  AND EXISTS (
      SELECT 1
      FROM SupportTickets AS t
      WHERE t.CategoryId = c.CategoryId
  );

-- Delete matching categories only when no ticket references them.
DELETE FROM TicketCategories
WHERE Name REGEXP '^(Dup|InUse|Revive) [0-9A-Fa-f]{8}$'
  AND NOT EXISTS (
      SELECT 1
      FROM SupportTickets AS t
      WHERE t.CategoryId = TicketCategories.CategoryId
  );

-- Confirm no matching test-generated categories remain active.
SELECT CategoryId, Name, IsActive
FROM TicketCategories
WHERE Name REGEXP '^(Dup|InUse|Revive) [0-9A-Fa-f]{8}$'
ORDER BY Name;

COMMIT;

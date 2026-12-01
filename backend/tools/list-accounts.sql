-- READ ONLY. Lists every account with what it has done, so the owner can mark which ones are real and which were only used for testing.
-- Run on the server (psql) and send the result back; nothing is changed by this file.
SELECT u.id,
       u.username,
       u.email,
       u.provider,
       u."createdAt"::date            AS created,
       s.xp,
       s.level,
       s."numberOfChallenges"         AS challenges,
       (SELECT COUNT(*) FROM sprint_battle b WHERE b."ownerId" = u.id OR b."recipientId" = u.id) AS battles
FROM "user" u
LEFT JOIN user_statistics s ON s."userId" = u.id
ORDER BY u.id;

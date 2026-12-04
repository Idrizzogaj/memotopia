#!/bin/bash
# READ-ONLY: shows XP, level and how much XP is still available per game for one user. Changes nothing.
# Usage: ./check-xp.sh idriz@zogaj.se
set -e
EMAIL="${1:?give the e-mail}"
S=root@46.225.130.128
ssh "$S" 'bash -s' "$EMAIL" <<'REMOTE'
EMAIL="$1"
docker exec -i memotopia-postgres-1 sh -c 'psql -U "$POSTGRES_USER" "$POSTGRES_DB" -v email="'"$EMAIL"'"' <<'SQL'
\echo === user and XP ===
SELECT u.id, u.email, s.xp, s.level, s."updatedAt" AS stats_updated
FROM "user" u LEFT JOIN user_statistics s ON s."userId" = u.id
WHERE lower(u.email) = lower(:'email');

\echo === levels per game: cleared, stars, XP still available (3 stars on every level + first-clear bonuses) ===
WITH me AS (SELECT id FROM "user" WHERE lower(email) = lower(:'email')),
lv AS (SELECT gs AS level, g.id AS gid, g."gameName" FROM game g, generate_series(1,20) gs)
SELECT lv."gameName",
       count(gl.id) AS levels_cleared,
       coalesce(sum(gl.stars),0) AS stars,
       sum((3 - coalesce(gl.stars,0)) * 10
           + CASE WHEN gl.id IS NULL THEN lv.level + CASE WHEN lv.level = 20 THEN 200 ELSE 0 END ELSE 0 END) AS xp_still_available,
       max(gl."updatedAt") AS last_result
FROM lv LEFT JOIN game_level gl ON gl."gameId" = lv.gid AND gl.level = lv.level AND gl."userId" = (SELECT id FROM me)
GROUP BY lv."gameName" ORDER BY 1;
SQL
REMOTE

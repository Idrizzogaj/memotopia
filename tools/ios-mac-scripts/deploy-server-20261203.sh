#!/bin/bash
# Memotopia server update 2026-12-03: live-match XP rules + Live Room (in-memory) + the Round 2 sprint changes.
# Run on the Mac (home LAN). Reads the files straight from the branch, backs up the server first, then rebuilds the backend.
set -e
BRANCH=codex/ui-refresh
REPO=~/Projects/memotopia
S=root@46.225.130.128
FILES="backend/src/common/db/entities/sprint-battle.entity.ts
backend/src/modules/challenge/sprint-rules.ts
backend/src/modules/challenge/sprint.controller.ts
backend/src/modules/challenge/sprint.service.ts
backend/src/modules/challenge/challenge.module.ts
backend/src/modules/challenge/live-room.controller.ts
backend/src/modules/challenge/live-room.service.ts
backend/src/modules/challenge/live-room.store.ts
backend/src/modules/level/level-rules.ts
backend/src/modules/level/level.service.ts"
echo "0/4 Fetch the branch"
git -C "$REPO" fetch -q origin "$BRANCH"
echo "Commit $(git -C "$REPO" rev-parse --short origin/$BRANCH)"
echo "1/4 Backup on the server"
ssh "$S" 'bash -s' <<'REMOTE'
set -e
cd /opt/memotopia
mkdir -p backups
STAMP=$(date +%Y%m%d-%H%M%S)
docker exec memotopia-postgres-1 sh -c 'pg_dump -U "$POSTGRES_USER" "$POSTGRES_DB"' | gzip > backups/db-pre-room-$STAMP.sql.gz
chmod 600 backups/db-pre-room-$STAMP.sql.gz
tar czf backups/backend-src-pre-room-$STAMP.tgz backend/src
ls -l backups | tail -3
REMOTE
echo "2/4 Copy the changed files"
git -C "$REPO" archive "origin/$BRANCH" $FILES | ssh "$S" 'tar xf - -C /opt/memotopia'
echo "3/4 Build and restart the backend"
ssh "$S" 'cd /opt/memotopia && docker compose up -d --build backend 2>&1 | tail -15'
echo "4/4 Check"
sleep 25
ssh "$S" 'cd /opt/memotopia && docker compose ps && docker compose logs --tail=20 backend'
echo "DONE. Tell Claude: server updated."

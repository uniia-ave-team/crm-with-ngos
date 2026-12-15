#!/bin/sh
# Backups of a Yavir CRM installation. Runs inside the "backup" service of compose.yaml, which uses
# the PostgreSQL image for pg_dump and pg_restore. The scripts call it with docker compose exec.
#
#   schedule          create a backup every day at BACKUP_TIME (the service's command)
#   now [kind]        create a backup now; prints its name, e.g. 2026-11-30_030000
#   restore <name>    replace the database, uploaded files and keys with a backup
#   list              print the backups: name, size, CRM version
#
# A backup is a folder in /backups (./backups next to compose.yaml):
#   db.dump      pg_dump --format=custom of the database
#   uploads.tgz  uploaded files (avatars, logos, images)
#   keys.tgz     Data Protection keys of the API
#   .env         settings of the installation, including its secrets
#   meta.json    CRM version, time and kind of the backup; written last, so a folder without it is
#                an unfinished backup. (No rename at the end: on Windows folders an antivirus that
#                scans the new files makes renaming fail.)

set -eu
umask 077

BACKUPS=/backups
UPLOADS=/data/uploads
KEYS=/data/keys
# The user the API runs as in its image ($APP_UID of the .NET images).
API_UID=${API_UID:-1654}
NAME_PATTERN='^[0-9]{4}-[0-9]{2}-[0-9]{2}_[0-9]{6}$'

log() {
  echo "$(date '+%Y-%m-%d %H:%M:%S') $*" >&2
}

# Hands a backup to the owner of ./backups on the host, so that it can be copied without root.
# Docker Desktop shares folders without Linux owners; a failure there changes nothing.
give_to_host_user() {
  if [ "${BACKUP_UID:-0}" != 0 ]; then
    chown -R "$BACKUP_UID:${BACKUP_GID:-$BACKUP_UID}" "$@" 2> /dev/null \
      || log "Could not give the backup to user $BACKUP_UID; it belongs to root"
  fi
}

now() {
  kind=${1:-manual}
  stamp=$(date +%Y-%m-%d_%H%M%S)
  while [ -e "$BACKUPS/$stamp" ]; do
    sleep 1
    stamp=$(date +%Y-%m-%d_%H%M%S)
  done
  dir="$BACKUPS/$stamp"
  mkdir -p "$dir"

  log "Backup $stamp ($kind): database"
  pg_dump --format=custom --file="$dir/db.dump"
  log "Backup $stamp: uploaded files and keys"
  tar -czf "$dir/uploads.tgz" -C "$UPLOADS" .
  tar -czf "$dir/keys.tgz" -C "$KEYS" .
  if [ -f /kit/.env ]; then
    cp /kit/.env "$dir/.env"
  fi
  cat > "$dir/meta.json" <<EOF
{
  "version": "${YAVIR_VERSION:-${CRM_VERSION:-}}",
  "created": "$(date '+%Y-%m-%dT%H:%M:%S%z')",
  "kind": "$kind"
}
EOF
  give_to_host_user "$dir"
  log "Backup $stamp done: $(du -sh "$dir" | cut -f1)"
  prune
  echo "$stamp"
}

# Prints the names of the finished backups, oldest first.
finished() {
  for dir in "$BACKUPS"/*; do
    name=$(basename "$dir")
    if [ -f "$dir/meta.json" ] && echo "$name" | grep -qE "$NAME_PATTERN"; then
      echo "$name"
    fi
  done
}

# Removes backups older than BACKUP_KEEP_DAYS days, but keeps the newest BACKUP_KEEP_MIN of them,
# and unfinished ones a day after a failure.
prune() {
  keep_days=${BACKUP_KEEP_DAYS:-14}
  keep_min=${BACKUP_KEEP_MIN:-3}
  find "$BACKUPS" -mindepth 1 -maxdepth 1 -type d -mtime +0 | while read -r dir; do
    name=$(basename "$dir")
    if echo "$name" | grep -qE "$NAME_PATTERN" && [ ! -f "$dir/meta.json" ]; then
      rm -rf "$dir"
      log "Removed unfinished backup $name"
    fi
  done
  if [ "$keep_days" -le 0 ]; then
    return 0
  fi
  newest=$(finished | sort -r | head -n "$keep_min")
  find "$BACKUPS" -mindepth 1 -maxdepth 1 -type d -mtime +"$keep_days" | while read -r dir; do
    name=$(basename "$dir")
    if echo "$name" | grep -qE "$NAME_PATTERN" && ! echo "$newest" | grep -qx "$name"; then
      rm -rf "$dir"
      log "Removed backup $name: older than $keep_days days"
    fi
  done
}

restore() {
  name=${1:?Usage: restore <backup name>}
  dir="$BACKUPS/$name"
  if [ ! -f "$dir/meta.json" ] || [ ! -f "$dir/db.dump" ]; then
    log "No finished backup $name in $dir"
    exit 1
  fi

  log "Restore $name: database"
  psql --quiet --no-psqlrc -v ON_ERROR_STOP=1 --dbname=postgres \
    -c "DROP DATABASE IF EXISTS \"$PGDATABASE\" WITH (FORCE)" \
    -c "CREATE DATABASE \"$PGDATABASE\" OWNER \"$PGUSER\""
  pg_restore --dbname="$PGDATABASE" --no-owner --single-transaction --exit-on-error "$dir/db.dump"

  for item in "uploads.tgz:$UPLOADS" "keys.tgz:$KEYS"; do
    file=${item%%:*}
    target=${item#*:}
    if [ -f "$dir/$file" ]; then
      log "Restore $name: $file"
      find "$target" -mindepth 1 -maxdepth 1 -exec rm -rf {} \;
      tar -xzf "$dir/$file" -C "$target"
      chown -R "$API_UID:$API_UID" "$target"
    fi
  done
  log "Restore $name done"
}

list() {
  finished | while read -r name; do
    dir="$BACKUPS/$name"
    version=$(sed -n 's/^ *"version": "\(.*\)",$/\1/p' "$dir/meta.json")
    printf '%s\t%s\t%s\n' "$name" "$(du -sh "$dir" | cut -f1)" "${version:-?}"
  done
}

schedule() {
  time=${BACKUP_TIME:-03:00}
  case "$time" in
    [01][0-9]:[0-5][0-9] | 2[0-3]:[0-5][0-9]) ;;
    *)
      log "BACKUP_TIME must look like 03:00, not '$time'"
      exit 1
      ;;
  esac
  trap 'exit 0' TERM INT
  log "Daily backups at $time (${TZ:-UTC}) into ./backups, kept ${BACKUP_KEEP_DAYS:-14} days"
  while :; do
    current=$(date +%s)
    next=$(date -d "$(date +%Y-%m-%d) $time" +%s)
    if [ "$next" -le "$current" ]; then
      next=$((next + 86400))
    fi
    sleep $((next - current)) &
    wait $!
    (now scheduled > /dev/null) || log "Backup failed: the previous lines say why"
  done
}

command=${1:-schedule}
[ $# -eq 0 ] || shift
case "$command" in
  schedule) schedule ;;
  now) now "$@" ;;
  restore) restore "$@" ;;
  list) list ;;
  *)
    log "Unknown command: $command (schedule, now, restore, list)"
    exit 2
    ;;
esac

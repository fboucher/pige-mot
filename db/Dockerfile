# Used on a server, where the scripts are not on the disk. compose.yaml mounts them instead.
FROM postgres:18-alpine
COPY db/migrate.sh /migrate.sh
COPY db/migrations /migrations
ENTRYPOINT ["sh", "/migrate.sh"]

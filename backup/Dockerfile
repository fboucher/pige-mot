FROM postgres:18-alpine

RUN apk add --no-cache tzdata curl

COPY entrypoint.sh /usr/local/bin/entrypoint.sh
COPY backup.sh /usr/local/bin/backup.sh
COPY healthcheck.sh /usr/local/bin/healthcheck.sh

RUN chmod +x /usr/local/bin/entrypoint.sh /usr/local/bin/backup.sh /usr/local/bin/healthcheck.sh \
    && ln -s /usr/local/bin/backup.sh /usr/local/bin/backup-now

ENTRYPOINT ["/usr/local/bin/entrypoint.sh"]
